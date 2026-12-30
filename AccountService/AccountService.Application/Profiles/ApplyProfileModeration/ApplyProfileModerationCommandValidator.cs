using FluentValidation;

namespace AccountService.Application.Profiles.ApplyProfileModeration;

internal sealed class ApplyProfileModerationCommandValidator : AbstractValidator<ApplyProfileModerationCommand>
{
    public ApplyProfileModerationCommandValidator() => RuleFor(command => command.UserId).NotEmpty();
}
