using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.Api.Mappers;

internal static class MeaningMapper
{
    internal static Meaning ToEntity(AddMeaningRequest request) =>
        new Meaning(request.LexemeType, request.Definition, request.Level);

    internal static Meaning ToEntity(UpdateMeaningRequest request) =>
        new Meaning(request.LexemeType, request.Definition, request.Level)
        {
            Id = request.Id,
            WordId = request.WordId,
            Image = request.Image
        };
}
