using FluentValidation;
using ITHelpDesk.Application.DTOs.Features;
using ITHelpDesk.Application.DTOs.Tickets;

namespace ITHelpDesk.Application.Validators;

public sealed class CreateTicketRequestValidator : AbstractValidator<CreateTicketRequest>
{
    public CreateTicketRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(5).MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MinimumLength(10).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.CategoryId).GreaterThan(0);
    }
}

public sealed class UpdateTicketRequestValidator : AbstractValidator<UpdateTicketRequest>
{
    public UpdateTicketRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MinimumLength(5).MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MinimumLength(10).MaximumLength(4000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.CategoryId).GreaterThan(0);
        RuleFor(x => x.RowVersion).GreaterThan(0);
    }
}

public sealed class ChangeTicketStatusRequestValidator : AbstractValidator<ChangeTicketStatusRequest>
{
    public ChangeTicketStatusRequestValidator()
    {
        RuleFor(x => x.NewStatus).IsInEnum();
        RuleFor(x => x.RowVersion).GreaterThan(0);
        RuleFor(x => x.Reason).MaximumLength(500);
    }
}

public sealed class AssignTicketRequestValidator : AbstractValidator<AssignTicketRequest>
{
    public AssignTicketRequestValidator()
    {
        RuleFor(x => x.AgentId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public sealed class TransferTicketRequestValidator : AbstractValidator<TransferTicketRequest>
{
    public TransferTicketRequestValidator()
    {
        RuleFor(x => x.TargetAgentId).NotEmpty();
        RuleFor(x => x.Notes).MaximumLength(500);
    }
}

public sealed class CreateCommentRequestValidator : AbstractValidator<CreateCommentRequest>
{
    public CreateCommentRequestValidator()
    {
        RuleFor(x => x.Content).NotEmpty().MaximumLength(2000);
    }
}

public sealed class RateTicketRequestValidator : AbstractValidator<RateTicketRequest>
{
    public RateTicketRequestValidator()
    {
        RuleFor(x => x.Score).InclusiveBetween(1, 5);
        RuleFor(x => x.Feedback).MaximumLength(1000);
    }
}

public sealed class SaveKnowledgeArticleRequestValidator : AbstractValidator<SaveKnowledgeArticleRequest>
{
    public SaveKnowledgeArticleRequestValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty().MaximumLength(15000);
        RuleFor(x => x.Keywords).NotNull().MaximumLength(500);
    }
}

public sealed class AiClassifyRequestValidator : AbstractValidator<AiClassifyRequest>
{
    public AiClassifyRequestValidator()
    {
        RuleFor(x => x.Title).MaximumLength(200);
        RuleFor(x => x.Description).NotEmpty().MinimumLength(5).MaximumLength(4000);
    }
}

public sealed class SaveDepartmentRequestValidator : AbstractValidator<SaveDepartmentRequest>
{
    public SaveDepartmentRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(300);
    }
}

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Description).MaximumLength(300);
    }
}

public sealed class UpdateSlaPolicyRequestValidator : AbstractValidator<UpdateSlaPolicyRequest>
{
    public UpdateSlaPolicyRequestValidator()
    {
        RuleFor(x => x.ResponseTimeMinutes).InclusiveBetween(5, 10080);
        RuleFor(x => x.ResolutionTimeMinutes)
            .InclusiveBetween(15, 43200)
            .GreaterThanOrEqualTo(x => x.ResponseTimeMinutes);
    }
}
