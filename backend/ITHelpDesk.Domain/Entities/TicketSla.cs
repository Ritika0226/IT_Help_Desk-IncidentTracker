namespace ITHelpDesk.Domain.Entities;

public class TicketSla
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public int SlaPolicyId { get; set; }
    public SlaPolicy SlaPolicy { get; set; } = null!;
    public DateTime ResponseDeadlineUtc { get; set; }
    public DateTime ResolutionDeadlineUtc { get; set; }
    public DateTime? FirstResponseAtUtc { get; set; }
    public DateTime? PausedAtUtc { get; set; }
    public int TotalPausedMinutes { get; set; }
    public bool WarningSent { get; set; }
    public bool IsBreached { get; set; }
    public DateTime? BreachedAtUtc { get; set; }
}
