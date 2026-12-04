namespace ontology_backend.DTOs;

public class AnalysisResultDto {
	public int AnalysisId { get; set; }
	public int AiSystemId { get; set; }
	public string AiSystemName { get; set; } = string.Empty;
	public string RiskCategory { get; set; } = string.Empty;        // np. HighRisk (nazwa klasy)
	public string RiskCategoryLabel { get; set; } = string.Empty;   // np. Wysokie ryzyko
	public List<ObligationDto> Obligations { get; set; } = new();
	public List<ExplanationStepDto> Explanation { get; set; } = new();
	public InputSnapshotDto? Input { get; set; }
	public DateTime AnalyzedAt { get; set; }
}

public class ObligationDto {
	public string Uri { get; set; } = string.Empty;
	public string Label { get; set; } = string.Empty;
	public string? Comment { get; set; }
	public string? Regulation { get; set; }       // np. Rozporządzenie (UE) 2024/1689 (AI Act)
	public string? Article { get; set; }          // np. AI Act, art. 9
	public string? ApplicableFrom { get; set; }   // yyyy-MM-dd
	public string Reason { get; set; } = string.Empty; // dlaczego obowiązek trafił na listę
}

public class ExplanationStepDto {
	public int Step { get; set; }
	public string Text { get; set; } = string.Empty;
}

// Migawka wejścia z momentu analizy: pozwala porównywać wyniki po zmianie parametrów systemu.
public class InputSnapshotDto {
	public string DomainUri { get; set; } = string.Empty;
	public string DomainLabel { get; set; } = string.Empty;
	public List<string> DataTypeUris { get; set; } = new();
	public List<string> DataTypeLabels { get; set; } = new();
	public string RoleUri { get; set; } = string.Empty;
	public string RoleLabel { get; set; } = string.Empty;
}
