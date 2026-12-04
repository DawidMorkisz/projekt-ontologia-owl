using Microsoft.EntityFrameworkCore;
using ontology_backend.Models;

namespace ontology_backend.Data;

public class AppDbContext : DbContext {
	public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) {
	}

	public DbSet<Organization> Organizations => Set<Organization>();
	public DbSet<AiSystem> AiSystems => Set<AiSystem>();
	public DbSet<AnalysisHistory> AnalysisHistories => Set<AnalysisHistory>();

	protected override void OnModelCreating(ModelBuilder modelBuilder) {
		base.OnModelCreating(modelBuilder);

		modelBuilder.Entity<Organization>()
			.Property(o => o.Name)
			.HasMaxLength(200);

		// Usunięcie organizacji nie kasuje jej systemów, tylko odpina je od organizacji
		modelBuilder.Entity<Organization>()
			.HasMany(o => o.Systems)
			.WithOne(s => s.Organization)
			.HasForeignKey(s => s.OrganizationId)
			.OnDelete(DeleteBehavior.SetNull);

		modelBuilder.Entity<AiSystem>()
			.HasMany(s => s.Analyses)
			.WithOne(a => a.AiSystem)
			.HasForeignKey(a => a.AiSystemId)
			.OnDelete(DeleteBehavior.Cascade);

		// DataTypeUris (List<string>) Npgsql mapuje domyślnie na kolumnę text[]
	}
}
