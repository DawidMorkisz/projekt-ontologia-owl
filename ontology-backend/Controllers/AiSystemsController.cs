using Microsoft.AspNetCore.Mvc;
using ontology_backend.DTOs;
using ontology_backend.Models;
using ontology_backend.Services;

namespace ontology_backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AiSystemsController : ControllerBase {
	private readonly ComplianceService _complianceService;

	public AiSystemsController(ComplianceService complianceService) {
		_complianceService = complianceService;
	}

	// GET api/aisystems?organizationId=1  (parametr opcjonalny)
	[HttpGet]
	public async Task<ActionResult<IEnumerable<AiSystem>>> GetAll([FromQuery] int? organizationId) {
		var systems = await _complianceService.GetAllSystemsAsync(organizationId);
		return Ok(systems);
	}

	[HttpGet("{id}")]
	public async Task<ActionResult<AiSystem>> GetById(int id) {
		var system = await _complianceService.GetSystemByIdAsync(id);
		if (system == null)
			return NotFound($"Nie znaleziono systemu AI o ID {id}.");

		return Ok(system);
	}

	[HttpPost]
	public async Task<ActionResult<AiSystem>> Create([FromBody] CreateAiSystemDto dto) {
		try {
			var created = await _complianceService.CreateSystemAsync(dto);
			return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
		} catch (ArgumentException ex) {
			return BadRequest(new { error = ex.Message });
		}
	}

	[HttpPut("{id}")]
	public async Task<ActionResult<AiSystem>> Update(int id, [FromBody] CreateAiSystemDto dto) {
		try {
			var updated = await _complianceService.UpdateSystemAsync(id, dto);
			if (updated == null)
				return NotFound($"Nie znaleziono systemu AI o ID {id}.");

			return Ok(updated);
		} catch (ArgumentException ex) {
			return BadRequest(new { error = ex.Message });
		}
	}

	[HttpPost("{id}/analyze")]
	public async Task<ActionResult<AnalysisResultDto>> Analyze(int id) {
		var result = await _complianceService.AnalyzeSystemAsync(id);
		if (result == null)
			return NotFound($"Nie znaleziono systemu AI o ID {id}.");

		return Ok(result);
	}

	// Historia analiz systemu (najnowsze pierwsze), wraz z migawką wejścia i uzasadnieniem
	[HttpGet("{id}/analyses")]
	public async Task<ActionResult<IEnumerable<AnalysisResultDto>>> GetAnalyses(int id) {
		var analyses = await _complianceService.GetAnalysesAsync(id);
		if (analyses == null)
			return NotFound($"Nie znaleziono systemu AI o ID {id}.");

		return Ok(analyses);
	}

	[HttpDelete("{id}")]
	public async Task<IActionResult> Delete(int id) {
		var deleted = await _complianceService.DeleteSystemAsync(id);
		if (!deleted)
			return NotFound();

		return NoContent();
	}
}
