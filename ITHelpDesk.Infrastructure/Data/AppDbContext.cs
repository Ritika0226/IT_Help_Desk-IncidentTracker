using ITHelpDesk.Domain.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Infrastructure.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<SubCategory> SubCategories => Set<SubCategory>();
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<TicketComment> TicketComments => Set<TicketComment>();
    public DbSet<TicketHistory> TicketHistories => Set<TicketHistory>();
    public DbSet<TicketAssignment> TicketAssignments => Set<TicketAssignment>();
    public DbSet<SlaPolicy> SlaPolicies => Set<SlaPolicy>();
    public DbSet<TicketSla> TicketSlas => Set<TicketSla>();
    public DbSet<Escalation> Escalations => Set<Escalation>();
    public DbSet<Notification> Notifications => Set<Notification>();
    public DbSet<Attachment> Attachments => Set<Attachment>();
    public DbSet<KnowledgeArticle> KnowledgeArticles => Set<KnowledgeArticle>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();
    public DbSet<AgentSkill> AgentSkills => Set<AgentSkill>();
    public DbSet<Holiday> Holidays => Set<Holiday>();
    public DbSet<TicketRating> TicketRatings => Set<TicketRating>();
    public DbSet<TicketSequence> TicketSequences => Set<TicketSequence>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        ConfigureOrganizationEntities(builder);
        ConfigureTicketEntities(builder);
        ConfigureSlaAndSupportEntities(builder);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        BumpTicketConcurrencyTokens();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        BumpTicketConcurrencyTokens();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void BumpTicketConcurrencyTokens()
    {
        foreach (var entry in ChangeTracker.Entries<Ticket>().Where(e => e.State == EntityState.Modified))
        {
            entry.Entity.RowVersion++;
        }
    }

    private static void ConfigureOrganizationEntities(ModelBuilder builder)
    {
        builder.Entity<ApplicationUser>(e =>
        {
            e.Property(u => u.FullName).HasMaxLength(150).IsRequired();
            e.Property(u => u.EmployeeId).HasMaxLength(50).IsRequired();
            e.HasOne(u => u.Department)
                .WithMany(d => d.Users)
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Department>(e =>
        {
            e.Property(d => d.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(d => d.Name).IsUnique();
        });

        builder.Entity<Category>(e =>
        {
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(c => c.Name).IsUnique();
        });

        builder.Entity<SubCategory>(e =>
        {
            e.Property(s => s.Name).HasMaxLength(100).IsRequired();
            e.HasIndex(s => new { s.CategoryId, s.Name }).IsUnique();
            e.HasOne(s => s.Category)
                .WithMany(c => c.SubCategories)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AgentSkill>(e =>
        {
            e.HasIndex(a => new { a.AgentId, a.CategoryId }).IsUnique();
            e.HasOne(a => a.Agent)
                .WithMany(u => u.AgentSkills)
                .HasForeignKey(a => a.AgentId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Category)
                .WithMany(c => c.AgentSkills)
                .HasForeignKey(a => a.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureTicketEntities(ModelBuilder builder)
    {
        builder.Entity<Ticket>(e =>
        {
            e.Property(t => t.TicketNumber).HasMaxLength(32).IsRequired();
            e.Property(t => t.Title).HasMaxLength(200).IsRequired();
            e.Property(t => t.RowVersion).IsConcurrencyToken();

            e.HasIndex(t => t.TicketNumber).IsUnique();
            e.HasIndex(t => new { t.Status, t.Priority });
            e.HasIndex(t => t.CreatedAtUtc);

            e.HasOne(t => t.Category)
                .WithMany(c => c.Tickets)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.SubCategory)
                .WithMany(s => s.Tickets)
                .HasForeignKey(t => t.SubCategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.Department)
                .WithMany(d => d.Tickets)
                .HasForeignKey(t => t.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.CreatedBy)
                .WithMany(u => u.CreatedTickets)
                .HasForeignKey(t => t.CreatedById)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.AssignedTo)
                .WithMany(u => u.AssignedTickets)
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(t => t.ParentTicket)
                .WithMany(p => p.ChildTickets)
                .HasForeignKey(t => t.ParentTicketId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketComment>(e =>
        {
            e.HasOne(c => c.Ticket)
                .WithMany(t => t.Comments)
                .HasForeignKey(c => c.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(c => c.Author)
                .WithMany()
                .HasForeignKey(c => c.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketHistory>(e =>
        {
            e.HasIndex(h => new { h.TicketId, h.TimestampUtc });
            e.HasOne(h => h.Ticket)
                .WithMany(t => t.Histories)
                .HasForeignKey(h => h.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(h => h.ChangedBy)
                .WithMany()
                .HasForeignKey(h => h.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketAssignment>(e =>
        {
            e.HasIndex(a => new { a.TicketId, a.IsCurrent });
            e.HasOne(a => a.Ticket)
                .WithMany(t => t.Assignments)
                .HasForeignKey(a => a.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Agent)
                .WithMany()
                .HasForeignKey(a => a.AgentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.AssignedBy)
                .WithMany()
                .HasForeignKey(a => a.AssignedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Attachment>(e =>
        {
            e.Property(a => a.OriginalFileName).HasMaxLength(255).IsRequired();
            e.Property(a => a.StoredFileName).HasMaxLength(255).IsRequired();
            e.Property(a => a.ContentType).HasMaxLength(150).IsRequired();
            e.HasOne(a => a.Ticket)
                .WithMany(t => t.Attachments)
                .HasForeignKey(a => a.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.UploadedBy)
                .WithMany()
                .HasForeignKey(a => a.UploadedById)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<TicketRating>(e =>
        {
            e.HasIndex(r => r.TicketId).IsUnique();
            e.HasOne(r => r.Ticket)
                .WithOne(t => t.Rating)
                .HasForeignKey<TicketRating>(r => r.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.RatedBy)
                .WithMany()
                .HasForeignKey(r => r.RatedById)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }

    private static void ConfigureSlaAndSupportEntities(ModelBuilder builder)
    {
        builder.Entity<SlaPolicy>(e =>
        {
            e.HasIndex(p => p.Priority).IsUnique();
        });

        builder.Entity<TicketSla>(e =>
        {
            e.HasIndex(s => s.TicketId).IsUnique();
            e.HasOne(s => s.Ticket)
                .WithOne(t => t.TicketSla)
                .HasForeignKey<TicketSla>(s => s.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(s => s.SlaPolicy)
                .WithMany(p => p.TicketSlas)
                .HasForeignKey(s => s.SlaPolicyId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Escalation>(e =>
        {
            e.HasOne(es => es.Ticket)
                .WithMany(t => t.Escalations)
                .HasForeignKey(es => es.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(es => es.EscalatedFromAgent)
                .WithMany()
                .HasForeignKey(es => es.EscalatedFromAgentId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(es => es.EscalatedToUser)
                .WithMany()
                .HasForeignKey(es => es.EscalatedToUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<Notification>(e =>
        {
            e.HasIndex(n => new { n.UserId, n.IsRead, n.CreatedAtUtc });
            e.HasOne(n => n.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(n => n.UserId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(n => n.Ticket)
                .WithMany()
                .HasForeignKey(n => n.TicketId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<KnowledgeArticle>(e =>
        {
            e.Property(k => k.Title).HasMaxLength(200).IsRequired();
            e.Property(k => k.Keywords).HasMaxLength(500);
            e.HasOne(k => k.Category)
                .WithMany()
                .HasForeignKey(k => k.CategoryId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(k => k.Author)
                .WithMany()
                .HasForeignKey(k => k.AuthorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<AuditLog>(e =>
        {
            e.Property(a => a.Action).HasMaxLength(100).IsRequired();
            e.Property(a => a.EntityType).HasMaxLength(100).IsRequired();
            e.Property(a => a.EntityId).HasMaxLength(100).IsRequired();
            e.HasIndex(a => new { a.EntityType, a.EntityId, a.TimestampUtc });
            e.HasIndex(a => a.TimestampUtc);
        });

        builder.Entity<Holiday>(e =>
        {
            e.Property(h => h.Name).HasMaxLength(150).IsRequired();
            e.Property(h => h.Date)
                .HasColumnType("date")
                .HasConversion(
                    date => date.ToDateTime(TimeOnly.MinValue),
                    value => DateOnly.FromDateTime(value));
            e.HasIndex(h => h.Date);
        });

        builder.Entity<TicketSequence>(e =>
        {
            e.HasKey(s => s.Year);
            e.Property(s => s.Year).ValueGeneratedNever();
        });
    }
}
