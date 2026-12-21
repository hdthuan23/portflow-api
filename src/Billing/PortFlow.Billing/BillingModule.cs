using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PortFlow.Billing.Api;
using PortFlow.Shared.Domain;
using PortFlow.Shared.Persistence;
using PortFlow.Workflow.Api;
using PortFlow.ESign.Api;
using PortFlow.Identity.Api;
using PortFlow.Shared.Security;
using PortFlow.Shared.Events;
using PortFlow.Shared.Outbox;
using PortFlow.Notification.Infrastructure;
using PortFlow.Notification.Events;
using PortFlow.Shared.Time;
using PdfSharp.Pdf;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using System.Globalization;

namespace PortFlow.Billing;

public static class BillingModule
{
    public static WebApplicationBuilder AddPortFlowBilling(this WebApplicationBuilder builder)
    {
        builder.Services.AddScoped<BillingStore>();
        builder.Services.AddScoped<BillingService>();
        builder.Services.AddScoped<IPaymentSheetQuery, BillingCustomerQuery>();
        builder.Services.AddScoped<IApprovableDocumentHandler, BillingApprovalHandler>();
        builder.Services.AddScoped<ISignableDocumentHandler, BillingSigningHandler>();
        builder.Services.AddScoped<IDocumentRenderer, BillingDocumentRenderer>();
        builder.Services.AddScoped<BillingDocumentRenderer>();
        builder.Services.AddDomainEventListener<SigningCompleted, BillingNotifications<SigningCompleted>>();
        builder.Services.AddDomainEventListener<SigningFailed, BillingNotifications<SigningFailed>>();
        builder.Services.AddDomainEventListener<BillingIssued, BillingNotifications<BillingIssued>>();
        builder.Services.AddSingleton<IConstraintErrorMapping, BillingConstraintMapping>();
        builder.Services.AddControllers().AddApplicationPart(typeof(BillingModule).Assembly);
        return builder;
    }
}

internal sealed class BillingApprovalHandler(BillingService billing, BillingStore store) : IApprovableDocumentHandler
{
    public string DocumentType => "PAYMENT_SHEET";
    public Task OnStepStartedAsync(Guid id, int order, CancellationToken ct) => billing.WorkflowAsync(id, "UNDER_REVIEW", null, null, ct);
    public Task OnApprovedAsync(Guid id, ApprovalOutcome outcome, CancellationToken ct) => billing.WorkflowAsync(id, "APPROVED", outcome, null, ct);
    public Task OnRejectedAsync(Guid id, string? comment, CancellationToken ct) => billing.WorkflowAsync(id, "REJECTED", null, comment, ct);
    public Task OnRevisionRequestedAsync(Guid id, string? comment, CancellationToken ct) => billing.WorkflowAsync(id, "REVISION", null, comment, ct);
    public async Task<DocumentSummary> SummarizeAsync(Guid id, CancellationToken ct)
    {
        var sheet = await store.FindAsync(id, ct) ?? throw new DomainException(BillingError.NotFound);
        return new(sheet.Number, sheet.Kind == "ADJUSTMENT" ? "Điều chỉnh bảng thanh toán" : "Bảng thanh toán",
            await store.CustomerNameAsync(sheet.CustomerId, ct), sheet.GrandTotal, sheet.Currency);
    }
}

