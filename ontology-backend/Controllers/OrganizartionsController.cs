using Microsoft.AspNetCore.Mvc;
using ontology_backend.DTOs;
using ontology_backend.Models;
using ontology_backend.Services;

namespace ontology_backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrganizationsController : ControllerBase {
	private readonly ComplianceService _complianceService;

	public OrganizationsController(ComplianceService complianceService) {
		_complianceService = complianceService;
	}

	[HttpGet]
	public async Task<ActionResult<IEnumerable<Organization>>> GetAll() {
		return Ok(await _complianceService.GetOrganizationsAsync());
	}

	[HttpPost]
	public async Task<ActionResult<Organization>> Create([FromBody] CreateOrganizationDto dto) {
		var created = await _complianceService.CreateOrganizationAsync(dto);
		return CreatedAtAction(nameof(GetAll), new { id = created.Id }, created);
	}
}
