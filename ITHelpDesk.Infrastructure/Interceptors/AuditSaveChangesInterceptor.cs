using System.Security.Claims;
using System.Text.Json;
using ITHelpDesk.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace ITHelpDesk.Infrastructure.Interceptors;

public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private static readonly HashSet<string> SensitiveProperties = new(StringComparer.OrdinalIgnoreCase)
    {
        nameof(ApplicationUser.PasswordHash),
        nameof(ApplicationUser.SecurityStamp),
        nameof(ApplicationUser.ConcurrencyStamp),
        nameof(ApplicationUser.NormalizedEmail),
        nameof(ApplicationUser.NormalizedUserName),
        nameof(ApplicationUser.PhoneNumber),
        nameof(ApplicationUser.TwoFactorEnabled),
        nameof(ApplicationUser.LockoutEnd),
        nameof(ApplicationUser.AccessFailedCount),
        nameof(Ticket.RowVersion)
    };

    private static readonly HashSet<Type> AuditedTypes =
    [
        typeof(Ticket),
        typeof(ApplicationUser),
        typeof(SlaPolicy)
    ];

    private readonly IHttpContextAccessor http;
    private readonly List<(EntityEntry Entry, AuditLog Log)> pending = [];
    private bool _isSavingAudits;

    public AuditSaveChangesInterceptor(IHttpContextAccessor httpContextAccessor)
    {
        http = httpContextAccessor;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        CaptureAuditEntries(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        PersistPendingAudits(eventData.Context);
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await PersistPendingAuditsAsync(eventData.Context, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private void CaptureAuditEntries(DbContext? context)
    {
        if (context is null || _isSavingAudits)
        {
            return;
        }

        pending.Clear();

        var httpContext = http.HttpContext;
        var userId = httpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var ipAddress = httpContext?.Connection.RemoteIpAddress?.ToString();
        var now = DateTime.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted))
            {
                continue;
            }

            if (!AuditedTypes.Contains(entry.Entity.GetType()))
            {
                continue;
            }

            var oldValues = new Dictionary<string, object?>();
            var newValues = new Dictionary<string, object?>();

            foreach (var prop in entry.Properties)
            {
                var propName = prop.Metadata.Name;
                if (SensitiveProperties.Contains(propName))
                {
                    continue;
                }

                switch (entry.State)
                {
                    case EntityState.Added:
                        newValues[propName] = prop.CurrentValue;
                        break;
                    case EntityState.Deleted:
                        oldValues[propName] = prop.OriginalValue;
                        break;
                    case EntityState.Modified when prop.IsModified && !Equals(prop.OriginalValue, prop.CurrentValue):
                        oldValues[propName] = prop.OriginalValue;
                        newValues[propName] = prop.CurrentValue;
                        break;
                }
            }

            if (entry.State == EntityState.Modified && newValues.Count == 0)
            {
                continue;
            }

            var log = new AuditLog
            {
                UserId = userId,
                Action = entry.State.ToString(),
                EntityType = entry.Entity.GetType().Name,
                EntityId = ResolvePrimaryKey(entry),
                OldValue = oldValues.Count > 0 ? JsonSerializer.Serialize(oldValues) : null,
                NewValue = newValues.Count > 0 ? JsonSerializer.Serialize(newValues) : null,
                TimestampUtc = now,
                IpAddress = ipAddress
            };

            pending.Add((entry, log));
        }
    }

    private void PersistPendingAudits(DbContext? context)
    {
        if (context is null || _isSavingAudits || pending.Count == 0)
        {
            return;
        }

        try
        {
            _isSavingAudits = true;
            foreach (var (entry, log) in pending)
            {
                log.EntityId = ResolvePrimaryKey(entry);
                context.Set<AuditLog>().Add(log);
            }
            pending.Clear();
            context.SaveChanges();
        }
        finally
        {
            _isSavingAudits = false;
        }
    }

    private async Task PersistPendingAuditsAsync(DbContext? context, CancellationToken ct)
    {
        if (context is null || _isSavingAudits || pending.Count == 0)
        {
            return;
        }

        try
        {
            _isSavingAudits = true;
            foreach (var (entry, log) in pending)
            {
                log.EntityId = ResolvePrimaryKey(entry);
                context.Set<AuditLog>().Add(log);
            }
            pending.Clear();
            await context.SaveChangesAsync(ct);
        }
        finally
        {
            _isSavingAudits = false;
        }
    }

    private static string ResolvePrimaryKey(EntityEntry entry)
    {
        var key = entry.Metadata.FindPrimaryKey();
        if (key is null)
        {
            return string.Empty;
        }

        return string.Join(",", key.Properties.Select(p => entry.Property(p.Name).CurrentValue?.ToString() ?? ""));
    }
}
