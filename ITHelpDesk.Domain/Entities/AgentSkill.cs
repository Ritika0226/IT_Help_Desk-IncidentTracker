namespace ITHelpDesk.Domain.Entities;

public class AgentSkill
{
    public int Id { get; set; }
    public string AgentId { get; set; } = string.Empty;
    public ApplicationUser Agent { get; set; } = null!;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int ProficiencyLevel { get; set; } = 1;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
