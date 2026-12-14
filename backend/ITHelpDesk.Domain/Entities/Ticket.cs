using ITHelpDesk.Domain.Enums;

namespace ITHelpDesk.Domain.Entities;

public class Ticket
{
    public int Id { get; set; }
    public string TicketNumber { get; set; } = string.Empty; // e.g., INC-2026-0001
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public TicketPriority Priority { get; set; }
    public TicketStatus Status { get; set; } = TicketStatus.Open;

    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int? SubCategoryId { get; set; }
    public SubCategory? SubCategory { get; set; }

    public int? DepartmentId { get; set; }
    public Department? Department { get; set; }

    public string CreatedById { get; set; } = string.Empty;
    public ApplicationUser CreatedBy { get; set; } = null!;

    public string? AssignedToId { get; set; }
    public ApplicationUser? AssignedTo { get; set; }

    public int? ParentTicketId { get; set; }
    public Ticket? ParentTicket { get; set; }
    public ICollection<Ticket> ChildTickets { get; set; } = new List<Ticket>();

    public int EscalationLevel { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public DateTime? ClosedAtUtc { get; set; }

    public int RowVersion { get; set; } = 1;

    public ICollection<TicketComment> Comments { get; set; } = new List<TicketComment>();
    public ICollection<TicketHistory> Histories { get; set; } = new List<TicketHistory>();
    public ICollection<TicketAssignment> Assignments { get; set; } = new List<TicketAssignment>();
    public TicketSla? TicketSla { get; set; }
    public ICollection<Escalation> Escalations { get; set; } = new List<Escalation>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public TicketRating? Rating { get; set; }
}
