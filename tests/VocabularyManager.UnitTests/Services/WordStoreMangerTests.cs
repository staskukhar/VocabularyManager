using Ardalis.Specification;
using AutoFixture;
using FluentAssertions;
using NSubstitute;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.Interfaces;
using VocabularyManager.UseCases.Services.StoreManagers;

namespace VocabularyManager.UnitTests.Services
{
    public class WordStoreMangerTests
    {
        Fixture _fixture;
        public WordStoreMangerTests()
        {
            _fixture = new Fixture();
        }

        [Fact]
        public async Task Delete_Word_By_Id_Test1()
        {
            //Arrange
            IWordRepository repository = Substitute.For<IWordRepository>();
            int wordId = _fixture.Create<int>();
            var word = new Word(_fixture.Create<string>()) { Id = wordId };
            repository
                .GetByIdAsync(Arg.Any<int>())
                .Returns(Task.FromResult<Word?>(word));
            repository
                .DeleteAsync(Arg.Any<Word>())
                .Returns(Task.CompletedTask);
            IRepositoryBase<Vocabulary> vocabularyRepository = Substitute.For<IRepositoryBase<Vocabulary>>();
            IWordStorageManager wordStoreService = new WordStorageManager(repository, vocabularyRepository);

            //Act
            int? deletedWordId = await wordStoreService.DeleteWordById(wordId);

            //Assert
            deletedWordId
                .Should().NotBeNull()
                .And.Be(wordId);
            wordId.Should().BeOfType(typeof(int));
        }

        [Fact]
        public async Task Update_Word_Test1()
        {
            //Arrange
            IWordRepository repository = Substitute.For<IWordRepository>();
            int wordId = _fixture.Create<int>();
            var word = new Word(_fixture.Create<string>()) { Id = wordId };
            repository
                .UpdateAsync(Arg.Any<Word>())
                .Returns(Task.CompletedTask);
            IRepositoryBase<Vocabulary> vocabularyRepository = Substitute.For<IRepositoryBase<Vocabulary>>();
            WordStorageManager wordStoreService = new WordStorageManager(repository, vocabularyRepository);

            //Act && Assert
            await wordStoreService.UpdateWord(word);
        }
    }
}
