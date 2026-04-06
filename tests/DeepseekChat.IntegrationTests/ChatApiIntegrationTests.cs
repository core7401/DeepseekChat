using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DeepseekChat.IntegrationTests;

public class ChatApiIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ChatApiIntegrationTests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task Bootstrap_ReturnsConversationId_AndInitialPayload()
    {
        var response = await _client.GetAsync("/api/chat/bootstrap");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        using var json = JsonDocument.Parse(body);
        var root = json.RootElement;

        var conversationId = root.GetProperty("conversationId").GetGuid();
        Assert.NotEqual(Guid.Empty, conversationId);
        Assert.True(root.TryGetProperty("messages", out _));
        Assert.True(root.TryGetProperty("documents", out _));
    }

    [Fact]
    public async Task SendPrompt_ReturnsAssistantReply_AndPersistsMessages()
    {
        var bootstrap = await _client.GetStringAsync("/api/chat/bootstrap");
        var conversationId = JsonDocument.Parse(bootstrap).RootElement.GetProperty("conversationId").GetGuid();

        using var form = new MultipartFormDataContent();
        form.Add(new StringContent(conversationId.ToString()), "conversationId");
        form.Add(new StringContent("resume ces informations"), "prompt");
        form.Add(new StringContent("deepseek-llm:latest"), "model");

        var fileContent = new ByteArrayContent(Encoding.UTF8.GetBytes("data test"));
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
        form.Add(fileContent, "files", "sample.txt");

        var sendResponse = await _client.PostAsync("/api/chat/send", form);

        Assert.Equal(HttpStatusCode.OK, sendResponse.StatusCode);

        var sendBody = await sendResponse.Content.ReadAsStringAsync();
        using var sendJson = JsonDocument.Parse(sendBody);
        var assistantReply = sendJson.RootElement.GetProperty("assistantReply").GetString();
        Assert.Equal("FAKE_ASSISTANT_REPLY", assistantReply);

        var reload = await _client.GetStringAsync($"/api/chat/bootstrap?conversationId={conversationId}");
        using var reloadJson = JsonDocument.Parse(reload);
        var messages = reloadJson.RootElement.GetProperty("messages").EnumerateArray().ToList();

        Assert.True(messages.Count >= 2);
        Assert.Contains(messages, m => m.GetProperty("role").GetString() == "user");
        Assert.Contains(messages, m => m.GetProperty("role").GetString() == "assistant");
    }
}
