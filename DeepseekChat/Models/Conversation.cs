namespace DeepseekChat.Models;

public class Conversation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get; set; } = "Nouveau chat";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public List<ChatMessage> Messages { get; set; } = [];
    public List<UploadedDocument> Documents { get; set; } = [];
}
