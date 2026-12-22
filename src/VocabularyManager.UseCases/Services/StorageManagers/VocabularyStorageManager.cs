using Ardalis.Specification;
using System.Collections.Immutable;
using VocabularyManager.Core.Entities;
using VocabularyManager.Core.Specifications;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Exceptions;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.UseCases.Services.StoreManagers
{
    public class VocabularyStorageManager : IVocabularyStorageManager
    {
        private readonly IMeaningStorageManager _meaningStorageManager;
        private readonly IRepositoryBase<Vocabulary> _vocabularyRepository;
        private readonly IWordRepository _wordRepository;
        private readonly IEnrichmentPublisher _enrichmentPublisher;

        public VocabularyStorageManager(
            IMeaningStorageManager meaningStorageManager,
            IRepositoryBase<Vocabulary> vocabularyRepository,
            IWordRepository wordRepository,
            IEnrichmentPublisher enrichmentPublisher)
        {
            _meaningStorageManager = meaningStorageManager;
            _vocabularyRepository = vocabularyRepository;
            _wordRepository = wordRepository;
            _enrichmentPublisher = enrichmentPublisher;
        }

        public async Task<ImmutableList<int>> AddWords(IEnumerable<AddWordRequest> requests, int vocabularyId)
        {
            Vocabulary? vocabulary = await _vocabularyRepository.FirstOrDefaultAsync(
                new VocabularyWithWordsSpecification(vocabularyId));
            if (vocabulary == null)
            {
                throw new EntityNotFoundException(nameof(Vocabulary), vocabularyId);
            }

            List<(Word Word, bool EnrichWithAi)> newWordEntries = [];
            List<(List<Meaning> Meanings, string WordContent)> pendingEnrichment = [];
            List<Word> pendingMeaningGeneration = [];

            foreach (AddWordRequest request in requests)
            {
                Word requestWord = MapToWord(request);

                Word? existingWord = vocabulary.Words.FirstOrDefault(
                    w => w.WordContent == requestWord.WordContent && w.VocabularyId == vocabularyId);

                if (existingWord != null)
                {
                    IEnumerable<int> addedMeaningIds = await _meaningStorageManager.AddMeanings(requestWord.Meanings, existingWord.Id);
                    if (request.EnrichWithAi && addedMeaningIds.Any())
                    {
                        List<Meaning> addedMeanings = requestWord.Meanings
                            .Where(m => addedMeaningIds.Contains(m.Id))
                            .ToList();
                        pendingEnrichment.Add((addedMeanings, request.WordContent));
                    }

                    if (request.EnrichWithAi && requestWord.Meanings.Count == 0)
                    {
                        pendingMeaningGeneration.Add(existingWord);
                    }
                }
                else
                {
                    requestWord.VocabularyId = vocabularyId;
                    Word addedWord = await _wordRepository.AddAsync(requestWord);
                    newWordEntries.Add((addedWord, request.EnrichWithAi));

                    if (request.EnrichWithAi && requestWord.Meanings.Count == 0)
                    {
                        pendingMeaningGeneration.Add(addedWord);
                    }
                }
            }

            await _vocabularyRepository.SaveChangesAsync();

            foreach ((Word newWord, bool enrichWithAi) in newWordEntries)
            {
                if (newWord.Meanings.Count > 0)
                {
                    await _meaningStorageManager.AddMeanings(newWord.Meanings, newWord.Id);
                    if (enrichWithAi)
                    {
                        pendingEnrichment.Add((newWord.Meanings, newWord.WordContent));
                    }
                }
            }

            foreach ((List<Meaning> meanings, string wordContent) in pendingEnrichment)
            {
                foreach (Meaning meaning in meanings.Where(m => m.Id > 0))
                {
                    await _enrichmentPublisher.PublishAsync(
                        new EnrichMeaningMessage(meaning.Id, wordContent, meaning.LexemeType, meaning.Level),
                        CancellationToken.None);
                }
            }

            foreach (Word word in pendingMeaningGeneration)
            {
                await _enrichmentPublisher.PublishAsync(
                    new EnrichWordMessage(word.Id, word.WordContent),
                    CancellationToken.None);
            }

            return newWordEntries.Select(entry => entry.Word.Id).ToImmutableList();
        }

        public async Task<int> AddWord(Word word, int vocabularyId)
        {
            Vocabulary? vocabulary = await _vocabularyRepository.GetByIdAsync(vocabularyId);
            if (vocabulary == null)
            {
                throw new EntityNotFoundException(nameof(Vocabulary), vocabularyId);
            }

            WordByContentAndVocabularySpecification spec = new(word.WordContent, vocabularyId);
            Word? existingWord = await _wordRepository.FirstOrDefaultAsync(spec);
            if (existingWord != null)
            {
                throw new DuplicateWordException(word.WordContent, vocabularyId);
            }

            vocabulary.Words.Add(word);
            await _vocabularyRepository.SaveChangesAsync();
            return word.Id;
        }

        public async Task<int> CreateVocabulary(Vocabulary vocabulary)
        {
            Vocabulary createdVocabulary = await _vocabularyRepository.AddAsync(vocabulary);
            await _vocabularyRepository.SaveChangesAsync();
            return createdVocabulary.Id;
        }

        public async Task<VocabularyDetailDto> GetVocabularyById(int vocabularyId)
        {
            Vocabulary vocabulary = await _vocabularyRepository.GetByIdAsync(vocabularyId) ??
                throw new EntityNotFoundException(nameof(Vocabulary), vocabularyId);

            int wordCount = await _wordRepository.CountAsync(
                new WordsQueryBuilder().ForVocabulary(vocabularyId).BuildCount());

            return new VocabularyDetailDto
            {
                Id = vocabulary.Id,
                Name = vocabulary.Name,
                SourceUrl = vocabulary.SourceUrl,
                WordCount = wordCount
            };
        }

        public async Task<IEnumerable<Vocabulary>> GetVocabularies(bool withWords)
        {
            return withWords ?
                await _vocabularyRepository.ListAsync(new VocabularyWithWordsSpecification()) :
                await _vocabularyRepository.ListAsync();
        }

        public async Task UpdateVocabulary(Vocabulary vocabulary)
        {
            await _vocabularyRepository.UpdateAsync(vocabulary);
            await _vocabularyRepository.SaveChangesAsync();
        }

        public async Task<int> Delete(int vocabularyId)
        {
            VocabularyWithWordsSpecification spec = new(vocabularyId);
            Vocabulary? vocabulary = await _vocabularyRepository.FirstOrDefaultAsync(spec);
            if (vocabulary == null)
            {
                throw new EntityNotFoundException(nameof(Vocabulary), vocabularyId);
            }

            await _vocabularyRepository.DeleteAsync(vocabulary);
            await _vocabularyRepository.SaveChangesAsync();
            return vocabularyId;
        }

        private static Word MapToWord(AddWordRequest request) =>
            new Word(request.WordContent)
            {
                Meanings = request.Meanings.Select(m => new Meaning(m.LexemeType, m.Definition, m.Level)).ToList()
            };
    }
}
