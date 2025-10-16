using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using TodoApi.Data;
using TodoApi.DTOs;
using TodoApi.Models;

var builder = WebApplication.CreateBuilder(args);

// ====== SERVICES ======
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "Todo API", Version = "v1" });
});

// ====== BUILD ======
var app = builder.Build();

// ====== MIDDLEWARE ======
app.UseSwagger();
app.UseSwaggerUI(c =>
{
    c.SwaggerEndpoint("/swagger/v1/swagger.json", "Todo API v1");
});

app.MapGet("/", () => Results.Redirect("/swagger"));

// ====== ENDPOINTS ======
app.MapGet("/api/tarefas", async (AppDbContext db, int? pagina, int? tamanho, TodoStatus? status, string? busca) =>
{
    var query = db.Tarefas.AsQueryable();

    if (status is not null) query = query.Where(t => t.Status == status);
    if (!string.IsNullOrWhiteSpace(busca))
        query = query.Where(t => t.Titulo.Contains(busca) || (t.Descricao != null && t.Descricao.Contains(busca)));

    query = query.OrderBy(t => t.Status).ThenBy(t => t.DataLimite).ThenByDescending(t => t.CriadoEm);

    int page = Math.Max(pagina ?? 1, 1);
    int size = Math.Clamp(tamanho ?? 10, 1, 100);

    var items = await query.Skip((page - 1) * size).Take(size)
        .Select(t => new TodoResponseDto(t.Id, t.Titulo, t.Descricao, t.Status, t.DataLimite, t.CriadoEm))
        .ToListAsync();

    return Results.Ok(items);
});

app.MapGet("/api/tarefas/{id:int}", async (int id, AppDbContext db) =>
{
    var t = await db.Tarefas.FindAsync(id);
    return t is null
        ? Results.NotFound()
        : Results.Ok(new TodoResponseDto(t.Id, t.Titulo, t.Descricao, t.Status, t.DataLimite, t.CriadoEm));
});

app.MapPost("/api/tarefas", async (TodoCreateDto dto, AppDbContext db) =>
{
    if (string.IsNullOrWhiteSpace(dto.Titulo)) return Results.BadRequest("Título é obrigatório.");

    var t = new TodoItem
    {
        Titulo = dto.Titulo.Trim(),
        Descricao = dto.Descricao,
        DataLimite = dto.DataLimite,
        Status = TodoStatus.Pendente
    };
    db.Tarefas.Add(t);
    await db.SaveChangesAsync();

    var resp = new TodoResponseDto(t.Id, t.Titulo, t.Descricao, t.Status, t.DataLimite, t.CriadoEm);
    return Results.Created($"/api/tarefas/{t.Id}", resp);
});

app.MapPut("/api/tarefas/{id:int}", async (int id, TodoCreateDto dto, AppDbContext db) =>
{
    var t = await db.Tarefas.FindAsync(id);
    if (t is null) return Results.NotFound();

    if (string.IsNullOrWhiteSpace(dto.Titulo)) return Results.BadRequest("Título é obrigatório.");

    t.Titulo = dto.Titulo.Trim();
    t.Descricao = dto.Descricao;
    t.DataLimite = dto.DataLimite;

    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapPatch("/api/tarefas/{id:int}", async (int id, TodoUpdateDto dto, AppDbContext db) =>
{
    var t = await db.Tarefas.FindAsync(id);
    if (t is null) return Results.NotFound();

    if (dto.Titulo is { } titulo) t.Titulo = titulo.Trim();
    if (dto.Descricao is { } desc) t.Descricao = desc;
    if (dto.Status is { } st) t.Status = st;
    if (dto.DataLimite is { } dl) t.DataLimite = dl;

    await db.SaveChangesAsync();
    return Results.NoContent();
});

app.MapDelete("/api/tarefas/{id:int}", async (int id, AppDbContext db) =>
{
    var t = await db.Tarefas.FindAsync(id);
    if (t is null) return Results.NotFound();
    db.Tarefas.Remove(t);
    await db.SaveChangesAsync();
    return Results.NoContent();
});

// ====== APLICAR MIGRAÇÕES NA SUBIDA ======
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

app.Run();
