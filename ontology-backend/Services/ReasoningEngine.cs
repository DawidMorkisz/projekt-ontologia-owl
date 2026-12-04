using ontology_backend.DTOs;
using ontology_backend.Models;

namespace ontology_backend.Services;

// Cienka warstwa: cała logika klasyfikacji siedzi w ontologii (relacje hasDomain, impliesRisk,
// requiresObligation, usesData, triggersObligation), a nie w instrukcjach if w C#.
public class ReasoningEngine {
	private readonly OntologyService _ontologyService;

	public ReasoningEngine(OntologyService ontologyService) {
		_ontologyService = ontologyService;
	}

	public ClassificationResult Evaluate(AiSystem system) {
		return _ontologyService.Classify(system.Name, system.DomainUri, system.DataTypeUris, system.RoleUri);
	}
}
