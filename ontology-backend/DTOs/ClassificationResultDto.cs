namespace ontology_backend.DTOs;

// Wynik wnioskowania zwracany przez OntologyService.Classify
public class ClassificationResult {
	public string RiskCategoryUri { get; set; } = string.Empty;
	public string RiskCategory { get; set; } = string.Empty;        // nazwa klasy, np. HighRisk
	public string RiskCategoryLabel { get; set; } = string.Empty;
	public List<ObligationDto> Obligations { get; set; } = new();
	public List<ExplanationStepDto> Explanation { get; set; } = new();
}
