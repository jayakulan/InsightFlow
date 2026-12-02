using FluentValidation;
using InsightFlow.Application.DTOs.Workspace;

namespace InsightFlow.Application.Validators;

public sealed class CreateWorkspaceRequestValidator : AbstractValidator<CreateWorkspaceRequest>
{
    public CreateWorkspaceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Workspace name is required.")
            .MinimumLength(2).WithMessage("Workspace name must be at least 2 characters.")
            .MaximumLength(80);

        RuleFor(x => x.Description)
            .MaximumLength(300);
    }
}

public sealed class UpdateWorkspaceRequestValidator : AbstractValidator<UpdateWorkspaceRequest>
{
    public UpdateWorkspaceRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Workspace name is required.")
            .MinimumLength(2).WithMessage("Workspace name must be at least 2 characters.")
            .MaximumLength(80);

        RuleFor(x => x.Description)
            .MaximumLength(300);
    }
}
