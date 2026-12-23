using Ardalis.Specification;
using VocabularyManager.Core.Entities;
using VocabularyManager.Core.Specifications;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Exceptions;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.UseCases.Services.StoreManagers
{
    public class WordStorageManager : IWordStorageManager
    {
        private readonly IWordRepository _wordRepository;
        private readonly IRepositoryBase<Vocabulary> _vocabularyRepository;
        private readonly IEnrichmentPublisher _enrichmentPublisher;

        public WordStorageManager(
            IWordRepository wordRepository,
            IRepositoryBase<Vocabulary> vocabularyRepository,
            IEnrichmentPublisher enrichmentPublisher)
        {
            _wordRepository = wordRepository;
            _vocabularyRepository = vocabularyRepository;
            _enrichmentPublisher = enrichmentPublisher;
        }

        public async Task<Word> GetWordById(int wordId)
        {
            WordByIdWithMeaningsSpecification spec = new(wordId);
            Word word = await _wordRepository.FirstOrDefaultAsync(spec) ??
                throw new EntityNotFoundException(nameof(Word), wordId);

            return word;
        }

        public async Task<Word> GetGlobalWord(int wordId)
        {
            Word sourceWord = await GetWordById(wordId);

            WordsByContentWithMeaningsSpecification spec = new(sourceWord.WordContent);
            List<Word> matchingWords = await _wordRepository.ListAsync(spec);

            List<Meaning> aggregatedMeanings = matchingWords
                .SelectMany(w => w.Meanings)
                .ToList();

            return new Word(sourceWord.WordContent)
            {
                Meanings = aggregatedMeanings
            };
        }

        public async Task<PagedWordsResult> GetWordsPaged(int vocabularyId, int page, int pageSize, char? firstLetter)
        {
            Vocabulary vocabulary = await _vocabularyRepository.GetByIdAsync(vocabularyId) ??
                throw new EntityNotFoundException(nameof(Vocabulary), vocabularyId);

            WordsQueryBuilder builder = new WordsQueryBuilder()
                .ForVocabulary(vocabulary.Id)
                .WithFirstLetter(firstLetter)
                .Page(page, pageSize);

            List<Word> words = await _wordRepository.ListAsync(builder.Build());
            int totalCount = await _wordRepository.CountAsync(builder.BuildCount());

            return new PagedWordsResult
            {
                Words = words.Select(ToWordDTO).ToList(),
                TotalCount = totalCount,
                Page = page,
                PageSize = pageSize
            };
        }

        public async Task<int> DeleteWordById(int wordId)
        {
            Word? wordToDelete = await _wordRepository.GetByIdAsync(wordId);
            if (wordToDelete is null)
                throw new EntityNotFoundException(nameof(Word), wordId);

            await _wordRepository.DeleteAsync(wordToDelete);
            await _wordRepository.SaveChangesAsync();

            return wordToDelete.Id;
        }

        public async Task UpdateWord(UpdateWordRequest request)
        {
            Word word = MapToWord(request);

            List<(Meaning Meaning, bool GenerateImage)> meaningsWantingImage = word.Meanings
                .Zip(request.Meanings, (meaning, req) => (meaning, req.GenerateImage))
                .Where(pair => pair.GenerateImage)
                .ToList();

            await _wordRepository.UpdateAsync(word);
            await _wordRepository.SaveChangesAsync();

            foreach ((Meaning meaning, bool _) in meaningsWantingImage.Where(p => p.Meaning.Id > 0))
            {
                await _enrichmentPublisher.PublishAsync(
                    new EnrichMeaningWithImageMessage(meaning.Id, word.WordContent, meaning.LexemeType, meaning.Definition),
                    CancellationToken.None);
            }
        }

        private static Word MapToWord(UpdateWordRequest request) =>
            new Word(request.WordContent)
            {
                Id = request.Id,
                VocabularyId = request.VocabularyId,
                Meanings = request.Meanings.Select(m => new Meaning(m.LexemeType, m.Definition, m.Level)
                {
                    Id = m.Id,
                    WordId = m.WordId,
                    Image = m.Image
                }).ToList()
            };

        private static WordDTO ToWordDTO(Word word) => new WordDTO
        {
            Id = word.Id,
            WordContent = word.WordContent,
            VocabularyId = word.VocabularyId,
            Meanings = word.Meanings.Select(m => new MeaningDTO
            {
                Id = m.Id,
                LexemeType = m.LexemeType,
                Definition = m.Definition,
                Level = m.Level,
                WordId = m.WordId
            }).ToList()
        };
    }
}
