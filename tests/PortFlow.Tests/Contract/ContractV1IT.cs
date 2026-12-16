using System.Net;
using System.Text.Json;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.EntityFrameworkCore;

using NodaTime;

using PortFlow.Contract.Api;
using PortFlow.Contract.Application;
using PortFlow.Contract.Domain;
using PortFlow.Contract.Infrastructure;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;
using PortFlow.Shared.Time;
using PortFlow.Tests.Support.Security;
namespace PortFlow.Tests.Contract;

public sealed partial class ContractFlowIT
{
    private async Task FinalApprovalFails(Guid id, HttpStatusCode status)
    {
        var instance = await ScalarAsync<Guid>("SELECT id FROM workflow.workflow_instance WHERE document_id=@id", new { id });
        var step = await ScalarAsync<Guid>("SELECT id FROM workflow.step_instance WHERE instance_id=@instance AND status='PENDING'", new { instance });
        await Expect(await Send(SeedUser.DIRECTOR, HttpMethod.Post, $"/api/v1/workflow-instances/{instance}/steps/{step}/approve", "{}"), status);
        Assert.Equal("PENDING", await ScalarAsync<string>("SELECT status FROM workflow.step_instance WHERE id=@step", new { step }));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM contract.approved_document WHERE document_id=@id", new { id }));
    }
    [Fact]
    public async Task RetroactiveDateRejectedAtCreateAndRecheckedAtFinalApproval()
    {
        var parent = await Active(await Customer());
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/contracts/{parent}/addenda", JsonSerializer.Serialize(new { type = "PAYMENT_TERMS", effectiveFrom = Iso(Today.PlusDays(-1)), changes = new { paymentDays = 45, method = "BANK_TRANSFER" } })), HttpStatusCode.UnprocessableEntity);
        var id = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(id); await Approve("ADDENDUM", id, SeedUser.SALESMGR, SeedUser.LEGAL01);
        ((ContractTestClock)Fixture.App.Services.GetRequiredService<IBusinessClock>()).OffsetDays = 1;
        await FinalApprovalFails(id, HttpStatusCode.UnprocessableEntity);
    }
    [Fact]
    public async Task ConcurrentSameTypeSubmissionsReserveOnlyOneSlot()
    {
        var parent = await Active(await Customer());
        var a = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        var b = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 60, method = "BANK_TRANSFER" });
        var responses = await Task.WhenAll(Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/addenda/{a}/submit"), Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/addenda/{b}/submit"));
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Accepted);
        Assert.Single(responses, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(1, await CountAsync("SELECT count(*) FROM contract.addendum WHERE contract_id=@parent AND status='UNDER_REVIEW'", new { parent }));
        var draft = responses[0].StatusCode == HttpStatusCode.Conflict ? a : b;
        var detail = await Expect(await Send(SeedUser.SALES01, HttpMethod.Get, $"/api/v1/addenda/{draft}"), HttpStatusCode.OK);
        var block = detail.GetProperty("submitBlock");
        Assert.Equal("ADD_INVALID_STATE", block.GetProperty("errorCode").GetString());
        Assert.Contains("cùng loại", block.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task AddendumAuditIncludesContractRecordsAndRespectsTheContractScope()
    {
        var parent = await Active(await Customer());
        var id = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        var timeline = $"/api/v1/audit/timeline?rootType=ADDENDUM&rootId={id}";
        var visible = await Expect(await Send(SeedUser.SALES01, HttpMethod.Get, timeline), HttpStatusCode.OK);
        var entry = Assert.Single(visible.GetProperty("items").EnumerateArray(), item => item.GetProperty("action").GetString() == "ADDENDUM_CREATED");
        var link = $"/api/v1/audit/{entry.GetProperty("id").GetInt64()}";
        await ExecuteAsync("UPDATE contract.contract SET owner_department_id=@department WHERE id=@parent", new { parent, department = SeedUser.DEPT_KT });
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Get, timeline), HttpStatusCode.NotFound);
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Get, link), HttpStatusCode.NotFound);
        await Expect(await Send(SeedUser.DIRECTOR, HttpMethod.Get, timeline), HttpStatusCode.OK);
    }
    [Fact]
    public async Task SameDayDifferentTypesComposeRegardlessOfApprovalOrderAndTimestampTies()
    {
        var parent = await Active(await Customer(), Today.PlusDays(20));
        var payment = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(payment); await Approve("ADDENDUM", payment, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        var extension = await Addendum(parent, "EXTENSION", Today, new { newEffectiveTo = Iso(Today.PlusYears(1)) });
        await SubmitAddendum(extension); await Approve("ADDENDUM", extension, SeedUser.SALESMGR, SeedUser.DIRECTOR);
        await ExecuteAsync("UPDATE contract.contract_terms SET created_at='2020-01-01' WHERE contract_id=@parent", new { parent });
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        var query = scope.ServiceProvider.GetRequiredService<IContractQuery>();
        Assert.Equal(30, (await query.GetTermsAtAsync(parent, Today.PlusDays(-1)))!.PaymentDays);
        var terms = (await query.GetTermsAtAsync(parent, Today))!;
        Assert.Equal(45, terms.PaymentDays); Assert.Equal(Today.PlusYears(1), terms.EffectiveTo);
        Assert.Equal(2, await ScalarAsync<long>("SELECT max(apply_sequence) FROM contract.contract_terms WHERE contract_id=@parent", new { parent }));
    }
    [Fact]
    public async Task FutureDocumentUsesProjectedBaselineAndOutOfOrderApplyRollsBack()
    {
        var parent = await Active(await Customer(), Today.PlusDays(30));
        var payment = await Addendum(parent, "PAYMENT_TERMS", Today.PlusDays(10), new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(payment); await Approve("ADDENDUM", payment, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        var extension = await Addendum(parent, "EXTENSION", Today.PlusDays(20), new { newEffectiveTo = Iso(Today.PlusYears(1)) });
        await SubmitAddendum(extension); await Approve("ADDENDUM", extension, SeedUser.SALESMGR, SeedUser.DIRECTOR);
        var snapshot = await AssertArtifact("ADDENDUM", extension, await Pdf("ADDENDUM", extension));
        Assert.Equal(45, snapshot.GetProperty("contract").GetProperty("paymentTerms").GetProperty("paymentDays").GetInt32());
        Assert.Equal(30, (await Get(parent)).GetProperty("paymentTerms").GetProperty("paymentDays").GetInt32());
        await using (var scope = Fixture.App.Services.CreateAsyncScope())
            await Assert.ThrowsAsync<DomainException>(() => scope.ServiceProvider.GetRequiredService<IContractLifecycleService>().ApplyAddendumAsync(extension, Today.PlusDays(20)));
        foreach (var id in new[] { payment, extension })
        { await using var scope = Fixture.App.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<IContractLifecycleService>().ApplyAddendumAsync(id, Today.PlusDays(20)); }
        await using var read = Fixture.App.Services.CreateAsyncScope();
        var query = read.ServiceProvider.GetRequiredService<IContractQuery>();
        Assert.Equal(30, (await query.GetTermsAtAsync(parent, Today.PlusDays(9)))!.PaymentDays);
        Assert.Equal(45, (await query.GetTermsAtAsync(parent, Today.PlusDays(10)))!.PaymentDays);
        Assert.Equal(45, (await query.GetTermsAtAsync(parent, Today.PlusDays(20)))!.PaymentDays);
    }
    [Fact]
    public async Task ApprovalDateOrderAndNewServiceDuplicatesAreRechecked()
    {
        var parent = await Active(await Customer());
        var earlier = await Addendum(parent, "PAYMENT_TERMS", Today.PlusDays(10), new { paymentDays = 45, method = "BANK_TRANSFER" });
        var later = await Addendum(parent, "SERVICE_ADDITION", Today.PlusDays(20), new { services = new[] { new { serviceCode = "REEFER_PLUGIN", mandatory = false } } });
        await SubmitAddendum(later); await Approve("ADDENDUM", later, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/addenda/{earlier}/submit"), HttpStatusCode.Conflict);
        var duplicate = await Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/contracts/{parent}/addenda", JsonSerializer.Serialize(new { type = "SERVICE_ADDITION", effectiveFrom = Iso(Today.PlusDays(21)), changes = new { services = new[] { new { serviceCode = "REEFER_PLUGIN", mandatory = false } } } }));
        Assert.Equal(HttpStatusCode.UnprocessableEntity, duplicate.StatusCode);
    }
    [Fact]
    public async Task SuspendedCustomerMaySubmitExistingContractAddendum()
    {
        var customer = await Customer(); var parent = await Active(customer);
        await ExecuteAsync("UPDATE customer.customer SET status='SUSPENDED',status_reason='suspended for test' WHERE id=@customer", new { customer });
        var a = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(a); await Approve("ADDENDUM", a, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        Assert.Equal("ACTIVE", (await Get(parent)).GetProperty("status").GetString());
    }
    [Fact]
    public async Task ApprovedContractCanCancelWithoutLosingOriginalAndFutureAddendumCannotCancelAlone()
    {
        var parent = await Create(await Customer(), Today.PlusDays(2), Today.PlusDays(30)); await Submit(parent);
        await Approve("CONTRACT", parent, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        var original = await Pdf("CONTRACT", parent);
        var a = await Addendum(parent, "PAYMENT_TERMS", Today.PlusDays(3), new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(a); await Approve("ADDENDUM", a, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Post, $"/api/v1/addenda/{a}/cancel", "{\"reason\":\"Attempt cancel\"}"), HttpStatusCode.Conflict);
        await Expect(await Send(SeedUser.SALESMGR, HttpMethod.Post, $"/api/v1/contracts/{parent}/cancel", "{\"reason\":\"Cancel before effective date\"}"), HttpStatusCode.OK);
        Assert.Equal(original.Content, (await Pdf("CONTRACT", parent)).Content);
        Assert.Equal("CANCELLED", await ScalarAsync<string>("SELECT status FROM contract.addendum WHERE id=@a", new { a }));
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM contract.contract_active_period WHERE contract_id=@parent", new { parent }));
    }
    [Fact]
    public async Task DueUnappliedBlocksHistoricalQueryAndCancelButDetailRemainsReadable()
    {
        var parent = await Active(await Customer());
        var a = await Addendum(parent, "PAYMENT_TERMS", Today.PlusDays(1), new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(a); await Approve("ADDENDUM", a, SeedUser.SALESMGR, SeedUser.LEGAL01, SeedUser.DIRECTOR);
        ((ContractTestClock)Fixture.App.Services.GetRequiredService<IBusinessClock>()).OffsetDays = 1;
        Assert.Equal(JsonValueKind.Null, (await Get(parent)).GetProperty("currentTerms").ValueKind);
        await Expect(await Send(SeedUser.SALES01, HttpMethod.Get, $"/api/v1/contracts/{parent}/terms"), HttpStatusCode.Conflict);
        await Expect(await Send(SeedUser.SALESMGR, HttpMethod.Post, $"/api/v1/contracts/{parent}/cancel", "{\"reason\":\"Cancel with due addendum\"}"), HttpStatusCode.Conflict);
        Assert.Equal("APPROVED", await ScalarAsync<string>("SELECT status FROM contract.addendum WHERE id=@a", new { a }));
        await using var scope = Fixture.App.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<IContractLifecycleService>().ApplyAddendumAsync(a, Today.PlusDays(1));
        await Expect(await Send(SeedUser.SALESMGR, HttpMethod.Post, $"/api/v1/contracts/{parent}/cancel", "{\"reason\":\"Cancel after catching up\"}"), HttpStatusCode.OK);
    }
    [Fact]
    public async Task SigningRequirementMismatchAndUnsupportedAddendumSigningFailClosed()
    {
        var parent = await Active(await Customer());
        var a = await Addendum(parent, "PAYMENT_TERMS", Today, new { paymentDays = 45, method = "BANK_TRANSFER" });
        await SubmitAddendum(a); await Approve("ADDENDUM", a, SeedUser.SALESMGR, SeedUser.LEGAL01);
        await ExecuteAsync("UPDATE identity.document_type SET requires_esign=true WHERE code='ADDENDUM'");
        try { await FinalApprovalFails(a, HttpStatusCode.Conflict); } finally { await ExecuteAsync("UPDATE identity.document_type SET requires_esign=false WHERE code='ADDENDUM'"); }
        var c = await Create(await Customer()); await Submit(c); await Approve("CONTRACT", c, SeedUser.SALESMGR, SeedUser.LEGAL01);
        await ExecuteAsync("UPDATE identity.document_type SET requires_esign=true WHERE code='CONTRACT'");
        try { await FinalApprovalFails(c, HttpStatusCode.Conflict); } finally { await ExecuteAsync("UPDATE identity.document_type SET requires_esign=false WHERE code='CONTRACT'"); }
    }
    [Fact]
    public async Task MissingPricingPreflightCannotSilentlySubmitPriceChange()
    {
        var parent = await Active(await Customer());
        var a = await Addendum(parent, "PRICE_CHANGE", Today, new { lines = new[] { new { serviceCode = "STO-CONT-DAY", unitPrice = 99, currency = "VND" } } });
        using var app = Fixture.App.WithWebHostBuilder(b => b.ConfigureServices(s => s.RemoveAll<IPriceChangePreflight>()));
        using var client = app.CreateClient(); client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", TestJwtIssuer.Bearer(SeedUser.SALES01));
        await Expect(await client.SendAsync(Json(HttpMethod.Post, $"/api/v1/addenda/{a}/submit", null, Guid.NewGuid().ToString())), HttpStatusCode.Conflict);
        Assert.Equal(0, await CountAsync("SELECT count(*) FROM workflow.workflow_instance WHERE document_id=@a", new { a }));
        Assert.Equal("DRAFT", await ScalarAsync<string>("SELECT status FROM contract.addendum WHERE id=@a", new { a }));
    }
}
