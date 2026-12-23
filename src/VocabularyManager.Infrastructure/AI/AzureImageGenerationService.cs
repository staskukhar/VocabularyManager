using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.AI
{
    public class AzureImageGenerationService : IImageEnrichmentService
    {
        private readonly HttpClient _httpClient;
        private readonly string _deploymentName;

        public AzureImageGenerationService(string endpoint, string apiKey, string deploymentName)
        {
            _deploymentName = deploymentName;
            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(endpoint.TrimEnd('/') + "/openai/v1/")
            };
            _httpClient.DefaultRequestHeaders.Add("api-key", apiKey);
        }

        public async Task<byte[]> GenerateImageAsync(string wordContent, string? lexemeType, string? definition, CancellationToken ct)
        {
            string prompt = BuildPrompt(wordContent, lexemeType, definition);

            ImageGenerationRequest requestBody = new ImageGenerationRequest(
                Prompt: prompt,
                Model: _deploymentName,
                Size: "1024x1024",
                Quality: "low",
                N: 1);

            HttpResponseMessage response = await _httpClient.PostAsJsonAsync(
                "images/generations?api-version=preview",
                requestBody,
                cancellationToken: ct);

            response.EnsureSuccessStatusCode();

            ImageGenerationResponse? result = await response.Content.ReadFromJsonAsync<ImageGenerationResponse>(
                cancellationToken: ct);

            string base64 = result?.Data?.FirstOrDefault()?.B64Json
                ?? throw new InvalidOperationException("Image generation returned no data.");

            return Convert.FromBase64String(base64);
        }

        private static string BuildPrompt(string wordContent, string? lexemeType, string? definition)
        {
            string typeClause = string.IsNullOrWhiteSpace(lexemeType) ? string.Empty : $" ({lexemeType})";
            string defClause = string.IsNullOrWhiteSpace(definition) ? string.Empty : $": {definition}";
            return $"Simple vocabulary illustration for the word '{wordContent}'{typeClause}{defClause}. Clean, flat, educational style.";
        }

        private record ImageGenerationRequest(
            [property: JsonPropertyName("prompt")] string Prompt,
            [property: JsonPropertyName("model")] string Model,
            [property: JsonPropertyName("size")] string Size,
            [property: JsonPropertyName("quality")] string Quality,
            [property: JsonPropertyName("n")] int N);

        private record ImageGenerationResponse(
            [property: JsonPropertyName("data")] List<ImageData>? Data);

        private record ImageData(
            [property: JsonPropertyName("b64_json")] string? B64Json);
    }
}
