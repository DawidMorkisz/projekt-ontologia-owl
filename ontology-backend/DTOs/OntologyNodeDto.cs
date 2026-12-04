namespace ontology_backend.DTOs;

public class OntologyNodeDto {
	public string Uri { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string? Label { get; set; }
	public string Type { get; set; } = string.Empty; // Class, ObjectProperty, DatatypeProperty, AnnotationProperty
	public string? Description { get; set; }
	public List<string> Domains { get; set; } = new(); // tylko dla właściwości (rdfs:domain)
	public List<string> Ranges { get; set; } = new();  // tylko dla właściwości (rdfs:range)
}

// Węzeł drzewa hierarchii klas (rdfs:subClassOf)
public class ClassTreeNodeDto {
	public string Uri { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string? Label { get; set; }
	public string? Description { get; set; }
	public List<ClassTreeNodeDto> Children { get; set; } = new();
}

// Osobnik ontologii używany jako opcja w formularzu
public class OntologyOptionDto {
	public string Uri { get; set; } = string.Empty;
	public string Name { get; set; } = string.Empty;
	public string Label { get; set; } = string.Empty;
	public string? Description { get; set; }
	public string? Group { get; set; } // etykieta podklasy, np. "Obszar z Załącznika III"
}

public class OntologyOptionsDto {
	public List<OntologyOptionDto> Domains { get; set; } = new();
	public List<OntologyOptionDto> DataTypes { get; set; } = new();
	public List<OntologyOptionDto> Roles { get; set; } = new();
}
