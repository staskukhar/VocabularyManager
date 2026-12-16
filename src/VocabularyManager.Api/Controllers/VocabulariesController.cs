using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VocabularyManager.Api.ActionFilters;
using VocabularyManager.Api.Mappers;
using VocabularyManager.Core.Entities;
using VocabularyManager.UseCases.DTOs;
using VocabularyManager.UseCases.Interfaces;

namespace VocabularyManager.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class VocabulariesController : ControllerBase
    {
        private readonly IVocabularyStorageManager _vocabularyStoreManager;
        private readonly IWordStorageManager _wordStoreManager;
        private readonly IAnkiExportService _ankiExportService;

        public VocabulariesController(
            IVocabularyStorageManager vocabularyStoreManager,
            IWordStorageManager wordStoreManager,
            IAnkiExportService ankiExportService)
        {
            _vocabularyStoreManager = vocabularyStoreManager;
            _wordStoreManager = wordStoreManager;
            _ankiExportService = ankiExportService;
        }

        [HttpPost]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(CreateVocabularyValidationFilter))]
        public async Task<IActionResult> CreateVocabulary([FromBody] CreateVocabularyRequest request)
        {
            int vocabularyId = await _vocabularyStoreManager.CreateVocabulary(VocabularyMapper.ToEntity(request));
            return Ok(vocabularyId);
        }

        [HttpGet]
        public async Task<IActionResult> GetVocabularies([FromQuery] bool withWords = false)
        {
            return Ok(await _vocabularyStoreManager.GetVocabularies(withWords));
        }

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetVocabularyDetailsById(int id)
        {
            VocabularyDetailDto vocabulary = await _vocabularyStoreManager.GetVocabularyById(id);
            return Ok(vocabulary);
        }

        [HttpPut]
        [Authorize(Roles = "Administrator")]
        [ServiceFilter(typeof(UpdateVocabularyValidationFilter))]
        public async Task<IActionResult> UpdateVocabularyWithRelations([FromBody] UpdateVocabularyRequest request)
        {
            Vocabulary vocabulary = VocabularyMapper.ToEntity(request);
            await _vocabularyStoreManager.UpdateVocabulary(vocabulary);
            return Ok(vocabulary);
        }

        [HttpDelete("{id:int}")]
        [Authorize(Roles = "Administrator")]
        public async Task<IActionResult> DeleteVocabularyById(int id)
        {
            return Ok(await _vocabularyStoreManager.Delete(id));
        }

        [HttpGet("{id:int}/words")]
        public async Task<IActionResult> GetWordsPaged(
            int id,
            [FromQuery] int page = 1,
            [FromQuery] int pageSize = 20,
            [FromQuery] char? firstLetter = null)
        {
            if (page < 1)
                return BadRequest("page must be >= 1.");
            if (!new[] { 5, 10, 20 }.Contains(pageSize))
                return BadRequest("pageSize must be 5, 10, or 20.");

            PagedWordsResult result = await _wordStoreManager.GetWordsPaged(id, page, pageSize, firstLetter);
            return Ok(result);
        }

        [HttpGet("{id:int}/export/anki")]
        public async Task<IActionResult> ExportToAnki(int id, CancellationToken ct)
        {
            var result = await _ankiExportService.ExportAsync(id, ct);
            if (result is null) return NotFound();
            return File(result.Content, "text/plain; charset=utf-8", result.FileName);
        }
    }
}
