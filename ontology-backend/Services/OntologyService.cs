using System.Text.RegularExpressions;
using ontology_backend.DTOs;
using VDS.RDF;
using VDS.RDF.Parsing;
using VDS.RDF.Query;
using VDS.RDF.Query.Inference;

namespace ontology_backend.Services;

public class OntologyService {
	private const string NS = "http://example.org/ai-compliance#";
	private const string RdfsNs = "http://www.w3.org/2000/01/rdf-schema#";

	private const string Prefixes = @"
		PREFIX : <http://example.org/ai-compliance#>
		PREFIX owl: <http://www.w3.org/2002/07/owl#>
		PREFIX rdf: <http://www.w3.org/1999/02/22-rdf-syntax-ns#>
		PREFIX rdfs: <http://www.w3.org/2000/01/rdf-schema#>
	";

	// Graf z samymi asercjami z pliku .owl (do przeglądarki ontologii: hierarchia klas, domain/range, osobniki).
	private readonly IGraph _asserted;

	// Graf asercji + wnioskowanie RDFS. Jest bazą do tworzenia grafów roboczych przy klasyfikacji.
	private readonly IGraph _graph;

	public OntologyService(IConfiguration configuration, IWebHostEnvironment env) {
		var relativePath = configuration["OntologySettings:FilePath"] ?? "OntologyFiles/ai-compliance.owl";
		var fullPath = Path.Combine(env.ContentRootPath, relativePath);

		if (!File.Exists(fullPath))
			throw new FileNotFoundException($"Nie znaleziono pliku ontologii pod ścieżką: {fullPath}");

		// RdfXmlParser obsługuje standardowe pliki .owl wyeksportowane z Protégé jako RDF/XML
		_asserted = new Graph();
		new RdfXmlParser().Load(_asserted, fullPath);

		// Wnioskowanie RDFS (dziedziczenie klas, subPropertyOf, domain/range) na osobnej kopii,
		// żeby hierarchia klas w przeglądarce pokazywała tylko to, co zapisano w ontologii.
		_graph = new Graph();
		_graph.Merge(_asserted);
		var reasoner = new RdfsReasoner();
		reasoner.Initialise(_graph);
		reasoner.Apply(_graph);
	}

	// =====================================================================
	//  PRZEGLĄDARKA ONTOLOGII
	// =====================================================================

	public List<OntologyNodeDto> GetClasses() {
		const string sparql = Prefixes + @"
			SELECT DISTINCT ?class ?label ?comment WHERE {
				?class a owl:Class .
				FILTER(isIRI(?class))
				OPTIONAL { ?class rdfs:label ?label }
				OPTIONAL { ?class rdfs:comment ?comment }
			}";

		var list = new List<OntologyNodeDto>();
		foreach (var row in Run(_asserted, sparql).Results) {
			var uri = Str(row, "class")!;
			list.Add(new OntologyNodeDto
			{
				Uri = uri,
				Name = ExtractLocalName(uri),
				Label = Str(row, "label"),
				Type = "Class",
				Description = Str(row, "comment")
			});
		}

		return list.OrderBy(n => n.Name).ToList();
	}

	// Właściwości razem z rdfs:domain i rdfs:range
	public List<OntologyNodeDto> GetProperties() {
		const string sparql = Prefixes + @"
			SELECT DISTINCT ?prop ?ptype ?label ?comment ?domain ?range WHERE {
				?prop a ?ptype .
				FILTER(?ptype IN (owl:ObjectProperty, owl:DatatypeProperty, owl:AnnotationProperty))
				FILTER(isIRI(?prop))
				OPTIONAL { ?prop rdfs:label ?label }
				OPTIONAL { ?prop rdfs:comment ?comment }
				OPTIONAL { ?prop rdfs:domain ?domain }
				OPTIONAL { ?prop rdfs:range ?range }
			}";

		var byUri = new Dictionary<string, OntologyNodeDto>();
		foreach (var row in Run(_asserted, sparql).Results) {
			var uri = Str(row, "prop")!;
			if (!byUri.TryGetValue(uri, out var node)) {
				node = new OntologyNodeDto
				{
					Uri = uri,
					Name = ExtractLocalName(uri),
					Label = Str(row, "label"),
					Type = ExtractLocalName(Str(row, "ptype") ?? "Property"),
					Description = Str(row, "comment")
				};
				byUri[uri] = node;
			}

			var domain = Str(row, "domain");
			if (domain != null && !node.Domains.Contains(ExtractLocalName(domain)))
				node.Domains.Add(ExtractLocalName(domain));

			var range = Str(row, "range");
			if (range != null && !node.Ranges.Contains(ExtractLocalName(range)))
				node.Ranges.Add(ExtractLocalName(range));
		}

		return byUri.Values.OrderBy(n => n.Name).ToList();
	}

