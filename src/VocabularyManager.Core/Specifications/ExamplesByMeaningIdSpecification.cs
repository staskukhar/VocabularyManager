using Ardalis.Specification;
using VocabularyManager.Core.Entities;

namespace VocabularyManager.Core.Specifications
{
    public class ExamplesByMeaningIdSpecification : Specification<Example>
    {
        public ExamplesByMeaningIdSpecification(int meaningId)
        {
            Query.Where(e => e.MeaningId == meaningId);
        }
    }
}
