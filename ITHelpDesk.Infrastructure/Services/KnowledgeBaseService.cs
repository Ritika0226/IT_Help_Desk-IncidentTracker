using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class KnowledgeBaseService : IKnowledgeBaseService
{
    private readonly AppDbContext db;

    public KnowledgeBaseService(AppDbContext db)
    {
        this.db = db;
    }

    public async Task<IReadOnlyList<KnowledgeArticleDto>> SearchAsync(
        string? search,
        int? categoryId,
        bool publishedOnly = true,
        CancellationToken ct = default)
    {
        var query = db.KnowledgeArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .AsQueryable();

        if (publishedOnly)
        {
            query = query.Where(a => a.IsPublished);
        }

        if (categoryId.HasValue)
        {
            query = query.Where(a => a.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.Keywords.ToLower().Contains(term) ||
                a.Content.ToLower().Contains(term));
        }

        return await query
            .OrderByDescending(a => a.HelpfulCount)
            .ThenByDescending(a => a.CreatedAtUtc)
            .Select(a => MapDto(a))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<KnowledgeArticleDto>> SuggestForTextAsync(string text, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return [];
        }

        var tokens = text.Split([' ', ',', '.', ';', ':', '!', '?', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
            .Select(t => t.Trim().ToLowerInvariant())
            .Where(t => t.Length >= 3)
            .Distinct()
            .ToList();

        if (tokens.Count == 0)
        {
            return [];
        }

        var articles = await db.KnowledgeArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .Where(a => a.IsPublished)
            .ToListAsync(ct);

        return articles
            .Select(a =>
            {
                var haystack = $"{a.Title} {a.Keywords} {a.Content}".ToLowerInvariant();
                var score = tokens.Count(tok => haystack.Contains(tok));
                return new { Article = a, Score = score };
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Article.HelpfulCount)
            .Take(3)
            .Select(x => MapDto(x.Article))
            .ToList();
    }

    public async Task<KnowledgeArticleDto> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var article = await db.KnowledgeArticles
            .AsNoTracking()
            .Include(a => a.Category)
            .Include(a => a.Author)
            .FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Knowledge article not found.");

        return MapDto(article);
    }

    public async Task<KnowledgeArticleDto> CreateAsync(string authorId, SaveKnowledgeArticleRequest request, CancellationToken ct = default)
    {
        if (request.CategoryId.HasValue && !await db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
        {
            throw new BadRequestException("Selected category does not exist.");
        }

        var article = new KnowledgeArticle
        {
            Title = request.Title.Trim(),
            Content = request.Content.Trim(),
            Keywords = request.Keywords.Trim(),
            CategoryId = request.CategoryId,
            AuthorId = authorId,
            IsPublished = request.IsPublished,
            CreatedAtUtc = DateTime.UtcNow
        };

        db.KnowledgeArticles.Add(article);
        await db.SaveChangesAsync(ct);

        return await GetByIdAsync(article.Id, ct);
    }

    public async Task<KnowledgeArticleDto> UpdateAsync(int id, SaveKnowledgeArticleRequest request, CancellationToken ct = default)
    {
        var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Knowledge article not found.");

        if (request.CategoryId.HasValue && !await db.Categories.AnyAsync(c => c.Id == request.CategoryId.Value, ct))
        {
            throw new BadRequestException("Selected category does not exist.");
        }

        article.Title = request.Title.Trim();
        article.Content = request.Content.Trim();
        article.Keywords = request.Keywords.Trim();
        article.CategoryId = request.CategoryId;
        article.IsPublished = request.IsPublished;
        article.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(article.Id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Knowledge article not found.");

        db.KnowledgeArticles.Remove(article);
        await db.SaveChangesAsync(ct);
    }

    public async Task<KnowledgeArticleDto> SubmitFeedbackAsync(int id, bool isHelpful, CancellationToken ct = default)
    {
        var article = await db.KnowledgeArticles.FirstOrDefaultAsync(a => a.Id == id, ct)
            ?? throw new NotFoundException("Knowledge article not found.");

        if (isHelpful)
        {
            article.HelpfulCount++;
        }
        else
        {
            article.NotHelpfulCount++;
        }

        await db.SaveChangesAsync(ct);
        return await GetByIdAsync(article.Id, ct);
    }

    private static KnowledgeArticleDto MapDto(KnowledgeArticle a) => new(
        a.Id,
        a.Title,
        a.Content,
        a.Keywords,
        a.CategoryId,
        a.Category?.Name,
        a.Author.FullName,
        a.IsPublished,
        a.HelpfulCount,
        a.NotHelpfulCount,
        a.CreatedAtUtc,
        a.UpdatedAtUtc);
}
