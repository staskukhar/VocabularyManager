using Ardalis.Specification;
using VocabularyManager.Core.Entities;

namespace VocabularyManager.Core.Specifications
{
    public sealed class WordsQueryBuilder
    {
        private int _vocabularyId;
        private char? _firstLetter;
        private int _page = 1;
        private int _pageSize = 20;

        public WordsQueryBuilder ForVocabulary(int vocabularyId)
        {
            _vocabularyId = vocabularyId;
            return this;
        }

        public WordsQueryBuilder WithFirstLetter(char? letter)
        {
            _firstLetter = letter;
            return this;
        }

        public WordsQueryBuilder Page(int page, int pageSize)
        {
            _page = page;
            _pageSize = pageSize;
            return this;
        }

        public WordsPagedSpecification Build() => new(_vocabularyId, _firstLetter, _page, _pageSize);

        public WordsCountSpecification BuildCount() => new(_vocabularyId, _firstLetter);
    }

    public sealed class WordsPagedSpecification : Specification<Word>
    {
        internal WordsPagedSpecification(int vocabularyId, char? firstLetter, int page, int pageSize)
        {
            Query.Where(w => w.VocabularyId == vocabularyId);

            if (firstLetter.HasValue)
                Query.Where(w => w.WordContent.ToLower().StartsWith(firstLetter.Value.ToString()));

            Query.OrderBy(w => w.WordContent)
                 .Skip((page - 1) * pageSize)
                 .Take(pageSize)
                 .Include(w => w.Meanings);
        }
    }

    public sealed class WordsCountSpecification : Specification<Word>
    {
        internal WordsCountSpecification(int vocabularyId, char? firstLetter)
        {
            Query.Where(w => w.VocabularyId == vocabularyId);

            if (firstLetter.HasValue)
                Query.Where(w => w.WordContent.ToLower().StartsWith(firstLetter.Value.ToString()));
        }
    }
}
