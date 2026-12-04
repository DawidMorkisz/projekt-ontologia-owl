using Microsoft.AspNetCore.Mvc;
using ontology_backend.DTOs;
using ontology_backend.Services;

namespace ontology_backend.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OntologyController : ControllerBase {
	private readonly OntologyService _ontologyService;

	public OntologyController(OntologyService ontologyService) {
		_ontologyService = ontologyService;
	}

	[HttpGet("classes")]
	public ActionResult<IEnumerable<OntologyNodeDto>> GetClasses() {
		return Ok(_ontologyService.GetClasses());
	}

	// Właściwości z rdfs:domain i rdfs:range
	[HttpGet("properties")]
	public ActionResult<IEnumerable<OntologyNodeDto>> GetProperties() {
		return Ok(_ontologyService.GetProperties());
	}

	// Drzewo hierarchii klas (rdfs:subClassOf)
	[HttpGet("hierarchy")]
	public ActionResult<IEnumerable<ClassTreeNodeDto>> GetHierarchy() {
		return Ok(_ontologyService.GetClassTree());
	}

	// Pola wyboru formularza: obszary, typy danych, role
	[HttpGet("options")]
	public ActionResult<OntologyOptionsDto> GetOptions() {
		return Ok(_ontologyService.GetOptions());
	}

	// Osobniki dowolnej klasy, np. api/ontology/individuals/Obligation
	[HttpGet("individuals/{className}")]
	public ActionResult<IEnumerable<OntologyOptionDto>> GetIndividuals(string className) {
		return Ok(_ontologyService.GetIndividualsOf(className));
	}
}
