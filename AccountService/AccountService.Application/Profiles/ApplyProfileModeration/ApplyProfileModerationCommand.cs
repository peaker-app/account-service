using Common.Application.Messaging;

namespace AccountService.Application.Profiles.ApplyProfileModeration;

public sealed record ApplyProfileModerationCommand(Guid UserId, bool Hide) : ICommand;
