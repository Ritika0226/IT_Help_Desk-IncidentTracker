namespace ITHelpDesk.Domain.Entities;

public class TicketRating
{
    public int Id { get; set; }
    public int TicketId { get; set; }
    public Ticket Ticket { get; set; } = null!;
    public string RatedById { get; set; } = string.Empty;
    public ApplicationUser RatedBy { get; set; } = null!;
    public int Score { get; set; } // 1-5
    public string? Feedback { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