	// Drzewo hierarchii klas (rdfs:subClassOf)
	public List<ClassTreeNodeDto> GetClassTree() {
		const string sparql = Prefixes + @"
			SELECT DISTINCT ?c ?label ?comment ?parent WHERE {
				?c a owl:Class .
				FILTER(isIRI(?c))
				OPTIONAL { ?c rdfs:subClassOf ?parent . FILTER(isIRI(?parent)) }
				OPTIONAL { ?c rdfs:label ?label }
				OPTIONAL { ?c rdfs:comment ?comment }
			}";

		var nodes = new Dictionary<string, ClassTreeNodeDto>();
		var parents = new Dictionary<string, HashSet<string>>();

		foreach (var row in Run(_asserted, sparql).Results) {
			var uri = Str(row, "c")!;
			if (!nodes.ContainsKey(uri)) {
				nodes[uri] = new ClassTreeNodeDto
				{
					Uri = uri,
					Name = ExtractLocalName(uri),
					Label = Str(row, "label"),
					Description = Str(row, "comment")
				};
				parents[uri] = new HashSet<string>();
			}

			var parent = Str(row, "parent");
			if (parent != null)
				parents[uri].Add(parent);
		}

		foreach (var (child, parentSet) in parents)
			foreach (var parent in parentSet)
				if (nodes.TryGetValue(parent, out var parentNode))
					parentNode.Children.Add(nodes[child]);

		foreach (var node in nodes.Values)
			node.Children = node.Children.OrderBy(c => c.Name).ToList();

		return nodes.Values
			.Where(n => parents[n.Uri].Count == 0 || parents[n.Uri].All(p => !nodes.ContainsKey(p)))
			.OrderBy(n => n.Name)
			.ToList();
	}

	// Osobniki klasy (razem z osobnikami jej podklas), np. "Domain", "DataCategory", "Role"
	public List<OntologyOptionDto> GetIndividualsOf(string classLocalName) {
		var rdfType = _asserted.CreateUriNode(new Uri(RdfSpecsHelper.RdfType));
		var subClassOf = _asserted.CreateUriNode(new Uri(RdfsNs + "subClassOf"));
		var root = _asserted.CreateUriNode(new Uri(NS + classLocalName));

		// klasa + wszystkie jej podklasy (po asercjach rdfs:subClassOf)
		var classes = new List<IUriNode> { root };
		for (var i = 0; i < classes.Count; i++) {
			foreach (var t in _asserted.GetTriplesWithPredicateObject(subClassOf, classes[i])) {
				if (t.Subject is IUriNode sub && !classes.Contains(sub))
					classes.Add(sub);
			}
		}

		var result = new Dictionary<string, OntologyOptionDto>();
		foreach (var cls in classes) {
			foreach (var t in _asserted.GetTriplesWithPredicateObject(rdfType, cls)) {
				if (t.Subject is not IUriNode ind)
					continue;

				var uri = ind.Uri.AbsoluteUri;
				var name = ExtractLocalName(uri);
				result[uri] = new OntologyOptionDto
				{
					Uri = uri,
					Name = name,
					Label = LabelOf(ind) ?? name,
					Description = CommentOf(ind),
					Group = cls.Uri.AbsoluteUri == root.Uri.AbsoluteUri ? null : (LabelOf(cls) ?? ExtractLocalName(cls.Uri.AbsoluteUri))
				};
			}
		}

		return result.Values.OrderBy(o => o.Group ?? string.Empty).ThenBy(o => o.Label).ToList();
	}

