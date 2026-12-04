using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ontology_backend.Data;
using ontology_backend.DTOs;
using ontology_backend.Models;

namespace ontology_backend.Services;

public class ComplianceService {
	private readonly AppDbContext _context;
	private readonly ReasoningEngine _reasoningEngine;
	private readonly OntologyService _ontologyService;

	public ComplianceService(AppDbContext context, ReasoningEngine reasoningEngine, OntologyService ontologyService) {
		_context = context;
		_reasoningEngine = reasoningEngine;
		_ontologyService = ontologyService;
	}

	// ---------------------------------------------------------------- organizacje

	public async Task<List<Organization>> GetOrganizationsAsync() {
		return await _context.Organizations.OrderBy(o => o.Name).ToListAsync();
	}

	public async Task<Organization> CreateOrganizationAsync(CreateOrganizationDto dto) {
		var organization = new Organization { Name = dto.Name.Trim() };
		_context.Organizations.Add(organization);
		await _context.SaveChangesAsync();
		return organization;
	}

	// ---------------------------------------------------------------- systemy AI

	public async Task<List<AiSystem>> GetAllSystemsAsync(int? organizationId = null) {
		var query = _context.AiSystems.Include(s => s.Analyses).AsQueryable();
		if (organizationId.HasValue)
			query = query.Where(s => s.OrganizationId == organizationId.Value);

		return await query.OrderByDescending(s => s.CreatedAt).ToListAsync();
	}

	public async Task<AiSystem?> GetSystemByIdAsync(int id) {
		return await _context.AiSystems
			.Include(s => s.Analyses)
			.FirstOrDefaultAsync(s => s.Id == id);
	}

	public async Task<AiSystem> CreateSystemAsync(CreateAiSystemDto dto) {
		await ValidateAsync(dto);

		var aiSystem = new AiSystem
		{
			Name = dto.Name.Trim(),
			Description = dto.Description,
			DomainUri = dto.DomainUri,
			DataTypeUris = dto.DataTypeUris.Distinct().ToList(),
			RoleUri = dto.RoleUri,
			OrganizationId = dto.OrganizationId,
			CreatedAt = DateTime.UtcNow
		};

		_context.AiSystems.Add(aiSystem);
		await _context.SaveChangesAsync();
		return aiSystem;
	}

	// Aktualizacja parametrów systemu. Kolejna analiza trafi do historii i można ją porównać z poprzednią.
	public async Task<AiSystem?> UpdateSystemAsync(int id, CreateAiSystemDto dto) {
		var system = await _context.AiSystems.FindAsync(id);
		if (system == null)
			return null;

		await ValidateAsync(dto);

		system.Name = dto.Name.Trim();
		system.Description = dto.Description;
		system.DomainUri = dto.DomainUri;
		system.DataTypeUris = dto.DataTypeUris.Distinct().ToList();
		system.RoleUri = dto.RoleUri;
		system.OrganizationId = dto.OrganizationId;
		system.UpdatedAt = DateTime.UtcNow;

		await _context.SaveChangesAsync();
		return system;
	}

	public async Task<AnalysisResultDto?> AnalyzeSystemAsync(int id) {
		var system = await _context.AiSystems.FindAsync(id);
		if (system == null)
			return null;

		var result = _reasoningEngine.Evaluate(system);

		var input = new InputSnapshotDto
		{
			DomainUri = system.DomainUri,
			DomainLabel = SafeLabel(system.DomainUri),
			DataTypeUris = system.DataTypeUris.ToList(),
			DataTypeLabels = system.DataTypeUris.Select(SafeLabel).ToList(),
			RoleUri = system.RoleUri,
			RoleLabel = SafeLabel(system.RoleUri)
		};

		var history = new AnalysisHistory
		{
			AiSystemId = system.Id,
			RiskCategory = result.RiskCategory,
			RiskCategoryLabel = result.RiskCategoryLabel,
			ResultJson = JsonSerializer.Serialize(result.Obligations),
			ExplanationJson = JsonSerializer.Serialize(result.Explanation),
			InputSnapshotJson = JsonSerializer.Serialize(input),
			AnalyzedAt = DateTime.UtcNow
		};

		_context.AnalysisHistories.Add(history);
		await _context.SaveChangesAsync();

		return ToDto(history, system.Name);
	}

	// Historia analiz systemu (najnowsze pierwsze)
	public async Task<List<AnalysisResultDto>?> GetAnalysesAsync(int systemId) {
		var system = await _context.AiSystems.AsNoTracking().FirstOrDefaultAsync(s => s.Id == systemId);
		if (system == null)
			return null;

		var rows = await _context.AnalysisHistories
			.AsNoTracking()
			.Where(a => a.AiSystemId == systemId)
			.OrderByDescending(a => a.AnalyzedAt)
			.ToListAsync();

		return rows.Select(r => ToDto(r, system.Name)).ToList();
	}

	public async Task<bool> DeleteSystemAsync(int id) {
		var system = await _context.AiSystems.FindAsync(id);
		if (system == null)
			return false;

		_context.AiSystems.Remove(system);
		await _context.SaveChangesAsync();
		return true;
	}

	// ---------------------------------------------------------------- pomocnicze

	// Wejście musi składać się z URI osobników istniejących w ontologii.
	private async Task ValidateAsync(CreateAiSystemDto dto) {
		if (!_ontologyService.IsKnownIndividual(dto.DomainUri, "Domain"))
			throw new ArgumentException($"Nieznany obszar zastosowania: {dto.DomainUri}");

		foreach (var dataUri in dto.DataTypeUris)
			if (!_ontologyService.IsKnownIndividual(dataUri, "DataCategory"))
				throw new ArgumentException($"Nieznany typ danych: {dataUri}");

		if (!_ontologyService.IsKnownIndividual(dto.RoleUri, "Role"))
			throw new ArgumentException($"Nieznana rola: {dto.RoleUri}");

		if (dto.OrganizationId.HasValue && !await _context.Organizations.AnyAsync(o => o.Id == dto.OrganizationId.Value))
			throw new ArgumentException($"Nie znaleziono organizacji o ID {dto.OrganizationId}.");
	}

	private string SafeLabel(string uri) {
		try {
			return string.IsNullOrWhiteSpace(uri) ? string.Empty : _ontologyService.GetLabel(uri);
		} catch (UriFormatException) {
			return uri;
		}
	}

	private static AnalysisResultDto ToDto(AnalysisHistory h, string systemName) => new()
	{
		AnalysisId = h.Id,
		AiSystemId = h.AiSystemId,
		AiSystemName = systemName,
		RiskCategory = h.RiskCategory,
		RiskCategoryLabel = h.RiskCategoryLabel,
		Obligations = Deserialize<List<ObligationDto>>(h.ResultJson) ?? new(),
		Explanation = Deserialize<List<ExplanationStepDto>>(h.ExplanationJson) ?? new(),
		Input = Deserialize<InputSnapshotDto>(h.InputSnapshotJson),
		AnalyzedAt = h.AnalyzedAt
	};

	// Stare wpisy historii (sprzed zmiany formatu) nie zepsują widoku.
	private static T? Deserialize<T>(string json) {
		if (string.IsNullOrWhiteSpace(json))
			return default;

		try {
			return JsonSerializer.Deserialize<T>(json);
		} catch (JsonException) {
			return default;
		}
	}
}
