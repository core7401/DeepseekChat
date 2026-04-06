using DeepseekChat.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DeepseekChat.E2ETests;

public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            services.RemoveAll(typeof(IOllamaClient));
            services.AddSingleton<IOllamaClient, FakeOllamaClient>();

            services.RemoveAll(typeof(IDocumentTextExtractor));
            services.AddSingleton<IDocumentTextExtractor, RealisticDocumentTextExtractor>();
        });
    }

    private sealed class FakeOllamaClient : IOllamaClient
    {
        public Task<string> GenerateAsync(string model, string prompt, CancellationToken cancellationToken)
            => Task.FromResult("E2E_FAKE_REPLY");
    }

    private sealed class RealisticDocumentTextExtractor : IDocumentTextExtractor
    {
        public async Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken)
        {
            await using var stream = file.OpenReadStream();
            using var reader = new StreamReader(stream);
            return await reader.ReadToEndAsync(cancellationToken);
        }
    }
}
