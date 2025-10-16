namespace TodoApi.Models;

public enum TodoStatus { Pendente = 0, EmProgresso = 1, Concluida = 2 }

public class TodoItem
{
    public int Id { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string? Descricao { get; set; }
    public TodoStatus Status { get; set; } = TodoStatus.Pendente;
    public DateTime? DataLimite { get; set; }
    public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
}
