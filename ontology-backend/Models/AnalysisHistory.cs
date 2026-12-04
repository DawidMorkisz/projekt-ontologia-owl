namespace ontology_backend.Models;

public class AnalysisHistory {
	public int Id { get; set; }
	public int AiSystemId { get; set; }
	public AiSystem? AiSystem { get; set; }

	public string RiskCategory { get; set; } = string.Empty;       // np. HighRisk
	public string RiskCategoryLabel { get; set; } = string.Empty;  // np. Wysokie ryzyko
	public string ResultJson { get; set; } = string.Empty;         // zserializowana lista ObligationDto
	public string ExplanationJson { get; set; } = string.Empty;    // zserializowana lista ExplanationStepDto
	public string InputSnapshotJson { get; set; } = string.Empty;  // wejście z momentu analizy (do porównań historii)
	public DateTime AnalyzedAt { get; set; } = DateTime.UtcNow;
}
