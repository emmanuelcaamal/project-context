namespace ProjectContext.Services;

public class PdfService
{
    public string ExtractText(Stream pdfStream)
    {
        try
        {
            using var reader = new iText.Kernel.Pdf.PdfReader(pdfStream);
            using var doc = new iText.Kernel.Pdf.PdfDocument(reader);
            var sb = new System.Text.StringBuilder();
            for (int i = 1; i <= doc.GetNumberOfPages(); i++)
            {
                var page = doc.GetPage(i);
                var text = iText.Kernel.Pdf.Canvas.Parser.PdfTextExtractor.GetTextFromPage(page);
                sb.AppendLine(text);
            }
            return sb.ToString();
        }
        catch (Exception ex)
        {
            return $"[Error extrayendo PDF: {ex.Message}]";
        }
    }
}
