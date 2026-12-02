using FluentValidation;
using InsightFlow.Application.DTOs.AI;

namespace InsightFlow.Application.Validators;

public sealed class AiChatRequestValidator : AbstractValidator<AiChatRequest>
{
    public AiChatRequestValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.DatasetId).NotEmpty();
        RuleFor(x => x.Question)
            .NotEmpty().WithMessage("Please enter a question for the AI Data Analyst.")
            .MaximumLength(2000);
    }
}
