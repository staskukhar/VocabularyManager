using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.Mappers;

internal static class VocabularyMapper
{
    internal static Vocabulary ToEntity(CreateVocabularyRequest request) =>
        new Vocabulary(request.Name, request.SourceUrl);

    internal static Vocabulary ToEntity(UpdateVocabularyRequest request) =>
        new Vocabulary(request.Name, request.SourceUrl)
        {
            Id = request.Id,
            Words = request.Words.Select(WordMapper.ToEntity).ToList()
        };
}
