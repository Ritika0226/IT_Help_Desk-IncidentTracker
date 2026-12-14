using ITHelpDesk.Application.DTOs.Common;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class LookupService : ILookupService
{
    private readonly AppDbContext db;

    public LookupService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<IReadOnlyList<DepartmentDto>> GetDepartmentsAsync(bool activeOnly = true, CancellationToken ct = default)
    {
        var query = db.Departments.AsNoTracking();
        if (activeOnly) query = query.Where(d => d.IsActive);

        return await query
            .OrderBy(d => d.Name)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.Description, d.IsActive))
            .ToListAsync(ct);
    }

    public async Task<DepartmentDto> SaveDepartmentAsync(int? id, SaveDepartmentRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var duplicate = await db.Departments.AnyAsync(d => d.Name == name && (!id.HasValue || d.Id != id.Value), ct);
        if (duplicate) throw new ConflictException($"Department '{name}' already exists.");

        Department entity;
        if (id.HasValue)
        {
            entity = await db.Departments.FirstOrDefaultAsync(d => d.Id == id.Value, ct)
                ?? throw new NotFoundException("Department not found.");
            entity.Name = name;
            entity.Description = request.Description?.Trim();
            entity.IsActive = request.IsActive;
        }
        else
        {
            entity = new Department { Name = name, Description = request.Description?.Trim(), IsActive = request.IsActive };
            db.Departments.Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return new DepartmentDto(entity.Id, entity.Name, entity.Description, entity.IsActive);
    }

    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(bool activeOnly = true, CancellationToken ct = default)
    {
        var query = db.Categories
            .AsNoTracking()
            .Include(c => c.SubCategories)
            .AsQueryable();

        if (activeOnly) query = query.Where(c => c.IsActive);

        var categories = await query.OrderBy(c => c.Name).ToListAsync(ct);
        return categories.Select(c => new CategoryDto(
            c.Id,
            c.Name,
            c.Description,
            c.IsActive,
            c.SubCategories
                .Where(s => !activeOnly || s.IsActive)
                .OrderBy(s => s.Name)
                .Select(s => new SubCategoryDto(s.Id, s.Name, s.Description, s.CategoryId, s.IsActive))
                .ToList())).ToList();
    }

    public async Task<CategoryDto> SaveCategoryAsync(int? id, SaveCategoryRequest request, CancellationToken ct = default)
    {
        var name = request.Name.Trim();
        var duplicate = await db.Categories.AnyAsync(c => c.Name == name && (!id.HasValue || c.Id != id.Value), ct);
        if (duplicate) throw new ConflictException($"Category '{name}' already exists.");

        Category entity;
        if (id.HasValue)
        {
            entity = await db.Categories.Include(c => c.SubCategories).FirstOrDefaultAsync(c => c.Id == id.Value, ct)
                ?? throw new NotFoundException("Category not found.");
            entity.Name = name;
            entity.Description = request.Description?.Trim();
            entity.IsActive = request.IsActive;
        }
        else
        {
            entity = new Category { Name = name, Description = request.Description?.Trim(), IsActive = request.IsActive };
            db.Categories.Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return new CategoryDto(
            entity.Id,
            entity.Name,
            entity.Description,
            entity.IsActive,
            entity.SubCategories.Select(s => new SubCategoryDto(s.Id, s.Name, s.Description, s.CategoryId, s.IsActive)).ToList());
    }

    public async Task<SubCategoryDto> SaveSubCategoryAsync(int? id, SaveSubCategoryRequest request, CancellationToken ct = default)
    {
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
        {
            throw new BadRequestException("Parent category does not exist.");
        }

        var name = request.Name.Trim();
        var duplicate = await db.SubCategories.AnyAsync(
            s => s.CategoryId == request.CategoryId && s.Name == name && (!id.HasValue || s.Id != id.Value),
            ct);
        if (duplicate) throw new ConflictException($"SubCategory '{name}' already exists in this category.");

        SubCategory entity;
        if (id.HasValue)
        {
            entity = await db.SubCategories.FirstOrDefaultAsync(s => s.Id == id.Value, ct)
                ?? throw new NotFoundException("SubCategory not found.");
            entity.CategoryId = request.CategoryId;
            entity.Name = name;
            entity.Description = request.Description?.Trim();
            entity.IsActive = request.IsActive;
        }
        else
        {
            entity = new SubCategory
            {
                CategoryId = request.CategoryId,
                Name = name,
                Description = request.Description?.Trim(),
                IsActive = request.IsActive
            };
            db.SubCategories.Add(entity);
        }

        await db.SaveChangesAsync(ct);
        return new SubCategoryDto(entity.Id, entity.Name, entity.Description, entity.CategoryId, entity.IsActive);
    }

    public async Task<IReadOnlyList<SlaPolicyDto>> GetSlaPoliciesAsync(CancellationToken ct = default)
    {
        return await db.SlaPolicies
            .AsNoTracking()
            .OrderByDescending(p => p.Priority)
            .Select(p => new SlaPolicyDto(p.Id, p.Priority, p.ResponseTimeMinutes, p.ResolutionTimeMinutes, p.IsActive))
            .ToListAsync(ct);
    }

    public async Task<SlaPolicyDto> UpdateSlaPolicyAsync(int id, UpdateSlaPolicyRequest request, CancellationToken ct = default)
    {
        var policy = await db.SlaPolicies.FirstOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new NotFoundException("SLA policy not found.");

        policy.ResponseTimeMinutes = request.ResponseTimeMinutes;
        policy.ResolutionTimeMinutes = request.ResolutionTimeMinutes;
        policy.IsActive = request.IsActive;

        await db.SaveChangesAsync(ct);
        return new SlaPolicyDto(policy.Id, policy.Priority, policy.ResponseTimeMinutes, policy.ResolutionTimeMinutes, policy.IsActive);
    }

    public async Task<IReadOnlyList<HolidayDto>> GetHolidaysAsync(CancellationToken ct = default)
    {
        return await db.Holidays
            .AsNoTracking()
            .OrderBy(h => h.Date)
            .Select(h => new HolidayDto(h.Id, h.Name, h.Date, h.IsRecurring))
            .ToListAsync(ct);
    }

    public async Task<HolidayDto> CreateHolidayAsync(CreateHolidayRequest request, CancellationToken ct = default)
    {
        var holiday = new Holiday
        {
            Name = request.Name.Trim(),
            Date = request.Date,
            IsRecurring = request.IsRecurring,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.Holidays.Add(holiday);
        await db.SaveChangesAsync(ct);
        return new HolidayDto(holiday.Id, holiday.Name, holiday.Date, holiday.IsRecurring);
    }

    public async Task DeleteHolidayAsync(int id, CancellationToken ct = default)
    {
        var holiday = await db.Holidays.FirstOrDefaultAsync(h => h.Id == id, ct)
            ?? throw new NotFoundException("Holiday not found.");

        db.Holidays.Remove(holiday);
        await db.SaveChangesAsync(ct);
    }
}

public sealed class AuditLogService : IAuditLogService
{
    private readonly AppDbContext db;

    public AuditLogService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(AuditLogFilterQuery query, CancellationToken ct = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);

        var logs = db.AuditLogs.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.EntityType))
            logs = logs.Where(l => l.EntityType == query.EntityType.Trim());

        if (!string.IsNullOrWhiteSpace(query.EntityId))
            logs = logs.Where(l => l.EntityId == query.EntityId.Trim());

        if (!string.IsNullOrWhiteSpace(query.UserId))
            logs = logs.Where(l => l.UserId == query.UserId.Trim());

        if (!string.IsNullOrWhiteSpace(query.Action))
            logs = logs.Where(l => l.Action == query.Action.Trim());

        if (query.FromUtc.HasValue)
            logs = logs.Where(l => l.TimestampUtc >= query.FromUtc.Value);

        if (query.ToUtc.HasValue)
            logs = logs.Where(l => l.TimestampUtc <= query.ToUtc.Value);

        var total = await logs.CountAsync(ct);
        var items = await logs
            .OrderByDescending(l => l.TimestampUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(l => new AuditLogDto(
                l.Id,
                l.UserId,
                l.Action,
                l.EntityType,
                l.EntityId,
                l.OldValue,
                l.NewValue,
                l.TimestampUtc,
                l.IpAddress))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(items, total, page, pageSize);
    }
}
