using System.Text;
using System.Text.Json;

namespace DeepseekChat.Services;

public interface IOllamaClient
{
    Task<string> GenerateAsync(string model, string prompt, CancellationToken cancellationToken);
}

public class OllamaClient(HttpClient httpClient, IConfiguration configuration) : IOllamaClient
{
    public async Task<string> GenerateAsync(string model, string prompt, CancellationToken cancellationToken)
    {
        var baseUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
        var endpoint = new Uri(new Uri(baseUrl), "/api/generate");

        var payload = new
        {
            model,
            prompt,
            stream = false,
            options = new
            {
                temperature = 0.2
            }
        };

        var json = JsonSerializer.Serialize(payload);
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };

        using var response = await httpClient.SendAsync(request, cancellationToken);
        var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException($"Echec Ollama ({(int)response.StatusCode}): {responseBody}");
        }

        using var document = JsonDocument.Parse(responseBody);
        if (!document.RootElement.TryGetProperty("response", out var responseValue))
        {
            throw new InvalidOperationException("Reponse Ollama invalide: champ 'response' absent.");
        }

        return responseValue.GetString() ?? string.Empty;
    }
}