internal sealed class BillingSigningHandler(BillingService billing, BillingStore store, IUserDirectory users) : ISignableDocumentHandler
{
    public string DocumentType => "PAYMENT_SHEET";
    public async Task<SignableDocument> LoadForSigningAsync(Guid id, CancellationToken ct)
    {
        var sheet = await store.LockAsync(id, ct);
        IReadOnlyList<SignerSpec> signers = [];
        if (sheet.Status == "APPROVED")
        {
            var directors = (await users.FindActiveByRoleAsync("DIRECTOR", ct)).DistinctBy(u => u.Id).OrderBy(u => u.Id).ToArray();
            signers = directors.Select((u, i) => new SignerSpec(u.Id, u.FullName, u.Email ?? "", i + 1)).ToArray();
        }
        return new(DocumentType, id, sheet.Status, true, await store.DepartmentAsync(id, ct) ?? Guid.Empty, signers);
    }
    private async Task Check(Guid id, ICurrentUser actor, string permission, CancellationToken ct)
    {
        if (!actor.IsSystem && !actor.Permissions.Contains(permission)) throw new DomainException(SysErrorCode.SYS_FORBIDDEN);
        _ = await store.FindAsync(id, ct) ?? throw new DomainException(BillingError.NotFound);
    }
    public Task CheckReadAsync(Guid id, ICurrentUser actor, CancellationToken ct) => Check(id, actor, Permission.PAYMENT_SHEET_READ, ct);
    public Task CheckSendAsync(Guid id, ICurrentUser actor, CancellationToken ct) => Check(id, actor, Permission.PAYMENT_SHEET_SEND_ESIGN, ct);
    public Task OnSigningStartedAsync(Guid id, Guid sessionId, CancellationToken ct) => billing.SigningCallbackAsync(id, sessionId, "SIGNING", null, null, null, ct);
    public Task OnSignedAsync(Guid id, Guid sessionId, Guid fileId, string sha256, CancellationToken ct) => billing.SigningCallbackAsync(id, sessionId, "SIGNED", fileId, sha256, null, ct);
    public Task OnSigningFailedAsync(Guid id, Guid sessionId, string reason, CancellationToken ct) => billing.SigningCallbackAsync(id, sessionId, "APPROVED", null, null, reason, ct);
}

