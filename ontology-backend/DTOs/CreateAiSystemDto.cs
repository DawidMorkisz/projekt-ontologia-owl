using System.ComponentModel.DataAnnotations;

namespace ontology_backend.DTOs;

// Używane zarówno przy tworzeniu (POST), jak i aktualizacji (PUT) systemu AI.
public class CreateAiSystemDto {
	[Required, StringLength(200)]
	public string Name { get; set; } = string.Empty;

	[StringLength(2000)]
	public string Description { get; set; } = string.Empty;

	// URI osobnika klasy Domain, pobrane z GET api/ontology/options
	[Required]
	public string DomainUri { get; set; } = string.Empty;

	// URI-e osobników klasy DataCategory (może być pusta lista)
	public List<string> DataTypeUris { get; set; } = new();

	// URI osobnika klasy Role
	[Required]
	public string RoleUri { get; set; } = string.Empty;

	public int? OrganizationId { get; set; }
}
