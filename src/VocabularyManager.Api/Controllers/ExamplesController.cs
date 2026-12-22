using Ardalis.Specification;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabularyManager.Api.Models;
using VocabularyManager.Core.Entities;
using VocabularyManager.Core.Specifications;

namespace VocabularyManager.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class ExamplesController : ControllerBase
    {
        private readonly IRepositoryBase<Example> _exampleRepository;

        public ExamplesController(IRepositoryBase<Example> exampleRepository)
        {
            _exampleRepository = exampleRepository;
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<ExampleDto>>> GetByMeaningId([FromQuery] int meaningId)
        {
            IReadOnlyList<Example> examples = await _exampleRepository.ListAsync(
                new ExamplesByMeaningIdSpecification(meaningId));

            IEnumerable<ExampleDto> dtos = examples.Select(e => new ExampleDto(e.Id, e.Sentence, e.IsAiGenerated, e.MeaningId));
            return Ok(dtos);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteById([FromRoute] int id)
        {
            Example? example = await _exampleRepository.GetByIdAsync(id);
            if (example is null) return NotFound();

            await _exampleRepository.DeleteAsync(example);
            await _exampleRepository.SaveChangesAsync();
            return Ok();
        }
    }
}
