using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;

namespace PortFlow.Shared.Documents;

public static class PdfDocuments
{
    private static readonly object Sync = new();
    private static void Init(){lock(Sync){GlobalFontSettings.FontResolver ??= new DocumentFontResolver();}}
    public static byte[] Render(string title,IEnumerable<string> lines)
    {
        Init();using var document=new PdfDocument();document.Info.Title=title;
        AddTextPages(document,new[]{title,""}.Concat(lines));using var output=new MemoryStream();document.Save(output,false);return output.ToArray();
    }
    public static byte[] AppendSimulationPage(byte[] original,IEnumerable<string> lines)
    {
        Init();using var input=new MemoryStream(original);using var document=PdfReader.Open(input,PdfDocumentOpenMode.Modify);
        AddTextPages(document,new[]{"PORTFLOW — KÝ GIẢ LẬP", "Không phải chữ ký số có giá trị pháp lý.",""}.Concat(lines));
        using var output=new MemoryStream();document.Save(output,false);return output.ToArray();
    }
    private static void AddTextPages(PdfDocument doc,IEnumerable<string> lines)
    {
        XGraphics? graphics=null;double y=0;var font=new XFont("PortFlow",11);
        try{
            foreach(var paragraph in lines){
                var words=(paragraph??"").Replace("\r","").Replace("\n"," \n ").Split(' ');var line="";
                foreach(var word in words){
                    if(word=="\n" || (line.Length>0 && Width(line+" "+word)>480)){Draw(line);line=word=="\n"?"":word;}else line+=(line.Length==0?"":" ")+word;
                }
                Draw(line);
            }
            double Width(string value){if(graphics is null)NewPage();return graphics!.MeasureString(value,font).Width;}
            void NewPage(){graphics?.Dispose();var page=doc.AddPage();page.Size=PdfSharp.PageSize.A4;graphics=XGraphics.FromPdfPage(page);y=50;}
            void Draw(string text){if(graphics is null||y>780)NewPage();graphics!.DrawString(text,font,XBrushes.Black,new XPoint(48,y));y+=18;}
        }finally{graphics?.Dispose();}
    }
    private sealed class DocumentFontResolver:IFontResolver
    {
        public FontResolverInfo ResolveTypeface(string familyName,bool bold,bool italic)=>new("PortFlow-Regular");
        public byte[] GetFont(string faceName)
        {
            var paths=new[]{Environment.GetEnvironmentVariable("PORTFLOW_PDF_FONT"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts),"arial.ttf"),
                "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"};
            var path=paths.FirstOrDefault(p=>p is not null&&File.Exists(p));
            return path is not null?File.ReadAllBytes(path):throw new InvalidOperationException("Install DejaVu Sans or configure PORTFLOW_PDF_FONT");
        }
    }
}
