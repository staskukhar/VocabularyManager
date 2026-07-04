using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabularyManager.Api.ActionFilters;
using VocabularyManager.Api.Mappers;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class MeaningsController : ControllerBase
    {
        private readonly IMeaningStorageManager _meaningStorageManager;

        public MeaningsController(IMeaningStorageManager meaningStorageManager)
        {
            _meaningStorageManager = meaningStorageManager;
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(AddMeaningValidationFilter))]
        public async Task<IActionResult> AddMeaning(
            [FromQuery] int wordId,
            [FromBody] AddMeaningRequest request)
        {
            int id = await _meaningStorageManager.AddMeaning(MeaningMapper.ToEntity(request), wordId);
            return Ok(id);
        }

        [HttpPut]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(UpdateMeaningValidationFilter))]
        public async Task<IActionResult> UpdateMeaning([FromBody] UpdateMeaningRequest request)
        {
            await _meaningStorageManager.UpdateMeaning(MeaningMapper.ToEntity(request));
            return Ok();
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteMeaning([FromRoute] int id)
        {
            await _meaningStorageManager.DeleteMeaningById(id);
            return Ok($"Meaning with id: {id} removed successfully.");
        }
    }
}