public sealed class BillingDocumentRenderer(BillingStore store) : IDocumentRenderer
{
    public string DocumentType => "PAYMENT_SHEET";
    private static readonly object FontLock = new();
    public async Task<RenderedDocument> RenderAsync(Guid id, CancellationToken ct = default)
    {
        var sheet = await store.FindAsync(id, ct) ?? throw new DomainException(BillingError.NotFound);
        var lines = await store.LinesAsync(id, ct);
        lock (FontLock)
            if (GlobalFontSettings.FontResolver is null) GlobalFontSettings.FontResolver = new BillingFonts();
        var customerName = await store.CustomerNameAsync(sheet.CustomerId, ct);
        var contract = await store.ContractAsync(sheet.ContractId, ct);
        var draft = sheet.Status is not ("APPROVED" or "SIGNING" or "SIGNED" or "ISSUED");
        var document = new MigraDoc.DocumentObjectModel.Document();
        document.Info.Title = sheet.Number;
        var normal = document.Styles["Normal"]!;
        normal.Font.Name = "DejaVu Sans"; normal.Font.Size = 9;
        normal.Font.Color = MigraDoc.DocumentObjectModel.Color.FromRgb(38, 51, 65);
        normal.ParagraphFormat.SpaceAfter = 5;
        var section = document.AddSection();
        section.PageSetup.PageFormat = MigraDoc.DocumentObjectModel.PageFormat.A4;
        section.PageSetup.TopMargin = MigraDoc.DocumentObjectModel.Unit.FromCentimeter(1.7);
        section.PageSetup.BottomMargin = MigraDoc.DocumentObjectModel.Unit.FromCentimeter(1.6);
        section.PageSetup.LeftMargin = MigraDoc.DocumentObjectModel.Unit.FromCentimeter(1.5);
        section.PageSetup.RightMargin = MigraDoc.DocumentObjectModel.Unit.FromCentimeter(1.5);
        var navy = MigraDoc.DocumentObjectModel.Color.FromRgb(17, 62, 95);
        var light = MigraDoc.DocumentObjectModel.Color.FromRgb(239, 245, 249);
        var brand = section.AddParagraph("PORTFLOW  /  THANH TOÁN DỊCH VỤ");
        brand.Format.Font.Size = 9; brand.Format.Font.Bold = true; brand.Format.Font.Color = navy;
        brand.Format.SpaceAfter = 15;
        var title = section.AddParagraph(sheet.Kind == "ADJUSTMENT" ? "BẢNG ĐIỀU CHỈNH THANH TOÁN" : "BẢNG THANH TOÁN");
        title.Format.Font.Size = 19; title.Format.Font.Bold = true; title.Format.Font.Color = navy;
        title.Format.SpaceAfter = 5;
        var number = section.AddParagraph("Số chứng từ: " + sheet.Number);
        number.Format.Font.Size = 10; number.Format.SpaceAfter = 12;
        var status = section.AddParagraph(draft ? "DỰ THẢO · CHƯA ĐƯỢC PHÊ DUYỆT" : "BẢNG TÍNH ĐÃ ĐƯỢC PHÊ DUYỆT");
        status.Format.Font.Bold = true; status.Format.Font.Size = 9;
        status.Format.Shading.Color = light; status.Format.SpaceAfter = 14;
        var info = section.AddTable(); info.Borders.Visible = false;
        info.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(3));
        info.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(15));
        void Info(string label, string value)
        {
            var row = info.AddRow(); row.Cells[0].AddParagraph(label).Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.Gray;
            row.Cells[1].AddParagraph(value); row.TopPadding = 3; row.BottomPadding = 3;
        }
        Info("Khách hàng", customerName ?? sheet.CustomerId.ToString());
        Info("Hợp đồng", contract?.Number ?? sheet.ContractId.ToString());
        Info("Kỳ thanh toán", $"{sheet.PeriodFrom:dd/MM/yyyy} - {sheet.PeriodTo:dd/MM/yyyy}");
        Info("Đơn vị tiền tệ", sheet.Currency);
        if (sheet.AdjustsSheetId is { } parent)
        {
            var source = await store.FindAsync(parent, ct);
            Info("Bảng gốc", source?.Number ?? parent.ToString());
            Info("Hướng điều chỉnh", sheet.AdjustmentEffect == "CREDIT" ? "Giảm công nợ (CREDIT)" : "Tăng công nợ (DEBIT)");
        }
        var heading = section.AddParagraph("CHI TIẾT DỊCH VỤ");
        heading.Format.Font.Bold = true; heading.Format.Font.Color = navy;
        heading.Format.SpaceBefore = 17; heading.Format.SpaceAfter = 8; heading.Format.KeepWithNext = true;
        var table = section.AddTable();
        double[] widths = [0.9, 4.9, 1.7, 2.7, 2.9, 2.3, 2.6];
        foreach (var width in widths) table.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(width));
        table.Format.Font.Size = 8;
        table.Borders.Color = MigraDoc.DocumentObjectModel.Color.FromRgb(217, 226, 233);
        table.Borders.Width = 0.5;
        table.TopPadding = 7; table.BottomPadding = 7; table.LeftPadding = 5; table.RightPadding = 5;
        var header = table.AddRow(); header.HeadingFormat = true; header.Shading.Color = navy;
        string[] headers = ["STT", "Dịch vụ / khoảng tính phí", "SL tính phí", "Đơn giá", "Thành tiền", "Thuế", "Cộng"];
        for (var i = 0; i < headers.Length; i++)
        { header.Cells[i].AddParagraph(headers[i]); header.Cells[i].Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.White; header.Cells[i].Format.Font.Bold = true; }
        string Amount(decimal value) => value.ToString("N2", CultureInfo.GetCultureInfo("vi-VN"));
        foreach (var line in lines)
        {
            var row = table.AddRow();
            if (line.LineNo % 2 == 0) row.Shading.Color = light;
            row.Cells[0].AddParagraph(line.LineNo.ToString());
            row.Cells[1].AddParagraph(line.ServiceNameSnapshot).Format.Font.Bold = true;
            var code = row.Cells[1].AddParagraph(line.ServiceCode);
            code.Format.Font.Size = 7; code.Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.Gray;
            row.Cells[1].AddParagraph($"{line.SegmentFrom:dd/MM/yyyy} - {line.SegmentTo:dd/MM/yyyy}").Format.Font.Size = 7;
            row.Cells[1].AddParagraph("Thực tế: " + line.ActualQuantity.ToString("N3", CultureInfo.GetCultureInfo("vi-VN")) + " " + line.UomSnapshot).Format.Font.Size = 7;
            row.Cells[2].AddParagraph(line.BilledQuantity.ToString("N3", CultureInfo.GetCultureInfo("vi-VN")));
            row.Cells[2].AddParagraph(line.UomSnapshot).Format.Font.Size = 7;
            row.Cells[3].AddParagraph(Amount(line.UnitPriceSnapshot));
            row.Cells[4].AddParagraph(Amount(line.Amount));
            row.Cells[5].AddParagraph(Amount(line.TaxAmount));
            row.Cells[5].AddParagraph(line.TaxRateSnapshot.ToString("P0", CultureInfo.GetCultureInfo("vi-VN"))).Format.Font.Size = 7;
            row.Cells[6].AddParagraph(Amount(line.Amount + line.TaxAmount));
            for (var i = 2; i < 7; i++) row.Cells[i].Format.Alignment = MigraDoc.DocumentObjectModel.ParagraphAlignment.Right;
        }
        var gap = section.AddParagraph(); gap.Format.SpaceAfter = 8;
        var totals = section.AddTable(); totals.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(10.5));
        totals.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(7.5));
        void Total(string label, decimal value, bool emphasis = false)
        {
            var row = totals.AddRow(); row.TopPadding = 6; row.BottomPadding = 6;
            row.Cells[0].AddParagraph(label); row.Cells[1].AddParagraph(Amount(value) + " " + sheet.Currency);
            row.Cells[1].Format.Alignment = MigraDoc.DocumentObjectModel.ParagraphAlignment.Right;
            if (emphasis) { row.Shading.Color = navy; row.Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.White; row.Format.Font.Bold = true; row.Format.Font.Size = 12; }
        }
        Total("Thành tiền trước thuế", sheet.Subtotal); Total("Thuế", sheet.TaxTotal); Total("TỔNG THANH TOÁN", sheet.GrandTotal, true);

        // Khung chữ ký 3 cột chuẩn văn thư: Trái = Khách hàng | Giữa = Phòng Kế toán | Phải = Ban Giám đốc
        var sigGap = section.AddParagraph(); sigGap.Format.SpaceBefore = 18;
        var sigTable = section.AddTable();
        sigTable.Borders.Visible = false;
        for (var i = 0; i < 3; i++) sigTable.AddColumn(MigraDoc.DocumentObjectModel.Unit.FromCentimeter(6.0));
        var sigRow = sigTable.AddRow();
        var reconciledName = await store.UserNameAsync(sheet.ReconciledBy, ct)
            ?? await store.UserNameAsync(sheet.CreatedBy, ct);
        var cols = new (string Heading, string Hint, string Name, string Role)[]
        {
            ("ĐẠI DIỆN KHÁCH HÀNG", "(Ký, xác nhận đối chiếu)", customerName ?? "Đại diện Khách hàng", "Bên sử dụng dịch vụ"),
            ("PHÒNG KẾ TOÁN", "(Ký, lập & đối soát)", reconciledName ?? "Kế toán lập bảng", sheet.ReconciledBy is not null ? "Đã ký xác nhận đối soát" : "Chịu trách nhiệm số liệu"),
            ("BAN GIÁM ĐỐC", "(Ký duyệt & đóng dấu)", "Nguyễn Văn Cảng", "Tổng Giám đốc"),
        };
        for (var i = 0; i < 3; i++)
        {
            var pHead = sigRow.Cells[i].AddParagraph(cols[i].Heading);
            pHead.Format.Alignment = MigraDoc.DocumentObjectModel.ParagraphAlignment.Center;
            pHead.Format.Font.Bold = true; pHead.Format.Font.Size = 9; pHead.Format.Font.Color = navy;
            var pHint = sigRow.Cells[i].AddParagraph(cols[i].Hint);
            pHint.Format.Alignment = MigraDoc.DocumentObjectModel.ParagraphAlignment.Center;
            pHint.Format.Font.Italic = true; pHint.Format.Font.Size = 7.5; pHint.Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.Gray;
            var pName = sigRow.Cells[i].AddParagraph("\n\n\n\n" + cols[i].Name + "\n" + cols[i].Role);
            pName.Format.Alignment = MigraDoc.DocumentObjectModel.ParagraphAlignment.Center;
            pName.Format.Font.Size = 8.5;
        }

        var note = section.AddParagraph(draft
            ? "Bản xem trước phục vụ đối chiếu và trình duyệt; không thay thế chứng từ đã ký hoặc phát hành."
            : "Số liệu được chụp tại thời điểm tính phí. Tệp đã ký số được đóng dấu và lưu riêng trong phiên ký điện tử.");
        note.Format.SpaceBefore = 14; note.Format.Font.Size = 8; note.Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.Gray;
        var footer = section.Footers.Primary.AddParagraph("PORTFLOW  •  " + sheet.Number + "                                      Trang ");
        footer.AddPageField(); footer.AddText(" / "); footer.AddNumPagesField();
        footer.Format.Font.Size = 7; footer.Format.Font.Color = MigraDoc.DocumentObjectModel.Colors.Gray;
        var renderer = new MigraDoc.Rendering.PdfDocumentRenderer { Document = document };
        renderer.RenderDocument(); using var output = new MemoryStream(); renderer.PdfDocument.Save(output, false);
        return new(sheet.Number + ".pdf", RenderedDocument.PDF, output.ToArray(), draft);
    }
    private sealed class BillingFonts : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string family, bool bold, bool italic) => new(bold ? "Billing.Bold" : "Billing.Regular");
        public byte[] GetFont(string face)
        {
            var assembly = typeof(BillingDocumentRenderer).Assembly;
            var suffix = face.EndsWith("Bold") ? "DejaVuSans-Bold.ttf" : "DejaVuSans.ttf";
            using var stream = assembly.GetManifestResourceStream(assembly.GetManifestResourceNames().Single(n => n.EndsWith(suffix)))!;
            using var output = new MemoryStream(); stream.CopyTo(output); return output.ToArray();
        }
    }
}

