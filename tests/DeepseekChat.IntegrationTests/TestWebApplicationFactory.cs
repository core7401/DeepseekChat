using DeepseekChat.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace DeepseekChat.IntegrationTests;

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
            services.AddSingleton<IDocumentTextExtractor, FakeDocumentTextExtractor>();
        });
    }

    private sealed class FakeOllamaClient : IOllamaClient
    {
        public Task<string> GenerateAsync(string model, string prompt, CancellationToken cancellationToken)
            => Task.FromResult("FAKE_ASSISTANT_REPLY");
    }

    private sealed class FakeDocumentTextExtractor : IDocumentTextExtractor
    {
        public Task<string> ExtractTextAsync(IFormFile file, CancellationToken cancellationToken)
            => Task.FromResult($"EXTRACTED::{file.FileName}");
    }
}
