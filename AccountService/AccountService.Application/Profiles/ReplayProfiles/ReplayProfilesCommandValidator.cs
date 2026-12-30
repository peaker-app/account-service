using FluentValidation;

namespace AccountService.Application.Profiles.ReplayProfiles;

internal sealed class ReplayProfilesCommandValidator : AbstractValidator<ReplayProfilesCommand>
{
    public const int MaxBatchSize = 1000;

    public ReplayProfilesCommandValidator() =>
        RuleFor(command => command.BatchSize).InclusiveBetween(1, MaxBatchSize);
}
