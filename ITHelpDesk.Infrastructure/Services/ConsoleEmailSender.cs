using ITHelpDesk.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace ITHelpDesk.Infrastructure.Services;

public sealed class ConsoleEmailSender : IEmailSender
{
    private readonly ILogger<ConsoleEmailSender> log;

    public ConsoleEmailSender(ILogger<ConsoleEmailSender> logger)
    {
        log = logger;
    }

    public Task SendAsync(string toEmail, string subject, string body, CancellationToken cancellationToken = default)
    {
        // Development-only email sink: prints verification/reset instructions to console logs.
        log.LogInformation(
            "[DEV EMAIL] To: {Email} | Subject: {Subject} | Body: {Body}",
            toEmail,
            subject,
            body);

        return Task.CompletedTask;
    }
}
