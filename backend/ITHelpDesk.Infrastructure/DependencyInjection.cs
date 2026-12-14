using ITHelpDesk.Application.Interfaces;
using ITHelpDesk.Infrastructure.Data;
using ITHelpDesk.Infrastructure.Interceptors;
using ITHelpDesk.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MySql.EntityFrameworkCore.Extensions;

namespace ITHelpDesk.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:Default is empty. Configure it with .NET user-secrets or the ConnectionStrings__Default environment variable.");
        }

        services.AddScoped<AuditSaveChangesInterceptor>();

        services.AddDbContext<AppDbContext>((serviceProvider, options) =>
        {
            options.UseMySQL(connectionString);
            options.AddInterceptors(serviceProvider.GetRequiredService<AuditSaveChangesInterceptor>());
        });

        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IEmailSender, ConsoleEmailSender>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();

        services.AddSingleton<ISlaCalculator, SlaCalculator>();
        services.AddScoped<ITicketWorkflowService, TicketWorkflowService>();
        services.AddScoped<IAssignmentService, AssignmentService>();
        services.AddScoped<ITicketService, TicketService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<IKnowledgeBaseService, KnowledgeBaseService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IAuditLogService, AuditLogService>();
        services.AddScoped<IAiClassifierService, AiClassifierService>();
        services.AddScoped<IGroqService, GroqService>();
        services.AddScoped<IAiAssistantService, AiAssistantService>();

        services.AddHttpClient("AiClassifier");
        services.AddHostedService<SlaMonitorService>();

        return services;
    }
}
