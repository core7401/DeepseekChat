namespace DeepseekChat.Models.Api;

public record MessageDto(Guid Id, string Role, string Content, DateTime CreatedAtUtc);

public record DocumentDto(Guid Id, string FileName, long Length, DateTime UploadedAtUtc);

public record ConversationListItemDto(Guid Id, string Title, DateTime CreatedAtUtc, DateTime? LastActivityAtUtc, string LastMessagePreview);

public class ChatBootstrapResponse
{
    public Guid ConversationId { get; set; }
    public string ConversationTitle { get; set; } = string.Empty;
    public List<MessageDto> Messages { get; set; } = [];
    public List<DocumentDto> Documents { get; set; } = [];
}

public class SendPromptResponse
{
    public Guid ConversationId { get; set; }
    public string ConversationTitle { get; set; } = string.Empty;
    public string AssistantReply { get; set; } = string.Empty;
    public List<DocumentDto> Documents { get; set; } = [];
}

public class RenameConversationRequest
{
    public string Title { get; set; } = string.Empty;
}
