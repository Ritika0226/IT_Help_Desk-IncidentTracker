using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Domain.Entities;

public class SlaPolicy
{
    public int Id { get; set; }
    public TicketPriority Priority { get; set; }
    public int ResponseTimeMinutes { get; set; }
    public int ResolutionTimeMinutes { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<TicketSla> TicketSlas { get; set; } = new List<TicketSla>();
}
