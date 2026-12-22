using System.Net;
using System.Text;
using System.Text.Json;
using FluentAssertions;
using Microsoft.SemanticKernel;
using VocabularyManager.Infrastructure.AI;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UnitTests.Services
{
    public class AzureWordEnrichmentServiceTest
    {
        [Fact]
        public async Task Meanings_are_requested_as_json_schema_and_parsed()
        {
            string content = """{"meanings":[{"partOfSpeech":"adjective","definition":"having power","cefrLevel":"A2","example":"She is strong."}]}""";
            FakeChatHandler handler = new FakeChatHandler(content);
            Kernel kernel = Kernel.CreateBuilder()
                .AddAzureOpenAIChatCompletion(
                    "deployment", "https://example.services.ai.azure.com/", "key", httpClient: new HttpClient(handler))
                .Build();

            IReadOnlyList<GeneratedMeaning> meanings = await new AzureWordEnrichmentService(kernel)
                .GenerateMeaningsAsync("strong", 3, CancellationToken.None);

            meanings.Should().Equal(new GeneratedMeaning("adjective", "having power", "A2", "She is strong."));
            handler.RequestPath.Should().Be("/openai/deployments/deployment/chat/completions");
            handler.RequestBody.Should().Contain("\"json_schema\"").And.Contain("at most 3");
        }

        private sealed class FakeChatHandler(string content) : HttpMessageHandler
        {
            public string? RequestPath { get; private set; }

            public string? RequestBody { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                RequestPath = request.RequestUri!.AbsolutePath;
                RequestBody = await request.Content!.ReadAsStringAsync(cancellationToken);

                string response = JsonSerializer.Serialize(new
                {
                    id = "1",
                    @object = "chat.completion",
                    created = 0,
                    model = "deployment",
                    choices = new[] { new { index = 0, finish_reason = "stop", message = new { role = "assistant", content } } }
                });

                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(response, Encoding.UTF8, "application/json")
                };
            }
        }
    }
}
