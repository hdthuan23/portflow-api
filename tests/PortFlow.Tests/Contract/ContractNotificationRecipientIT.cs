using Microsoft.Extensions.DependencyInjection;
using PortFlow.Contract.Api;
using PortFlow.Tests.Support;
using PortFlow.Tests.Support.Security;

namespace PortFlow.Tests.Contract;

public sealed class ContractNotificationRecipientIT(IntegrationFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("APPROVED", "PENDING", true)]
    [InlineData("APPROVED", "IN_PROGRESS", true)]
    [InlineData("APPROVED", "SIGNED", true)]
    [InlineData("APPROVED", "FAILED", false)]
    [InlineData("ACTIVE", "SIGNED", false)]
    public async Task Resolves_owner_independent_of_signing_and_activation_state(
        string status, string signing, bool hasSubmitter)
    {
        var id = Guid.NewGuid();
        var number = $"NTF-{id}";
        var creator = SeedUser.SALES01.Id;
        Guid? submitter = hasSubmitter ? SeedUser.SALESMGR.Id : null;
        await ExecuteAsync("""
            INSERT INTO contract.contract(id,number,customer_id,title,effective_from,effective_to,value,
                payment_days,payment_method,status,requires_esign,signing_state,owner_department_id,submitter_id,created_by,updated_by)
            VALUES(@id,@number,@customer,'Notification recipient test',DATE '2075-01-01',DATE '2075-12-31',
                1,30,'BANK_TRANSFER',@status,true,@signing,@department,@submitter,@creator,@creator);
            """, new { id, number, customer = Guid.NewGuid(), status, signing, department = SeedUser.DEPT_KD, submitter, creator });

        Assert.Equal(new ContractNotificationRecipient(id, number, submitter ?? creator), await LookupAsync(id));
    }

    [Fact]
    public async Task Missing_contract_returns_null() => Assert.Null(await LookupAsync(Guid.NewGuid()));

    private async Task<ContractNotificationRecipient?> LookupAsync(Guid id)
    {
        await using var scope = Fixture.App.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<IContractQuery>().GetNotificationRecipientAsync(id);
    }
}
