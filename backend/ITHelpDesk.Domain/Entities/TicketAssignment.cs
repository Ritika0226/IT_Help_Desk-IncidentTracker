namespace ITHelpDesk.Domain.Entities;

public class TicketAssignment
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public string AgentId { get; set; } = string.Empty;
    public ApplicationUser Agent { get; set; } = null!;
    public string? AssignedById { get; set; }
    public ApplicationUser? AssignedBy { get; set; }
    public bool IsCurrent { get; set; } = true;
    public DateTime AssignedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UnassignedAtUtc { get; set; }
    public string? Notes { get; set; }
}