internal sealed class BillingNotifications<TEvent>(BillingStore billing, NotificationStore notifications, ITransactionRunner tx,
    IBusinessClock clock, DomainEventPublisher events) : IDomainEventListener<TEvent> where TEvent : IDomainEvent
{
    public Task HandleAsync(TEvent e, CancellationToken ct) => e switch
    {
        SigningCompleted done when done.DocumentType == "PAYMENT_SHEET" => Deliver(done, done.DocumentId, "Bảng thanh toán đã ký", "Ký điện tử hoàn tất.", ct),
        SigningFailed failed when failed.DocumentType == "PAYMENT_SHEET" => Deliver(failed, failed.DocumentId, "Ký bảng thanh toán chưa thành công", failed.Reason, ct),
        BillingIssued issued => Deliver(issued, issued.SheetId, "Bảng thanh toán đã phát hành", issued.Number, ct),
        _ => Task.CompletedTask
    };
    private Task Deliver(IDomainEvent e, Guid id, string title, string body, CancellationToken ct) => tx.ExecuteAsync(async token =>
    {
        var sheet = await billing.FindAsync(id, token) ?? throw new DomainException(BillingError.NotFound);
        var item = PortFlow.Notification.Domain.Notification.Create(sheet.CreatedBy, e.Metadata, e.GetType().Name,
            title, body, $"/billing/{id}", clock.Now());
        if (await notifications.InsertAsync(item, token))
            await events.PublishAsync(new NotificationCreated(e.Metadata with { EventId = PortFlow.Shared.Id.UuidV7.Next() }, item.Id, sheet.CreatedBy), token);
    }, ct);
}

internal sealed class BillingConstraintMapping : IConstraintErrorMapping
{
    public IReadOnlyDictionary<string, IErrorCode> Mappings { get; } = new Dictionary<string, IErrorCode>
    {
        ["uq_billing_original_period"] = BillingError.InvalidInput,
        ["uq_billing_line_no"] = BillingError.InvalidInput,
        ["payment_sheet_number_key"] = BillingError.InvalidInput,
        ["ck_billing_amount"] = BillingError.NegativeTotal,
        ["ck_billing_line_amount"] = BillingError.InvalidInput
    };
}
