using TodoApi.Models;

namespace TodoApi.DTOs;

public record TodoCreateDto(string Titulo, string? Descricao, DateTime? DataLimite);
public record TodoUpdateDto(string? Titulo, string? Descricao, TodoStatus? Status, DateTime? DataLimite);
public record TodoResponseDto(int Id, string Titulo, string? Descricao, TodoStatus Status, DateTime? DataLimite, DateTime CriadoEm);
