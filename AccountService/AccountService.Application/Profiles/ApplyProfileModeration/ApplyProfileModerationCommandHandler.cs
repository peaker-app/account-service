using AccountService.Domain.Profiles;
using Common.Application.Abstractions;
using Common.Application.Messaging;
using Common.Domain.Results;

namespace AccountService.Application.Profiles.ApplyProfileModeration;

internal sealed class ApplyProfileModerationCommandHandler(IProfileRepository profileRepository, IUnitOfWork unitOfWork)
    : ICommandHandler<ApplyProfileModerationCommand>
{
    public async Task<Result> Handle(ApplyProfileModerationCommand command, CancellationToken cancellationToken)
    {
        Profile? profile = await profileRepository.GetByUserIdAsync(command.UserId, cancellationToken);

        if (profile is null)
        {
            return Result.Success();
        }

        if (command.Hide)
        {
            profile.Hide();
        }
        else
        {
            profile.Restore();
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }
}
