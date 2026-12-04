namespace ontology_backend.Models;

public class AiSystem {
	public int Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public string Description { get; set; } = string.Empty;

	// Wejście do analizy to URI-e osobników z ontologii (a nie dowolne teksty).
	public string DomainUri { get; set; } = string.Empty;                 // np. http://example.org/ai-compliance#Domain_Employment
	public List<string> DataTypeUris { get; set; } = new();               // np. ...#Data_Biometric (Npgsql: text[])
	public string RoleUri { get; set; } = string.Empty;                   // np. ...#Role_Deployer

	public int? OrganizationId { get; set; }
	public Organization? Organization { get; set; }

	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
	public DateTime? UpdatedAt { get; set; }

	public List<AnalysisHistory> Analyses { get; set; } = new();
}
