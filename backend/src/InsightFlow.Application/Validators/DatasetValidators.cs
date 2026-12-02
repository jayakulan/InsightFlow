using FluentValidation;
using InsightFlow.Application.DTOs.Dataset;

namespace InsightFlow.Application.Validators;

public sealed class UpdateDatasetColumnsRequestValidator : AbstractValidator<UpdateDatasetColumnsRequest>
{
    public UpdateDatasetColumnsRequestValidator()
    {
        RuleFor(x => x.Columns)
            .NotEmpty().WithMessage("At least one column mapping must be provided.");

        RuleForEach(x => x.Columns).ChildRules(col =>
        {
            col.RuleFor(c => c.ColumnId).NotEmpty();
            col.RuleFor(c => c.DetectedType).IsInEnum();
            col.RuleFor(c => c.SemanticRole).IsInEnum();
        });
    }
}
