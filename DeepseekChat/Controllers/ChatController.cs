using System.Text;
using DeepseekChat.Data;
using DeepseekChat.Models;
using DeepseekChat.Models.Api;
using DeepseekChat.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DeepseekChat.Controllers;

[ApiController]
[Route("api/chat")]
public class ChatController(
    AppDbContext db,
    IOllamaClient ollamaClient,
    IDocumentTextExtractor textExtractor,
    IWebHostEnvironment environment,
    IConfiguration configuration) : ControllerBase
{
    private const long MaxFileSizeBytes = 5 * 1024 * 1024;

    [HttpGet("conversations")]
    public async Task<ActionResult<List<ConversationListItemDto>>> GetConversations(CancellationToken cancellationToken)
    {
        var conversations = await db.Conversations
            .Include(x => x.Messages)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(60)
            .ToListAsync(cancellationToken);

        var data = conversations
            .Select(c =>
            {
                var lastMessage = c.Messages
                    .OrderByDescending(m => m.CreatedAtUtc)
                    .FirstOrDefault();

                return new ConversationListItemDto(
                    c.Id,
                    c.Title,
                    c.CreatedAtUtc,
                    lastMessage?.CreatedAtUtc,
                    BuildPreview(lastMessage?.Content));
            })
            .OrderByDescending(x => x.LastActivityAtUtc ?? x.CreatedAtUtc)
            .ToList();

        return Ok(data);
    }

    [HttpPost("conversations")]
    public async Task<ActionResult<ConversationListItemDto>> CreateConversation(CancellationToken cancellationToken)
    {
        var conversation = new Conversation();
        db.Conversations.Add(conversation);
        await db.SaveChangesAsync(cancellationToken);

        return Ok(new ConversationListItemDto(conversation.Id, conversation.Title, conversation.CreatedAtUtc, null, string.Empty));
    }

    [HttpPatch("conversations/{conversationId:guid}/title")]
    public async Task<IActionResult> RenameConversation(
        [FromRoute] Guid conversationId,
        [FromBody] RenameConversationRequest request,
        CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations.FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        var title = request.Title?.Trim();
        if (string.IsNullOrWhiteSpace(title))
        {
            return BadRequest("Le titre ne peut pas etre vide.");
        }

        conversation.Title = title.Length <= 200 ? title : title[..200];
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("conversations/{conversationId:guid}")]
    public async Task<IActionResult> DeleteConversation([FromRoute] Guid conversationId, CancellationToken cancellationToken)
    {
        var conversation = await db.Conversations.FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);
        if (conversation is null)
        {
            return NotFound();
        }

        db.Conversations.Remove(conversation);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpGet("bootstrap")]
    public async Task<ActionResult<ChatBootstrapResponse>> Bootstrap([FromQuery] Guid? conversationId, CancellationToken cancellationToken)
    {
        var query = db.Conversations
            .Include(x => x.Messages)
            .Include(x => x.Documents)
            .AsQueryable();

        var conversation = conversationId.HasValue && conversationId.Value != Guid.Empty
            ? await query.FirstOrDefaultAsync(x => x.Id == conversationId.Value, cancellationToken)
            : await query.OrderByDescending(x => x.CreatedAtUtc).FirstOrDefaultAsync(cancellationToken);

        if (conversation is null)
        {
            conversation = new Conversation();
            db.Conversations.Add(conversation);
            await db.SaveChangesAsync(cancellationToken);
        }

        return Ok(new ChatBootstrapResponse
        {
            ConversationId = conversation.Id,
            ConversationTitle = conversation.Title,
            Messages = conversation.Messages
                .OrderBy(x => x.CreatedAtUtc)
                .Select(x => new MessageDto(x.Id, x.Role, x.Content, x.CreatedAtUtc))
                .ToList(),
            Documents = conversation.Documents
                .OrderByDescending(x => x.UploadedAtUtc)
                .Select(x => new DocumentDto(x.Id, x.FileName, x.Length, x.UploadedAtUtc))
                .ToList()
        });
    }

    [HttpPost("send")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    public async Task<ActionResult<SendPromptResponse>> Send(
        [FromForm] Guid conversationId,
        [FromForm] string prompt,
        [FromForm] string? model,
        [FromForm] List<IFormFile>? files,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(prompt))
        {
            return BadRequest("Le prompt est obligatoire.");
        }

        var conversation = await db.Conversations
            .Include(x => x.Messages)
            .Include(x => x.Documents)
            .FirstOrDefaultAsync(x => x.Id == conversationId, cancellationToken);

        if (conversation is null)
        {
            conversation = new Conversation { Id = conversationId == Guid.Empty ? Guid.NewGuid() : conversationId };
            db.Conversations.Add(conversation);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (conversation.Title == "Nouveau chat")
        {
            conversation.Title = BuildTitleFromPrompt(prompt);
        }

        var uploadedDocs = new List<UploadedDocument>();
        if (files is { Count: > 0 })
        {
            var uploadRoot = Path.Combine(environment.ContentRootPath, "App_Data", "uploads");
            Directory.CreateDirectory(uploadRoot);

            foreach (var file in files)
            {
                if (file.Length == 0 || file.Length > MaxFileSizeBytes)
                {
                    continue;
                }

                var safeName = Path.GetFileName(file.FileName);
                var uniqueName = $"{Guid.NewGuid():N}_{safeName}";
                var storedPath = Path.Combine(uploadRoot, uniqueName);

                await using (var fs = System.IO.File.Create(storedPath))
                {
                    await file.CopyToAsync(fs, cancellationToken);
                }

                var extractedText = await textExtractor.ExtractTextAsync(file, cancellationToken);
                var doc = new UploadedDocument
                {
                    ConversationId = conversation.Id,
                    FileName = safeName,
                    ContentType = file.ContentType,
                    Length = file.Length,
                    StoredPath = storedPath,
                    ExtractedText = extractedText
                };

                uploadedDocs.Add(doc);
                db.UploadedDocuments.Add(doc);
            }
        }

        var userMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = "user",
            Content = prompt
        };
        db.ChatMessages.Add(userMessage);
        await db.SaveChangesAsync(cancellationToken);

        var context = BuildPromptContext(conversation, prompt, uploadedDocs);
        var selectedModel = string.IsNullOrWhiteSpace(model)
            ? configuration["Ollama:Model"] ?? "deepseek-llm:latest"
            : model;

        var assistantReply = await ollamaClient.GenerateAsync(selectedModel, context, cancellationToken);

        var assistantMessage = new ChatMessage
        {
            ConversationId = conversation.Id,
            Role = "assistant",
            Content = assistantReply
        };
        db.ChatMessages.Add(assistantMessage);
        await db.SaveChangesAsync(cancellationToken);

        var documents = await db.UploadedDocuments
            .Where(x => x.ConversationId == conversation.Id)
            .OrderByDescending(x => x.UploadedAtUtc)
            .Take(30)
            .Select(x => new DocumentDto(x.Id, x.FileName, x.Length, x.UploadedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new SendPromptResponse
        {
            ConversationId = conversation.Id,
            ConversationTitle = conversation.Title,
            AssistantReply = assistantReply,
            Documents = documents
        });
    }

    private static string BuildTitleFromPrompt(string prompt)
    {
        var clean = prompt.Trim().Replace("\r", " ").Replace("\n", " ");
        if (clean.Length == 0)
        {
            return "Nouveau chat";
        }

        return clean.Length <= 60 ? clean : clean[..60] + "...";
    }

    private static string BuildPreview(string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return string.Empty;
        }

        var clean = content.Trim().Replace("\r", " ").Replace("\n", " ");
        return clean.Length <= 80 ? clean : clean[..80] + "...";
    }

    private static string BuildPromptContext(Conversation conversation, string currentPrompt, IReadOnlyCollection<UploadedDocument> newDocs)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Tu es un assistant utile et precis.");
        sb.AppendLine("Reponds en francais, structure quand utile, et cite les limites si une information manque.");

        var history = conversation.Messages
            .OrderByDescending(x => x.CreatedAtUtc)
            .Take(8)
            .OrderBy(x => x.CreatedAtUtc)
            .ToList();

        if (history.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Historique recent:");
            foreach (var message in history)
            {
                sb.AppendLine($"[{message.Role}] {message.Content}");
            }
        }

        if (newDocs.Count > 0)
        {
            sb.AppendLine();
            sb.AppendLine("Documents fournis pour cette requete:");
            foreach (var doc in newDocs)
            {
                sb.AppendLine($"### Document: {doc.FileName}");
                sb.AppendLine(doc.ExtractedText);
                sb.AppendLine();
            }
        }

        sb.AppendLine();
        sb.AppendLine("Question utilisateur:");
        sb.AppendLine(currentPrompt);

        return sb.ToString();
    }
}
