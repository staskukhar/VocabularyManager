using System.Text.Json;
using Microsoft.SemanticKernel;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.SemanticKernel.Connectors.AzureOpenAI;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Infrastructure.AI
{
    public class AzureWordEnrichmentService : IWordEnrichmentService
    {
        private readonly IChatCompletionService _chatCompletionService;

        public AzureWordEnrichmentService(Kernel kernel)
        {
            _chatCompletionService = kernel.GetRequiredService<IChatCompletionService>();
        }

        public async Task<string> GenerateExampleAsync(string wordContent, string? lexemeType, string? level, CancellationToken ct)
        {
            ChatHistory history = new ChatHistory();
            history.AddSystemMessage("You are a vocabulary assistant. Generate a single natural example sentence demonstrating the word's usage in context. Return only the sentence, no explanations.");
            history.AddUserMessage(BuildPrompt(wordContent, lexemeType, level));

            IReadOnlyList<ChatMessageContent> result = await _chatCompletionService.GetChatMessageContentsAsync(history, cancellationToken: ct);
            return result.FirstOrDefault()?.Content?.Trim() ?? string.Empty;
        }

        public async Task<IReadOnlyList<GeneratedMeaning>> GenerateMeaningsAsync(string wordContent, int maxMeanings, CancellationToken ct)
        {
            ChatHistory history = new ChatHistory();
            history.AddSystemMessage(
                $"You are a vocabulary assistant. List at most {maxMeanings} of the most common meanings of the word, most common first. " +
                "For each meaning give the part of speech in lowercase, a short learner-friendly definition, the CEFR level (A1, A2, B1, B2, C1 or C2) " +
                "and one natural example sentence that uses the word in that meaning.");
            history.AddUserMessage($"Word: {wordContent}");

            AzureOpenAIPromptExecutionSettings settings = new AzureOpenAIPromptExecutionSettings
            {
                ResponseFormat = typeof(MeaningsResponse)
            };

            IReadOnlyList<ChatMessageContent> result = await _chatCompletionService.GetChatMessageContentsAsync(history, settings, cancellationToken: ct);
            string content = result.FirstOrDefault()?.Content
                ?? throw new InvalidOperationException($"The model returned no content for word '{wordContent}'.");

            MeaningsResponse? response = JsonSerializer.Deserialize<MeaningsResponse>(content, JsonSerializerOptions.Web);
            return response?.Meanings?
                .Select(m => new GeneratedMeaning(m.PartOfSpeech, m.Definition, m.CefrLevel, m.Example))
                .ToList() ?? [];
        }

        private static string BuildPrompt(string wordContent, string? lexemeType, string? level)
        {
            string prompt = $"Word: {wordContent}";
            if (!string.IsNullOrEmpty(lexemeType)) prompt += $", Part of speech: {lexemeType}";
            if (!string.IsNullOrEmpty(level)) prompt += $", CEFR level: {level}";
            return prompt;
        }

        private sealed record MeaningsResponse(List<MeaningItem> Meanings);

        private sealed record MeaningItem(string PartOfSpeech, string Definition, string CefrLevel, string Example);
    }
}
