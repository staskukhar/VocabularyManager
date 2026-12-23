using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;

namespace VocabularyManager.UseCases.Interfaces
{
    public interface IWordStorageManager
    {
        Task<Word> GetWordById(int wordId);

        Task<Word> GetGlobalWord(int wordId);

        Task<PagedWordsResult> GetWordsPaged(int vocabularyId, int page, int pageSize, char? firstLetter);

        Task<int> DeleteWordById(int wordId);

        Task UpdateWord(UpdateWordRequest request);
    }
}
