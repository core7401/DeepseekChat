using System.Text;
using DeepseekChat.Services;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Microsoft.AspNetCore.Http;

namespace DeepseekChat.UnitTests;

public class DocumentTextExtractorTests
{
    private readonly DocumentTextExtractor _extractor = new();

    [Fact]
    public async Task ExtractTextAsync_TextFile_ReturnsContent()
    {
        var file = BuildFormFile("notes.txt", "Bonjour deepseek\nligne 2", "text/plain");

        var result = await _extractor.ExtractTextAsync(file, CancellationToken.None);

        Assert.Contains("Bonjour deepseek", result);
        Assert.Contains("ligne 2", result);
    }

    [Fact]
    public async Task ExtractTextAsync_UnsupportedExtension_ReturnsWarningMessage()
    {
        var file = BuildFormFile("archive.bin", "abcdef", "application/octet-stream");

        var result = await _extractor.ExtractTextAsync(file, CancellationToken.None);

        Assert.Contains("non supporte", result, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ExtractTextAsync_DocxFile_ReturnsExtractedText()
    {
        var docxBytes = BuildDocxBytes("Titre test", "Contenu principal DOCX");
        var stream = new MemoryStream(docxBytes);
        var file = new FormFile(stream, 0, stream.Length, "file", "sample.docx")
        {
            Headers = new HeaderDictionary(),
            ContentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        };

        var result = await _extractor.ExtractTextAsync(file, CancellationToken.None);

        Assert.Contains("Titre test", result);
        Assert.Contains("Contenu principal DOCX", result);
    }

    private static IFormFile BuildFormFile(string fileName, string content, string contentType)
    {
        var bytes = Encoding.UTF8.GetBytes(content);
        var stream = new MemoryStream(bytes);
        return new FormFile(stream, 0, bytes.Length, "file", fileName)
        {
            Headers = new HeaderDictionary(),
            ContentType = contentType
        };
    }

    private static byte[] BuildDocxBytes(params string[] lines)
    {
        using var stream = new MemoryStream();
        using (var document = WordprocessingDocument.Create(stream, WordprocessingDocumentType.Document, true))
        {
            var mainPart = document.AddMainDocumentPart();
            mainPart.Document = new Document();
            var body = new Body();

            foreach (var line in lines)
            {
                body.AppendChild(new Paragraph(new Run(new Text(line) { Space = SpaceProcessingModeValues.Preserve })));
            }

            mainPart.Document.AppendChild(body);
            mainPart.Document.Save();
        }

        return stream.ToArray();
    }
}
