using Ardalis.Specification;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using VocabularyManager.Core.Entities;
using VocabularyManager.Infrastructure.AI;
using VocabularyManager.Infrastructure.Messaging;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;
using VocabularyManager.UseCases.Services.StoreManagers;

namespace VocabularyManager.UnitTests.Services
{
    public class WordEnrichmentTest
    {
        private const int VocabularyId = 1;
        private const int WordId = 7;

        private readonly IWordRepository _wordRepository = Substitute.For<IWordRepository>();
        private readonly IRepositoryBase<Meaning> _meaningRepository = Substitute.For<IRepositoryBase<Meaning>>();
        private readonly IWordEnrichmentService _enrichmentService = Substitute.For<IWordEnrichmentService>();
        private readonly IEnrichmentPublisher _publisher = Substitute.For<IEnrichmentPublisher>();
        private List<Meaning> _savedMeanings = [];

        [Fact]
        public async Task New_word_without_meanings_publishes_meaning_generation()
        {
            await AddWords(new AddWordRequest { WordContent = "strong", Meanings = [], EnrichWithAi = true });

            await _publisher.Received(1).PublishAsync(new EnrichWordMessage(WordId, "strong"), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Existing_word_without_meanings_publishes_meaning_generation()
        {
            Word existingWord = new Word("strong") { Id = WordId, VocabularyId = VocabularyId };

            await AddWords(new AddWordRequest { WordContent = "strong", Meanings = [], EnrichWithAi = true }, existingWord);

            await _publisher.Received(1).PublishAsync(new EnrichWordMessage(WordId, "strong"), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Word_with_meanings_does_not_publish_meaning_generation()
        {
            await AddWords(new AddWordRequest
            {
                WordContent = "strong",
                Meanings = [new("adjective", "having power", "A2")],
                EnrichWithAi = true
            });

            await _publisher.DidNotReceive().PublishAsync(Arg.Any<EnrichWordMessage>(), Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Flag_off_publishes_nothing()
        {
            await AddWords(new AddWordRequest { WordContent = "strong", Meanings = [] });

            _publisher.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public async Task Generated_meanings_are_saved_once_with_their_examples()
        {
            GivenStoredWord(new Word("strong") { Id = WordId });
            GivenGenerated(new GeneratedMeaning("adjective", "having power", "a2", "She is strong."));

            await Consume();

            await _meaningRepository.Received(1).AddRangeAsync(Arg.Any<IEnumerable<Meaning>>(), Arg.Any<CancellationToken>());
            Meaning meaning = _savedMeanings.Should().ContainSingle().Subject;
            meaning.WordId.Should().Be(WordId);
            meaning.LexemeType.Should().Be("adjective");
            meaning.Level.Should().Be("A2");
            meaning.Examples.Should().ContainSingle().Which.IsAiGenerated.Should().BeTrue();
        }

        [Fact]
        public async Task Configured_maximum_is_respected()
        {
            GivenStoredWord(new Word("strong") { Id = WordId });
            GeneratedMeaning generated = new GeneratedMeaning("adjective", "having power", "A2", "She is strong.");
            GivenGenerated(generated, generated, generated);

            await Consume(maxMeanings: 2);

            _savedMeanings.Should().HaveCount(2);
            await _enrichmentService.Received(1).GenerateMeaningsAsync("strong", 2, Arg.Any<CancellationToken>());
        }

        [Fact]
        public async Task Invalid_model_output_is_cleaned()
        {
            GivenStoredWord(new Word("strong") { Id = WordId });
            GivenGenerated(
                new GeneratedMeaning("adjective", " ", "A2", "No definition."),
                new GeneratedMeaning("adjective", "no example", "A2", null),
                new GeneratedMeaning(new string('x', 101), new string('d', 2001), "advanced", new string('s', 2001)));

            await Consume();

            Meaning meaning = _savedMeanings.Should().ContainSingle().Subject;
            meaning.Level.Should().BeNull();
            meaning.LexemeType.Should().HaveLength(100);
            meaning.Definition.Should().HaveLength(2000);
            meaning.Examples.Single().Sentence.Should().HaveLength(2000);
        }

        [Fact]
        public async Task Word_with_meanings_is_left_unchanged()
        {
            GivenStoredWord(new Word("strong") { Id = WordId, Meanings = [new Meaning("adjective", "having power", "A2")] });

            await Consume();

            _enrichmentService.ReceivedCalls().Should().BeEmpty();
            _meaningRepository.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public async Task Deleted_word_is_discarded_without_calling_the_model()
        {
            GivenStoredWord(null);

            await Consume();

            _enrichmentService.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public async Task No_usable_meaning_fails_the_message()
        {
            GivenStoredWord(new Word("strong") { Id = WordId });
            GivenGenerated();

            Func<Task> consume = () => Consume();

            await consume.Should().ThrowAsync<InvalidOperationException>();
            _meaningRepository.ReceivedCalls().Should().BeEmpty();
        }

        [Fact]
        public async Task Model_failure_saves_nothing()
        {
            GivenStoredWord(new Word("strong") { Id = WordId });
            _enrichmentService
                .GenerateMeaningsAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
                .ThrowsAsync(new HttpRequestException());

            Func<Task> consume = () => Consume();

            await consume.Should().ThrowAsync<HttpRequestException>();
            _meaningRepository.ReceivedCalls().Should().BeEmpty();
        }

        [Theory]
        [InlineData(null, 3)]
        [InlineData("", 3)]
        [InlineData("5", 5)]
        public void Maximum_is_read_from_configuration(string? value, int expected)
        {
            EnrichmentOptions.FromConfiguration(Configuration(value)).MaxMeaningsPerWord.Should().Be(expected);
        }

        [Theory]
        [InlineData("0")]
        [InlineData("-1")]
        [InlineData("three")]
        public void Invalid_maximum_fails_startup(string value)
        {
            Action read = () => EnrichmentOptions.FromConfiguration(Configuration(value));

            read.Should().Throw<InvalidOperationException>();
        }

        private static IConfiguration Configuration(string? maxMeanings) =>
            new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { [EnrichmentOptions.MaxMeaningsPerWordKey] = maxMeanings })
                .Build();

        private async Task AddWords(AddWordRequest request, Word? existingWord = null)
        {
            Vocabulary vocabulary = new Vocabulary("vocabulary", null) { Id = VocabularyId, Words = [] };
            if (existingWord != null) vocabulary.Words.Add(existingWord);

            IRepositoryBase<Vocabulary> vocabularyRepository = Substitute.For<IRepositoryBase<Vocabulary>>();
            vocabularyRepository
                .FirstOrDefaultAsync(Arg.Any<ISpecification<Vocabulary>>(), Arg.Any<CancellationToken>())
                .Returns(vocabulary);
            _wordRepository
                .AddAsync(Arg.Any<Word>(), Arg.Any<CancellationToken>())
                .Returns(call => new Word(call.Arg<Word>().WordContent) { Id = WordId, Meanings = call.Arg<Word>().Meanings });

            VocabularyStorageManager manager = new VocabularyStorageManager(
                Substitute.For<IMeaningStorageManager>(), vocabularyRepository, _wordRepository, _publisher);
            await manager.AddWords([request], VocabularyId);
        }

        private void GivenStoredWord(Word? word) =>
            _wordRepository
                .FirstOrDefaultAsync(Arg.Any<ISpecification<Word>>(), Arg.Any<CancellationToken>())
                .Returns(word);

        private void GivenGenerated(params GeneratedMeaning[] meanings) =>
            _enrichmentService
                .GenerateMeaningsAsync(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<CancellationToken>())
                .Returns(meanings);

        private async Task Consume(int maxMeanings = 3)
        {
            _ = _meaningRepository
                .AddRangeAsync(Arg.Do<IEnumerable<Meaning>>(meanings => _savedMeanings = meanings.ToList()), Arg.Any<CancellationToken>());

            WordEnrichmentConsumer consumer = new WordEnrichmentConsumer(
                _enrichmentService, _wordRepository, _meaningRepository, new EnrichmentOptions(maxMeanings));
            await consumer.HandleAsync(new EnrichWordMessage(WordId, "strong"), CancellationToken.None);
        }
    }
}
