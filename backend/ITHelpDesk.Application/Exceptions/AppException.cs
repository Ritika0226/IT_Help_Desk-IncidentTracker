namespace ITHelpDesk.Application.Exceptions;

public abstract class AppException : Exception
{
    public int StatusCode { get; }
    public string Title { get; }

    protected AppException(string message, int statusCode, string title) : base(message)
    {
        StatusCode = statusCode;
        Title = title;
    }
}

public sealed class BadRequestException : AppException
{
    public BadRequestException(string message) : base(message, 400, "Bad Request") { }
}

public sealed class UnauthorizedException : AppException
{
    public UnauthorizedException(string message) : base(message, 401, "Unauthorized") { }
}

public sealed class ForbiddenException : AppException
{
    public ForbiddenException(string message) : base(message, 403, "Forbidden") { }
}

public sealed class NotFoundException : AppException
{
    public NotFoundException(string message) : base(message, 404, "Not Found") { }
}

public sealed class ConflictException : AppException
{
    public ConflictException(string message) : base(message, 409, "Conflict") { }
}

public sealed class AccountLockedException : AppException
{
    public AccountLockedException(string message) : base(message, 423, "Account Locked") { }
}
