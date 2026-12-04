using Microsoft.EntityFrameworkCore;
using ontology_backend.Data;
using ontology_backend.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// 1. Kontrolery
builder.Services.AddControllers()
	.AddJsonOptions(x => x.JsonSerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles);
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
//builder.Services.AddOpenApi();

// 2 PostgreSQL
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<AppDbContext>(options =>
	options.UseNpgsql(connectionString));

// 3. CORS
builder.Services.AddCors(options => {
	options.AddPolicy("AllowFrontend", policy => {
		policy.WithOrigins("http://localhost:5173", "http://localhost:3000")
			  .AllowAnyHeader()
			  .AllowAnyMethod();
	});
});

// 4. Serwisy
// OntologyService jest singletonem: po wczytaniu ontologii graf bazowy jest tylko czytany,
// a klasyfikacja działa na kopii grafu tworzonej dla każdego żądania.
builder.Services.AddSingleton<OntologyService>();
builder.Services.AddScoped<ReasoningEngine>();
builder.Services.AddScoped<ComplianceService>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment()) {
	//app.MapOpenApi();
	app.UseSwagger();
	app.UseSwaggerUI();

	// Przy pierwszym uruchomieniu (np. po docker compose up) automatycznie tworzy/aktualizuje schemat bazy.
	using var scope = app.Services.CreateScope();
	scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}

app.UseHttpsRedirection();

app.UseCors("AllowFrontend");

app.UseAuthorization();

app.MapControllers();

app.Run();
