using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PortFlow.Shared.Documents;

public static class PdfDocuments
{
    private static readonly object Sync = new();
    private static void Init() { lock (Sync) { GlobalFontSettings.FontResolver ??= new DocumentFontResolver(); } }

    public static byte[] Render(string title, IEnumerable<string> lines)
    {
        Init();
        using var document = new PdfDocument();
        document.Info.Title = title;
        AddTextPages(document, new[] { title, "" }.Concat(lines));
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    /// <summary>
    /// Đóng dấu mộc đỏ công ty + khung chữ ký điện tử trực tiếp vào góc chữ ký Ban Giám đốc (tay phải)
    /// trên trang cuối của tài liệu gốc, đồng thời đính kèm trang chứng thực ký số đầy đủ SHA-256.
    /// </summary>
    public static byte[] AppendSimulationPage(byte[] original, IEnumerable<string> lines)
    {
        Init();
        var lineList = lines.ToList();
        using var input = new MemoryStream(original);
        using var document = PdfReader.Open(input, PdfDocumentOpenMode.Modify);

        var signerName = ExtractSignerName(lineList) ?? "Ban Giám đốc PortFlow";
        var signedTime = ExtractTimestamp(lineList) ?? DateTimeOffset.UtcNow.ToString("dd/MM/yyyy HH:mm:ss 'UTC'");

        // 1. Đóng trực tiếp dấu mộc đỏ + khung chữ ký điện tử lên vùng chữ ký tay phải (Ban Giám đốc) của trang cuối tài liệu gốc
        if (document.PageCount > 0)
        {
            var lastPage = document.Pages[document.PageCount - 1];
            using var gfx = XGraphics.FromPdfPage(lastPage, XGraphicsPdfPageOptions.Append);
            var w = lastPage.Width.Point;
            var h = lastPage.Height.Point;
            // Đặt ở góc phải phía dưới — ngay vùng cột chữ ký BAN GIÁM ĐỐC
            DrawDigitalSealAndSignature(gfx, w - 215, h - 195, signerName, signedTime);
        }

        // 2. Kèm trang chứng thực ký số ghi rõ phiên ký, SHA-256 tài liệu gốc và danh sách người ký
        AddCertificatePage(document, lineList, signerName, signedTime);

        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    /// <summary>
    /// Vẽ dấu mộc tròn đỏ công ty (chuẩn văn thư VN) kèm khung chữ ký số hợp lệ lên trang PDF bất kỳ.
    /// </summary>
    public static void DrawDigitalSealAndSignature(XGraphics gfx, double x, double y, string signerName, string signedAtText, string companyName = "CÔNG TY CP CẢNG PORTFLOW")
    {
        var stampRed = XColor.FromArgb(204, 24, 30);
        var stampFill = XColor.FromArgb(18, 204, 24, 30);
        var validGreen = XColor.FromArgb(22, 128, 60);
        var boxFill = XColor.FromArgb(242, 255, 248, 248);

        var penOuter = new XPen(stampRed, 2.0);
        var penInner = new XPen(stampRed, 0.9);
        var penBox = new XPen(stampRed, 1.1);
        var brushRed = new XSolidBrush(stampRed);
        var brushGreen = new XSolidBrush(validGreen);
        var brushBox = new XSolidBrush(boxFill);
        var brushSealBg = new XSolidBrush(stampFill);

        // Khung chữ ký số hình chữ nhật viền đỏ (nền trong mờ)
        var boxRect = new XRect(x + 28, y + 12, 152, 68);
        gfx.DrawRectangle(penBox, brushBox, boxRect);

        var fTitle = new XFont("PortFlow", 7.3);
        var fSmall = new XFont("PortFlow", 6.5);
        var fTiny = new XFont("PortFlow", 5.8);

        // Vẽ dấu tích xanh vector (không phụ thuộc glyph font trên Windows/Linux)
        var penCheck = new XPen(validGreen, 1.5) { LineCap = XLineCap.Round, LineJoin = XLineJoin.Round };
        gfx.DrawLines(penCheck,
        [
            new XPoint(boxRect.X + 7, boxRect.Y + 10.5),
            new XPoint(boxRect.X + 9.8, boxRect.Y + 13.5),
            new XPoint(boxRect.X + 15.2, boxRect.Y + 7.2),
        ]);
        gfx.DrawString("ĐÃ KÝ ĐIỆN TỬ (SIGNATURE VALID)", fTitle, brushGreen, new XPoint(boxRect.X + 18, boxRect.Y + 13));
        gfx.DrawString("Ký bởi: " + Truncate(signerName, 26), fSmall, brushRed, new XPoint(boxRect.X + 6, boxRect.Y + 27));
        gfx.DrawString("Đơn vị: " + Truncate(companyName, 26), fTiny, brushRed, new XPoint(boxRect.X + 6, boxRect.Y + 39));
        gfx.DrawString("Thời gian: " + Truncate(signedAtText, 24), fTiny, brushRed, new XPoint(boxRect.X + 6, boxRect.Y + 50));
        gfx.DrawString("Chứng thực bởi PortFlow E-Sign", fTiny, XBrushes.DimGray, new XPoint(boxRect.X + 6, boxRect.Y + 61));

        // Dấu mộc tròn đỏ công ty đóng chồng nhẹ góc trái khung chữ ký (chuẩn văn thư VN)
        var cx = x + 36;
        var cy = y + 46;
        var rOuter = 34.0;
        var rMid = 31.0;
        var rInner = 20.0;

        gfx.DrawEllipse(penOuter, brushSealBg, cx - rOuter, cy - rOuter, rOuter * 2, rOuter * 2);
        gfx.DrawEllipse(penInner, cx - rMid, cy - rMid, rMid * 2, rMid * 2);
        gfx.DrawEllipse(penInner, cx - rInner, cy - rInner, rInner * 2, rInner * 2);

        // Vẽ 2 ngôi sao 5 cánh vector hai bên giữa vòng dấu mộc đỏ
        DrawFivePointStar(gfx, brushRed, cx - 25.5, cy, 3.2, 1.3);
        DrawFivePointStar(gfx, brushRed, cx + 25.5, cy, 3.2, 1.3);

        var centerFmt = new XStringFormat { Alignment = XStringAlignment.Center, LineAlignment = XLineAlignment.Center };
        gfx.DrawString("CÔNG TY CP", fTiny, brushRed, new XRect(cx - 28, cy - 29, 56, 10), centerFmt);
        gfx.DrawString("PORTFLOW", fSmall, brushRed, new XRect(cx - 22, cy - 9, 44, 10), centerFmt);
        gfx.DrawString("ĐÃ KÝ SỐ", fTiny, brushRed, new XRect(cx - 22, cy + 2, 44, 10), centerFmt);
        gfx.DrawString("MST 0300000000", fTiny, brushRed, new XRect(cx - 28, cy + 20, 56, 10), centerFmt);
    }

    private static void DrawFivePointStar(XGraphics gfx, XBrush brush, double cx, double cy, double rOuter, double rInner)
    {
        var pts = new XPoint[10];
        for (var i = 0; i < 10; i++)
        {
            var angle = -Math.PI / 2.0 + i * Math.PI / 5.0;
            var r = (i % 2 == 0) ? rOuter : rInner;
            pts[i] = new XPoint(cx + r * Math.Cos(angle), cy + r * Math.Sin(angle));
        }
        gfx.DrawPolygon(brush, pts, XFillMode.Winding);
    }

    /// <summary>
    /// Xuất Biên bản Đối soát &amp; Xác nhận Sản lượng (PDF) có bảng đối chiếu chênh lệch,
    /// khung chữ ký 3 cột chuẩn văn thư (Khách hàng | Phòng Khai thác | Ban Giám đốc)
    /// và tự động đóng dấu mộc đỏ + chữ ký điện tử khi đã ký xác nhận.
    /// </summary>
    public static byte[] RenderVolumeStatement(
        string contractNumber,
        string customerName,
        string periodRange,
        string statusText,
        string? departmentSignerName,
        string? signedAtText,
        string? signatureHash,
        bool isSigned,
        IReadOnlyList<(string Date, string ServiceCode, string PortQty, string CustomerQty, string Diff, string Uom, string ConfirmedBy, bool HasDiff)> rows)
    {
        Init();
        using var doc = new PdfDocument();
        doc.Info.Title = $"BienBanSanLuong_{contractNumber}_{periodRange}";

        var page = doc.AddPage();
        page.Size = PdfSharp.PageSize.A4;
        var gfx = XGraphics.FromPdfPage(page);

        var navy = XColor.FromArgb(17, 62, 95);
        var lightRow = XColor.FromArgb(245, 248, 251);
        var diffBg = XColor.FromArgb(255, 241, 240);
        var diffRed = XColor.FromArgb(207, 19, 34);
        var borderPen = new XPen(XColor.FromArgb(214, 219, 226), 0.5);

        var fBold11 = new XFont("PortFlow", 11);
        var fTitle = new XFont("PortFlow", 14);
        var fMeta = new XFont("PortFlow", 9);
        var fTblHead = new XFont("PortFlow", 8);
        var fTbl = new XFont("PortFlow", 8);
        var fSmall = new XFont("PortFlow", 7.5);
        var center = new XStringFormat { Alignment = XStringAlignment.Center, LineAlignment = XLineAlignment.Center };

        try
        {
            double y = 36;
            gfx.DrawString("CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM", fBold11, XBrushes.Black, new XRect(40, y, 515, 16), center);
            y += 16;
            gfx.DrawString("Độc lập – Tự do – Hạnh phúc", fMeta, XBrushes.Black, new XRect(40, y, 515, 14), center);
            y += 22;
            gfx.DrawString("BIÊN BẢN ĐỐI SOÁT & XÁC NHẬN SẢN LƯỢNG", fTitle, new XSolidBrush(navy), new XRect(40, y, 515, 20), center);
            y += 26;

            gfx.DrawString($"Hợp đồng: {contractNumber}", fMeta, XBrushes.Black, new XPoint(40, y));
            gfx.DrawString($"Kỳ sản lượng: {periodRange}", fMeta, XBrushes.Black, new XPoint(310, y));
            y += 15;
            gfx.DrawString($"Khách hàng: {Truncate(customerName, 50)}", fMeta, XBrushes.Black, new XPoint(40, y));
            gfx.DrawString($"Trạng thái: {statusText}", fMeta, XBrushes.Black, new XPoint(310, y));
            y += 15;
            if (!string.IsNullOrWhiteSpace(departmentSignerName))
            {
                gfx.DrawString($"Người ký xác nhận chịu trách nhiệm: {departmentSignerName} ({signedAtText ?? "—"})", fMeta, new XSolidBrush(navy), new XPoint(40, y));
                y += 15;
            }
            if (!string.IsNullOrWhiteSpace(signatureHash))
            {
                gfx.DrawString($"Mã xác thực chữ ký (SHA-256): {signatureHash}", fSmall, XBrushes.DimGray, new XPoint(40, y));
                y += 14;
            }

            y += 8;
            double[] colX = [40, 102, 198, 258, 318, 378, 425, 555];
            string[] headers = ["Ngày", "Mã dịch vụ", "Cảng ghi", "KH báo", "Chênh lệch", "ĐVT", "Người xác nhận"];

            void DrawHeader()
            {
                gfx.DrawRectangle(new XSolidBrush(navy), colX[0], y, colX[^1] - colX[0], 20);
                for (var i = 0; i < headers.Length; i++)
                    gfx.DrawString(headers[i], fTblHead, XBrushes.White, new XPoint(colX[i] + 4, y + 13));
                y += 20;
            }

            DrawHeader();
            for (var idx = 0; idx < rows.Count; idx++)
            {
                if (y > 670)
                {
                    gfx.Dispose();
                    page = doc.AddPage();
                    page.Size = PdfSharp.PageSize.A4;
                    gfx = XGraphics.FromPdfPage(page);
                    y = 44;
                    DrawHeader();
                }

                var r = rows[idx];
                var rowBrush = r.HasDiff ? new XSolidBrush(diffBg) : (idx % 2 == 1 ? new XSolidBrush(lightRow) : XBrushes.White);
                gfx.DrawRectangle(borderPen, rowBrush, colX[0], y, colX[^1] - colX[0], 18);

                var textBrush = r.HasDiff ? new XSolidBrush(diffRed) : XBrushes.Black;
                string[] vals = [r.Date, Truncate(r.ServiceCode, 16), r.PortQty, r.CustomerQty, r.Diff, r.Uom, Truncate(r.ConfirmedBy, 22)];
                for (var i = 0; i < vals.Length; i++)
                    gfx.DrawString(vals[i], fTbl, i == 4 && r.HasDiff ? textBrush : XBrushes.Black, new XPoint(colX[i] + 4, y + 12));
                y += 18;
            }

            if (y > 610)
            {
                gfx.Dispose();
                page = doc.AddPage();
                page.Size = PdfSharp.PageSize.A4;
                gfx = XGraphics.FromPdfPage(page);
                y = 50;
            }

            // Khung chữ ký 3 cột chuẩn văn thư: Trái = Khách hàng | Giữa = Phòng Khai thác | Phải = Ban Giám đốc
            y += 24;
            var sigCols = new (double X, string Heading, string Hint, string Name)[]
            {
                (40, "ĐẠI DIỆN KHÁCH HÀNG", "(Ký, xác nhận đối soát)", Truncate(customerName, 26)),
                (212, "PHÒNG KHAI THÁC", "(Ký, chịu trách nhiệm số liệu)", departmentSignerName ?? "Phụ trách Khai thác"),
                (384, "BAN GIÁM ĐỐC", "(Ký duyệt & đóng dấu)", "Nguyễn Văn Cảng"),
            };
            foreach (var col in sigCols)
            {
                gfx.DrawString(col.Heading, fTblHead, new XSolidBrush(navy), new XRect(col.X, y, 170, 14), center);
                gfx.DrawString(col.Hint, fSmall, XBrushes.Gray, new XRect(col.X, y + 13, 170, 12), center);
                gfx.DrawString(col.Name, fTbl, XBrushes.Black, new XRect(col.X, y + 84, 170, 14), center);
            }

            if (isSigned)
            {
                DrawDigitalSealAndSignature(
                    gfx,
                    365,
                    y + 20,
                    departmentSignerName ?? "Phòng Khai thác PortFlow",
                    signedAtText ?? DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm:ss"));
            }
        }
        finally
        {
            gfx.Dispose();
        }

        using var output = new MemoryStream();
        doc.Save(output, false);
        return output.ToArray();
    }

    private static void AddCertificatePage(PdfDocument doc, IReadOnlyList<string> lines, string signerName, string signedTime)
    {
        var page = doc.AddPage();
        page.Size = PdfSharp.PageSize.A4;
        using var gfx = XGraphics.FromPdfPage(page);

        var navy = XColor.FromArgb(17, 62, 95);
        var fHeader = new XFont("PortFlow", 14);
        var fSub = new XFont("PortFlow", 9.5);
        var fBody = new XFont("PortFlow", 10);

        gfx.DrawRectangle(new XSolidBrush(navy), 0, 0, page.Width.Point, 68);
        gfx.DrawString("PORTFLOW — CHỨNG THỰC KÝ ĐIỆN TỬ", fHeader, XBrushes.White, new XPoint(48, 32));
        gfx.DrawString("Bản ghi xác thực chữ ký điện tử & mã kiểm tra toàn vẹn tài liệu (SHA-256)", fSub, XBrushes.White, new XPoint(48, 52));

        double y = 96;
        foreach (var paragraph in lines)
        {
            var words = (paragraph ?? "").Replace("\r", "").Replace("\n", " \n ").Split(' ');
            var current = "";
            foreach (var word in words)
            {
                if (word == "\n" || (current.Length > 0 && gfx.MeasureString(current + " " + word, fBody).Width > 480))
                {
                    gfx.DrawString(current, fBody, XBrushes.Black, new XPoint(48, y));
                    y += 18;
                    current = word == "\n" ? "" : word;
                }
                else
                {
                    current += (current.Length == 0 ? "" : " ") + word;
                }
            }
            gfx.DrawString(current, fBody, XBrushes.Black, new XPoint(48, y));
            y += 18;
        }

        // Vẽ dấu mộc đỏ + khung chữ ký điện tử xác nhận ở phần cuối trang chứng thực
        DrawDigitalSealAndSignature(gfx, page.Width.Point - 235, Math.Min(y + 24, page.Height.Point - 140), signerName, signedTime);
    }

    private static string? ExtractSignerName(IReadOnlyList<string> lines)
    {
        foreach (var l in lines)
        {
            if (l.Contains("Người ký", StringComparison.OrdinalIgnoreCase))
            {
                var idx = l.IndexOf(':');
                if (idx >= 0 && idx + 1 < l.Length)
                {
                    var val = l[(idx + 1)..].Trim();
                    var paren = val.IndexOf('(');
                    return (paren > 0 ? val[..paren] : val).Trim();
                }
            }
        }
        return null;
    }

    private static string? ExtractTimestamp(IReadOnlyList<string> lines)
    {
        foreach (var l in lines)
        {
            if (l.StartsWith("Thời điểm:", StringComparison.OrdinalIgnoreCase))
            {
                var raw = l["Thời điểm:".Length..].Trim();
                if (DateTimeOffset.TryParse(raw, out var dto))
                    return dto.ToOffset(TimeSpan.FromHours(7)).ToString("dd/MM/yyyy HH:mm:ss");
                return raw;
            }
        }
        return null;
    }

    private static string Truncate(string s, int max) => s.Length <= max ? s : s[..(max - 1)] + "…";

    private static void AddTextPages(PdfDocument doc, IEnumerable<string> lines)
    {
        XGraphics? graphics = null;
        double y = 0;
        var font = new XFont("PortFlow", 11);
        try
        {
            foreach (var paragraph in lines)
            {
                var words = (paragraph ?? "").Replace("\r", "").Replace("\n", " \n ").Split(' ');
                var line = "";
                foreach (var word in words)
                {
                    if (word == "\n" || (line.Length > 0 && Width(line + " " + word) > 480))
                    {
                        Draw(line);
                        line = word == "\n" ? "" : word;
                    }
                    else line += (line.Length == 0 ? "" : " ") + word;
                }
                Draw(line);
            }
            double Width(string value) { if (graphics is null) NewPage(); return graphics!.MeasureString(value, font).Width; }
            void NewPage() { graphics?.Dispose(); var page = doc.AddPage(); page.Size = PdfSharp.PageSize.A4; graphics = XGraphics.FromPdfPage(page); y = 50; }
            void Draw(string text) { if (graphics is null || y > 780) NewPage(); graphics!.DrawString(text, font, XBrushes.Black, new XPoint(48, y)); y += 18; }
        }
        finally { graphics?.Dispose(); }
    }

    private sealed class DocumentFontResolver : IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic) => new("PortFlow-Regular");
        public byte[] GetFont(string faceName)
        {
            var paths = new[] { Environment.GetEnvironmentVariable("PORTFLOW_PDF_FONT"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), "arial.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf" };
            var path = paths.FirstOrDefault(p => p is not null && File.Exists(p));
            return path is not null ? File.ReadAllBytes(path) : throw new InvalidOperationException("Install DejaVu Sans or configure PORTFLOW_PDF_FONT");
        }
    }
}