	// Pola wyboru formularza: obszar, typ danych, rola (wszystko prosto z ontologii)
	public OntologyOptionsDto GetOptions() => new()
	{
		Domains = GetIndividualsOf("Domain"),
		DataTypes = GetIndividualsOf("DataCategory"),
		Roles = GetIndividualsOf("Role")
	};

	public bool IsKnownIndividual(string uri, string classLocalName) =>
		GetIndividualsOf(classLocalName).Any(o => o.Uri == uri);

	public string GetLabel(string uri) =>
		LabelOf(_asserted.CreateUriNode(new Uri(uri))) ?? ExtractLocalName(uri);

	// =====================================================================
	//  WNIOSKOWANIE
	// =====================================================================

	// 1. Kopiuje ontologię do grafu roboczego (graf bazowy zostaje nietknięty, więc jest bezpieczny przy równoległych żądaniach).
	// 2. Tworzy w nim tymczasowego osobnika AISystem i podpina pod niego URI-e wybrane w formularzu.
	// 3. Uruchamia SPARQL po relacjach ontologii (hasDomain -> impliesRisk -> requiresObligation, usesData -> triggersObligation).
	// 4. Zwraca kategorię ryzyka, obowiązki i uzasadnienie (ścieżkę wnioskowania).
	public ClassificationResult Classify(string systemName, string domainUri, IReadOnlyCollection<string> dataTypeUris, string? roleUri) {
		var g = new Graph();
		g.Merge(_graph);

		var rdfType = g.CreateUriNode(new Uri(RdfSpecsHelper.RdfType));
		var sys = g.CreateUriNode(new Uri($"{NS}system_{Guid.NewGuid():N}"));
		g.Assert(sys, rdfType, g.CreateUriNode(new Uri(NS + "AISystem")));
		g.Assert(sys, g.CreateUriNode(new Uri(NS + "hasDomain")), g.CreateUriNode(new Uri(domainUri)));
		foreach (var dataUri in dataTypeUris)
			g.Assert(sys, g.CreateUriNode(new Uri(NS + "usesData")), g.CreateUriNode(new Uri(dataUri)));
		if (!string.IsNullOrWhiteSpace(roleUri))
			g.Assert(sys, g.CreateUriNode(new Uri(NS + "hasRole")), g.CreateUriNode(new Uri(roleUri)));

		// ---- krok 1: kategoria ryzyka wynikająca z obszaru (najwyższy poziom wygrywa)
		var riskQuery = new SparqlParameterizedString(Prefixes + @"
			SELECT ?risk ?riskLabel ?riskClass ?level ?domainLabel ?basisLabel ?regLabel ?from WHERE {
				@sys :hasDomain ?domain .
				?domain :impliesRisk ?risk .
				?risk :riskLevel ?level .
				?risk a ?riskClass .
				?riskClass rdfs:subClassOf :RiskCategory .
				FILTER(?riskClass != :RiskCategory)
				OPTIONAL { ?risk rdfs:label ?riskLabel }
				OPTIONAL { ?domain rdfs:label ?domainLabel }
				OPTIONAL { ?domain :appliesFrom ?from }
				OPTIONAL {
					?domain :legalBasis ?basis .
					?basis rdfs:label ?basisLabel .
					OPTIONAL { ?basis :partOf ?reg . ?reg rdfs:label ?regLabel }
				}
			} ORDER BY DESC(?level)");
		riskQuery.SetUri("sys", sys.Uri);

		var top = Run(g, riskQuery).Results.FirstOrDefault();

		string riskUri, riskName, riskLabel, domainLabel;
		string? basisLabel = null, regLabel = null, domainFrom = null;

		if (top != null) {
			riskUri = Str(top, "risk")!;
			riskName = ExtractLocalName(Str(top, "riskClass")!);
			riskLabel = Str(top, "riskLabel") ?? riskName;
			domainLabel = Str(top, "domainLabel") ?? GetLabel(domainUri);
			basisLabel = Str(top, "basisLabel");
			regLabel = Str(top, "regLabel");
			domainFrom = Str(top, "from");
		} else {
			// obszar nieznany lub bez powiązania z kategorią ryzyka
			riskUri = NS + "Risk_Minimal";
			riskName = "MinimalRisk";
			riskLabel = GetLabel(riskUri);
			domainLabel = GetLabel(domainUri);
		}

		// ---- krok 2: obowiązki (z kategorii ryzyka, z typów danych i z obszaru), z filtrem po roli
		var roleFilter = string.IsNullOrWhiteSpace(roleUri)
			? string.Empty
			: "FILTER(NOT EXISTS { ?obl :appliesToRole ?anyRole } || EXISTS { ?obl :appliesToRole @role })";

		var oblQuery = new SparqlParameterizedString((Prefixes + @"
			SELECT DISTINCT ?obl ?label ?comment ?source ?via ?articleLabel ?regLabel ?from WHERE {
				{ @risk :requiresObligation ?obl . BIND(""risk"" AS ?source) }
				UNION
				{ @sys :usesData ?via . ?via :triggersObligation ?obl . BIND(""data"" AS ?source) }
				UNION
				{ @sys :hasDomain ?via . ?via :triggersObligation ?obl . BIND(""domain"" AS ?source) }
				#ROLEFILTER#
				OPTIONAL { ?obl rdfs:label ?label }
				OPTIONAL { ?obl rdfs:comment ?comment }
				OPTIONAL { ?obl :appliesFrom ?from }
				OPTIONAL {
					?obl :definedIn ?article .
					OPTIONAL { ?article rdfs:label ?articleLabel }
					OPTIONAL { ?article :partOf ?reg . ?reg rdfs:label ?regLabel }
				}
			}").Replace("#ROLEFILTER#", roleFilter));
		oblQuery.SetUri("sys", sys.Uri);
		oblQuery.SetUri("risk", new Uri(riskUri));
		if (!string.IsNullOrWhiteSpace(roleUri))
			oblQuery.SetUri("role", new Uri(roleUri));

		var byUri = new Dictionary<string, ObligationDto>();
		var viaData = new Dictionary<string, List<string>>();
		var viaDomain = new List<string>();

		foreach (var row in Run(g, oblQuery).Results) {
			var oblUri = Str(row, "obl")!;
			var source = Str(row, "source") ?? string.Empty;
			var via = Str(row, "via");
			var articleLabel = Str(row, "articleLabel");

			var reason = source switch
			{
				"risk" => $"kategoria ryzyka «{riskLabel}»",
				"data" => $"typ danych «{(via != null ? GetLabel(via) : "?")}»",
				_ => $"obszar «{domainLabel}»"
			};

			if (!byUri.TryGetValue(oblUri, out var dto)) {
				dto = new ObligationDto
				{
					Uri = oblUri,
					Label = Str(row, "label") ?? ExtractLocalName(oblUri),
					Comment = Str(row, "comment"),
					Article = articleLabel,
					Regulation = Str(row, "regLabel"),
					ApplicableFrom = Str(row, "from") ?? (source == "risk" ? domainFrom : null),
					Reason = reason
				};
				byUri[oblUri] = dto;
			} else if (!dto.Reason.Contains(reason)) {
				dto.Reason += "; " + reason;
			}

			var shortName = articleLabel ?? dto.Label;
			if (source == "data" && via != null) {
				if (!viaData.TryGetValue(via, out var list))
					viaData[via] = list = new List<string>();
				if (!list.Contains(shortName))
					list.Add(shortName);
			} else if (source == "domain" && !viaDomain.Contains(shortName)) {
				viaDomain.Add(shortName);
			}
		}

		var obligations = byUri.Values
			.OrderBy(o => o.Uri.Contains("_AIAct_") ? 0 : 1)
			.ThenBy(o => ArticleNumber(o.Uri))
			.ThenBy(o => o.Label)
			.ToList();

		// ---- krok 3: uzasadnienie (explainability)
		var texts = new List<string>
		{
			$"System «{systemName}» zgłoszono w obszarze «{domainLabel}»."
		};

		if (top == null) {
			texts.Add($"Obszar nie jest powiązany w ontologii z żadną kategorią ryzyka, więc przyjęto «{riskLabel}».");
		} else {
			if (basisLabel != null)
				texts.Add($"Obszar ten wynika z przepisu: {basisLabel}" + (regLabel != null ? $" ({regLabel})." : "."));
			texts.Add($"Ontologia przypisuje temu obszarowi kategorię ryzyka «{riskLabel}»" +
					  (domainFrom != null ? $"; obowiązki dla tej kategorii stosuje się od {domainFrom}." : "."));
		}

		foreach (var dataUri in dataTypeUris) {
			var dataLabel = GetLabel(dataUri);
			texts.Add(viaData.TryGetValue(dataUri, out var triggered) && triggered.Count > 0
				? $"Typ danych «{dataLabel}» uruchamia obowiązki: {string.Join(", ", triggered)}."
				: $"Typ danych «{dataLabel}» nie uruchamia dodatkowych obowiązków.");
		}

		if (viaDomain.Count > 0)
			texts.Add($"Obszar «{domainLabel}» dodatkowo uruchamia obowiązki: {string.Join(", ", viaDomain)}.");

		if (!string.IsNullOrWhiteSpace(roleUri))
			texts.Add($"Rola «{GetLabel(roleUri)}»: uwzględniono obowiązki dotyczące tej roli oraz te, które nie są przypisane do konkretnej roli.");

		texts.Add($"Wynik: «{riskLabel}», liczba obowiązków: {obligations.Count}.");

		return new ClassificationResult
		{
			RiskCategoryUri = riskUri,
			RiskCategory = riskName,
			RiskCategoryLabel = riskLabel,
			Obligations = obligations,
			Explanation = texts.Select((t, i) => new ExplanationStepDto { Step = i + 1, Text = t }).ToList()
		};
	}

	// =====================================================================
	//  POMOCNICZE
	// =====================================================================

	private static SparqlResultSet Run(IGraph g, string sparql) =>
		g.ExecuteQuery(new SparqlQueryParser().ParseFromString(sparql)) as SparqlResultSet ?? new SparqlResultSet();

	private static SparqlResultSet Run(IGraph g, SparqlParameterizedString query) =>
		g.ExecuteQuery(new SparqlQueryParser().ParseFromString(query)) as SparqlResultSet ?? new SparqlResultSet();

	private static string? Str(ISparqlResult row, string name) {
		if (!row.HasValue(name))
			return null;

		var node = row[name];
		if (node == null)
			return null;

		return node is ILiteralNode lit ? lit.Value : node.ToString();
	}

	private string? LabelOf(INode node) => LiteralOf(node, "label");

	private string? CommentOf(INode node) => LiteralOf(node, "comment");

	private string? LiteralOf(INode node, string rdfsProperty) {
		var predicate = _asserted.CreateUriNode(new Uri(RdfsNs + rdfsProperty));
		return _asserted.GetTriplesWithSubjectPredicate(node, predicate)
			.Select(t => t.Object)
			.OfType<ILiteralNode>()
			.Select(l => l.Value)
			.FirstOrDefault();
	}

	private static int ArticleNumber(string uri) {
		var m = Regex.Match(ExtractLocalName(uri), @"Art(\d+)");
		return m.Success ? int.Parse(m.Groups[1].Value) : 999;
	}

	private static string ExtractLocalName(string uri) {
		var hashIndex = uri.LastIndexOf('#');
		if (hashIndex >= 0 && hashIndex < uri.Length - 1)
			return uri[(hashIndex + 1)..];

		var slashIndex = uri.LastIndexOf('/');
		return slashIndex >= 0 && slashIndex < uri.Length - 1 ? uri[(slashIndex + 1)..] : uri;
	}
}
