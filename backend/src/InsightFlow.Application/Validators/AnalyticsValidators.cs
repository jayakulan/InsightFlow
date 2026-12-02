using FluentValidation;
using InsightFlow.Application.DTOs.Analytics;

namespace InsightFlow.Application.Validators;

public sealed class PeriodCompareRequestValidator : AbstractValidator<PeriodCompareRequest>
{
    public PeriodCompareRequestValidator()
    {
        RuleFor(x => x.WorkspaceId).NotEmpty();
        RuleFor(x => x.PeriodAEnd)
            .GreaterThanOrEqualTo(x => x.PeriodAStart)
            .WithMessage("Period A end date must be on or after start date.");
        RuleFor(x => x.PeriodBEnd)
            .GreaterThanOrEqualTo(x => x.PeriodBStart)
            .WithMessage("Period B end date must be on or after start date.");
    }
}
