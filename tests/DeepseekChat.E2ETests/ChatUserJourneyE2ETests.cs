using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace DeepseekChat.E2ETests;

public class ChatUserJourneyE2ETests : IClassFixture<TestWebApplicationFactory>
{
    private readonly HttpClient _client;

    public ChatUserJourneyE2ETests(TestWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HomePage_RendersChatUiElements()
    {
        var response = await _client.GetAsync("/");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Contains("id=\"chatForm\"", html);
        Assert.Contains("id=\"conversationsList\"", html);
        Assert.Contains("id=\"newConversationButton\"", html);
    }

    [Fact]
    public async Task FullConversationLifecycle_Works_FromCreateToDelete()
    {
        var createResponse = await _client.PostAsync("/api/chat/conversations", content: null);
        Assert.Equal(HttpStatusCode.OK, createResponse.StatusCode);

        var createdPayload = await createResponse.Content.ReadAsStringAsync();
        var conversationId = JsonDocument.Parse(createdPayload).RootElement.GetProperty("id").GetGuid();
        Assert.NotEqual(Guid.Empty, conversationId);

        using (var form = new MultipartFormDataContent())
        {
            form.Add(new StringContent(conversationId.ToString()), "conversationId");
            form.Add(new StringContent("analyse ce document"), "prompt");
            form.Add(new StringContent("deepseek-llm:latest"), "model");

            var doc = new ByteArrayContent(Encoding.UTF8.GetBytes("ligne 1\nligne 2"));
            doc.Headers.ContentType = new MediaTypeHeaderValue("text/plain");
            form.Add(doc, "files", "payload.txt");

            var sendResponse = await _client.PostAsync("/api/chat/send", form);
            Assert.Equal(HttpStatusCode.OK, sendResponse.StatusCode);

            var sendJson = JsonDocument.Parse(await sendResponse.Content.ReadAsStringAsync()).RootElement;
            Assert.Equal("E2E_FAKE_REPLY", sendJson.GetProperty("assistantReply").GetString());
            Assert.True(sendJson.GetProperty("documents").GetArrayLength() >= 1);
        }

        var renameBody = new StringContent("{\"title\":\"Conversation E2E\"}", Encoding.UTF8, "application/json");
        var renameResponse = await _client.PatchAsync($"/api/chat/conversations/{conversationId}/title", renameBody);
        Assert.Equal(HttpStatusCode.NoContent, renameResponse.StatusCode);

        var listResponse = await _client.GetAsync("/api/chat/conversations");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listJson = JsonDocument.Parse(await listResponse.Content.ReadAsStringAsync()).RootElement;
        Assert.Contains(listJson.EnumerateArray(), x => x.GetProperty("id").GetGuid() == conversationId && x.GetProperty("title").GetString() == "Conversation E2E");

        var deleteResponse = await _client.DeleteAsync($"/api/chat/conversations/{conversationId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listAfterDelete = JsonDocument.Parse(await _client.GetStringAsync("/api/chat/conversations")).RootElement;
        Assert.DoesNotContain(listAfterDelete.EnumerateArray(), x => x.GetProperty("id").GetGuid() == conversationId);
    }
}
