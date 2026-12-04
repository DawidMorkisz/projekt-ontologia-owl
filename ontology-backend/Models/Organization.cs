namespace ontology_backend.Models;

public class Organization {
	public int Id { get; set; }
	public string Name { get; set; } = string.Empty;
	public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

	public List<AiSystem> Systems { get; set; } = new();
}
