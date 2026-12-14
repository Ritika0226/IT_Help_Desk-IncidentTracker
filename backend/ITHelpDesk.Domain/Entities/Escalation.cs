namespace ITHelpDesk.Domain.Entities;

public class Escalation
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public int Level { get; set; }
    public string Reason { get; set; } = string.Empty;
    public string? EscalatedFromAgentId { get; set; }
    public ApplicationUser? EscalatedFromAgent { get; set; }
    public string? EscalatedToUserId { get; set; }
    public ApplicationUser? EscalatedToUser { get; set; }
    public DateTime EscalatedAtUtc { get; set; } = DateTime.UtcNow;
}
