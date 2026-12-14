using ITHelpDesk.Application.DTOs.Tickets;
using ITHelpDesk.Application.Exceptions;
using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Domain.Entities;
using ITHelpDesk.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ITHelpDesk.Infrastructure.Services;

public static class FileValidationHelper
{
    public const long MaxFileSizeBytes = 5 * 1024 * 1024; // 5 MB

    private static readonly HashSet<string> DangerousExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".exe", ".js", ".bat", ".ps1", ".cmd", ".sh", ".dll", ".msi", ".vbs", ".php", ".scr", ".com"
    };

    private static readonly Dictionary<string, string[]> AllowedExtensionsAndMimes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".png"] = ["image/png"],
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".pdf"] = ["application/pdf"],
        [".txt"] = ["text/plain"],
        [".log"] = ["text/plain", "application/octet-stream"],
        [".docx"] = ["application/vnd.openxmlformats-officedocument.wordprocessingml.document"]
    };

    public static void Validate(string originalFileName, string contentType, long sizeBytes, ReadOnlySpan<byte> headerBytes)
    {
        if (sizeBytes <= 0 || sizeBytes > MaxFileSizeBytes)
        {
            throw new BadRequestException("File size must be between 1 byte and 5 MB.");
        }

        var ext = Path.GetExtension(originalFileName)?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(ext) || DangerousExtensions.Contains(ext))
        {
            throw new BadRequestException($"File extension '{ext}' is rejected for security reasons.");
        }

        if (!AllowedExtensionsAndMimes.TryGetValue(ext, out var allowedMimes))
        {
            throw new BadRequestException("Only png, jpg, jpeg, pdf, txt, log, and docx files are allowed.");
        }

        var normalizedMime = contentType.Split(';')[0].Trim();
        if (!allowedMimes.Contains(normalizedMime, StringComparer.OrdinalIgnoreCase))
        {
            throw new BadRequestException($"MIME type '{normalizedMime}' does not match extension '{ext}'.");
        }

        if (!HasValidMagicBytes(ext, headerBytes))
        {
            throw new BadRequestException("File content signature does not match the declared file type.");
        }
    }

    private static bool HasValidMagicBytes(string ext, ReadOnlySpan<byte> header)
    {
        return ext.ToLowerInvariant() switch
        {
            ".png" => header.Length >= 4 && header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47,
            ".jpg" or ".jpeg" => header.Length >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".pdf" => header.Length >= 4 && header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46,
            ".docx" => header.Length >= 4 && header[0] == 0x50 && header[1] == 0x4B && header[2] == 0x03 && header[3] == 0x04,
            ".txt" or ".log" => !ContainsNullBytes(header),
            _ => false
        };
    }

    private static bool ContainsNullBytes(ReadOnlySpan<byte> bytes)
    {
        foreach (var b in bytes)
        {
            if (b == 0x00)
            {
                return true;
            }
        }
        return false;
    }
}

public sealed class LocalFileStorageService : IFileStorageService
{
    private readonly AppDbContext db;
    private readonly string root;

    public LocalFileStorageService(AppDbContext db, IConfiguration configuration)
    {
        this.db = db;
        var configuredPath = configuration["Storage:RootPath"];
        root = string.IsNullOrWhiteSpace(configuredPath)
            ? Path.Combine(AppContext.BaseDirectory, "storage")
            : Path.GetFullPath(configuredPath);
    }

    public async Task<AttachmentDto> SaveAttachmentAsync(
        int ticketId,
        string uploadedById,
        string originalFileName,
        string contentType,
        Stream content,
        long sizeBytes,
        CancellationToken ct = default)
    {
        var safeOriginalName = Path.GetFileName(originalFileName);
        var ext = Path.GetExtension(safeOriginalName).ToLowerInvariant();

        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, ct);
        var bytes = buffer.ToArray();

        var headerLength = Math.Min(bytes.Length, 16);
        FileValidationHelper.Validate(safeOriginalName, contentType, bytes.LongLength, bytes.AsSpan(0, headerLength));

        Directory.CreateDirectory(root);
        var storedFileName = $"{Guid.NewGuid():N}{ext}";
        var fullPath = Path.Combine(root, storedFileName);

        await File.WriteAllBytesAsync(fullPath, bytes, ct);

        var entity = new Attachment
        {
            TicketId = ticketId,
            UploadedById = uploadedById,
            OriginalFileName = safeOriginalName,
            StoredFileName = storedFileName,
            ContentType = contentType.Split(';')[0].Trim(),
            SizeBytes = bytes.LongLength,
            StoragePath = fullPath,
            UploadedAtUtc = DateTime.UtcNow
        };

        db.Attachments.Add(entity);
        await db.SaveChangesAsync(ct);

        var uploaderName = await db.Users
            .Where(u => u.Id == uploadedById)
            .Select(u => u.FullName)
            .FirstOrDefaultAsync(ct) ?? string.Empty;

        return new AttachmentDto(
            entity.Id,
            entity.OriginalFileName,
            entity.ContentType,
            entity.SizeBytes,
            uploaderName,
            entity.UploadedAtUtc);
    }

    public async Task<IReadOnlyList<AttachmentDto>> GetAttachmentsForTicketAsync(int ticketId, CancellationToken ct = default)
    {
        return await db.Attachments
            .AsNoTracking()
            .Where(a => a.TicketId == ticketId)
            .OrderByDescending(a => a.UploadedAtUtc)
            .Select(a => new AttachmentDto(
                a.Id,
                a.OriginalFileName,
                a.ContentType,
                a.SizeBytes,
                a.UploadedBy.FullName,
                a.UploadedAtUtc))
            .ToListAsync(ct);
    }

    public async Task<(Stream Content, string ContentType, string FileName)> OpenAttachmentDownloadAsync(
        int ticketId,
        int attachmentId,
        CancellationToken ct = default)
    {
        var attachment = await db.Attachments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == attachmentId && a.TicketId == ticketId, ct)
            ?? throw new NotFoundException("Attachment not found.");

        var resolvedPath = Path.GetFullPath(attachment.StoragePath);
        if (!resolvedPath.StartsWith(root, StringComparison.OrdinalIgnoreCase) || !File.Exists(resolvedPath))
        {
            throw new NotFoundException("Attachment file is missing from storage.");
        }

        Stream stream = new FileStream(resolvedPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        return (stream, attachment.ContentType, attachment.OriginalFileName);
    }
}
