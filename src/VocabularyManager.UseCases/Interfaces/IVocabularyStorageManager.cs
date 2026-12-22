using System.Collections.Immutable;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Interfaces
{
    public interface IVocabularyStorageManager
    {
        Task<int> AddWord(Word word, int wordListId);
        Task<ImmutableList<int>> AddWords(IEnumerable<AddWordRequest> requests, int vocabularyId);
        Task<int> CreateVocabulary(Vocabulary wordList);
        Task<IEnumerable<Vocabulary>> GetVocabularies(bool withWords);
        Task<VocabularyDetailDto> GetVocabularyById(int vocabularyId);
        Task UpdateVocabulary(Vocabulary wordList);
        Task<int> Delete(int vocabularyId);
    }
}
