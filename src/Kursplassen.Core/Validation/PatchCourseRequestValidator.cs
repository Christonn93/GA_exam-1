using FluentValidation;
using Kursplassen.Core.DTOs.Courses;

namespace Kursplassen.Core.Validation;

public class PatchCourseRequestValidator : AbstractValidator<PatchCourseRequest>
{
    public PatchCourseRequestValidator()
    {
        // Partial update: validate each field only when it is provided.
        // Cross-field rules (e.g. end after start) are enforced in the service,
        // where the merged entity is available.

        RuleFor(x => x.Title)
            .MaximumLength(180).WithMessage("Title must not exceed 180 characters.")
            .When(x => x.Title is not null);

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description must not be empty.")
            .When(x => x.Description is not null);

        RuleFor(x => x.Location)
            .MaximumLength(180).WithMessage("Location must not exceed 180 characters.")
            .When(x => x.Location is not null);

        RuleFor(x => x.Capacity)
            .GreaterThanOrEqualTo(1).WithMessage("Capacity must be at least 1.")
            .When(x => x.Capacity.HasValue);

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Invalid course status.")
            .When(x => x.Status.HasValue);
    }
}
