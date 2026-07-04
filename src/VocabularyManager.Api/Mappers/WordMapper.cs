using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.Mappers;

internal static class WordMapper
{
    internal static Word ToEntity(AddWordRequest request) =>
        new Word(request.WordContent)
        {
            Meanings = request.Meanings.Select(MeaningMapper.ToEntity).ToList()
        };

    internal static Word ToEntity(UpdateWordRequest request) =>
        new Word(request.WordContent)
        {
            Id = request.Id,
            VocabularyId = request.VocabularyId,
            Meanings = request.Meanings.Select(MeaningMapper.ToEntity).ToList()
        };
}
