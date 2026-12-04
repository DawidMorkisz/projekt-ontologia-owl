using System.ComponentModel.DataAnnotations;

namespace ontology_backend.DTOs;

public class CreateOrganizationDto {
	[Required, StringLength(200)]
	public string Name { get; set; } = string.Empty;
}
