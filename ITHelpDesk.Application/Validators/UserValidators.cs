using FluentValidation;
using ITHelpDesk.Application.DTOs.Users;
using ITHelpDesk.Domain.Constants;

namespace ITHelpDesk.Application.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(256);
        RuleFor(x => x.Password).ApplyStrongPasswordRules();
        RuleFor(x => x.EmployeeId).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Role)
            .NotEmpty()
            .Must(r => Roles.All.Contains(r, StringComparer.OrdinalIgnoreCase))
            .WithMessage("Invalid role specified.");
    }
}

public sealed class UpdateUserRequestValidator : AbstractValidator<UpdateUserRequest>
{
    public UpdateUserRequestValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(150);
        RuleFor(x => x.EmployeeId).NotEmpty().MaximumLength(50);
    }
}

public sealed class UpdateAgentSkillsRequestValidator : AbstractValidator<UpdateAgentSkillsRequest>
{
    public UpdateAgentSkillsRequestValidator()
    {
        RuleFor(x => x.CategoryIds).NotNull();
    }
}
