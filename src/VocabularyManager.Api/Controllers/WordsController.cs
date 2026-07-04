using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Immutable;
using VocabularyManager.Api.ActionFilters;
using VocabularyManager.Api.Mappers;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WordsController : ControllerBase
    {
        private readonly IWordStorageManager _wordStoreManager;
        private readonly IVocabularyStorageManager _vocabularyStoreManager;

        public WordsController(
            IWordStorageManager wordStoreManager,
            IVocabularyStorageManager vocabularyStoreManager)
        {
            _wordStoreManager = wordStoreManager;
            _vocabularyStoreManager = vocabularyStoreManager;
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Word>> GetWordById([FromRoute] int id)
        {
            Word word = await _wordStoreManager.GetWordById(id);
            return Ok(word);
        }

        [HttpGet("{id:int}/global")]
        public async Task<ActionResult<Word>> GetGlobalWord([FromRoute] int id)
        {
            Word word = await _wordStoreManager.GetGlobalWord(id);
            return Ok(word);
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(AddWordsValidationFilter))]
        public async Task<IActionResult> AddWords(
            [FromQuery] int vocabularyId,
            [FromBody] IEnumerable<AddWordRequest> words)
        {
            ImmutableList<int> ids = await _vocabularyStoreManager.AddWords(words.Select(WordMapper.ToEntity), vocabularyId);
            return Ok(ids);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteWord([FromRoute] int id)
        {
            await _wordStoreManager.DeleteWordById(id);
            return Ok($"Word by id: {id} removed successfuly.");
        }

        [HttpPut]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(UpdateWordValidationFilter))]
        public async Task<IActionResult> UpdateWord([FromBody] UpdateWordRequest request)
        {
            await _wordStoreManager.UpdateWord(WordMapper.ToEntity(request));
            return Ok();
        }
    }
}
