using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace DeepseekChat.Services;

public interface IDocumentTextExtractor
{
    Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken);
}

public class DocumentTextExtractor : IDocumentTextExtractor
{
    private const int MaxChars = 12000;
    private static readonly HashSet<string> AllowedTextExtensions =
    [
        ".txt",
        ".md",
        ".csv",
        ".json",
        ".log",
        ".xml",
        ".yaml",
        ".yml",
        ".pdf",
        ".docx"
    ];

    public async Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!AllowedTextExtensions.Contains(extension))
        {
            return $"[Fichier non textuel ou non supporte pour extraction automatique: {file.FileName}]";
        }

        string content;
        await using var stream = file.OpenReadStream();

        if (extension == ".pdf")
        {
            content = ExtractPdfText(stream);
        }
        else if (extension == ".docx")
        {
            content = ExtractDocxText(stream);
        }
        else
        {
            using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
            content = await reader.ReadToEndAsync(cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(content))
        {
            return $"[Aucun texte exploitable detecte dans {file.FileName}]";
        }

        if (content.Length <= MaxChars)
        {
            return content;
        }

        return content[..MaxChars] + "\n\n[Tronque automatiquement: document trop long]";
    }

    private static string ExtractPdfText(Stream stream)
    {
        stream.Position = 0;
        using var pdf = PdfDocument.Open(stream);
        var sb = new StringBuilder();

        foreach (var page in pdf.GetPages())
        {
            sb.AppendLine(page.Text);
        }

        return sb.ToString();
    }

    private static string ExtractDocxText(Stream stream)
    {
        stream.Position = 0;
        using var doc = WordprocessingDocument.Open(stream, false);
        var body = doc.MainDocumentPart?.Document?.Body;
        if (body is null)
        {
            return string.Empty;
        }

        var lines = body
            .Descendants<Text>()
            .Select(x => x.Text)
            .Where(x => !string.IsNullOrWhiteSpace(x));

        return string.Join(Environment.NewLine, lines);
    }
}
