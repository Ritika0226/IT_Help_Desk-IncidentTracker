namespace ITHelpDesk.Domain.Entities;

public class Holiday
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public DateOnly Date { get; set; }
    public bool IsRecurring { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
