using AuditTrail.Application.Contracts;
using AuditTrail.Domain.Enums;
using FluentValidation;

namespace AuditTrail.Application.Validation
{
    public sealed class AuditRequestValidator : AbstractValidator<AuditRequest>
    {
        public AuditRequestValidator()
        {
            RuleFor(x => x.Action)
                .IsInEnum();

            RuleFor(x => x.EntityName)
                .NotEmpty();

            RuleFor(x => x.UserId)
                .NotEmpty();

            When(x => x.Action == AuditAction.Updated, () =>
            {
                RuleFor(x => x.Before)
                    .NotNull()
                    .WithMessage("Before object must be provided for Updated actions.");

                RuleFor(x => x.After)
                    .NotNull()
                    .WithMessage("After object must be provided for Updated actions.");
            });

            When(x => x.Action == AuditAction.Created, () =>
            {
                RuleFor(x => x.After)
                    .NotNull()
                    .WithMessage("After object must be provided for Created actions.");
            });

            When(x => x.Action == AuditAction.Deleted, () =>
            {
                RuleFor(x => x.Before)
                    .NotNull()
                    .WithMessage("Before object must be provided for Deleted actions.");
            });
        }
    }
}
