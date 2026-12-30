using AccountService.Application.Profiles.SearchProfiles;
using Common.Application.Messaging;

namespace AccountService.Application.Profiles.GetProfileCards;

public sealed record GetProfileCardsQuery(IReadOnlyCollection<Guid> UserIds) : IQuery<IReadOnlyList<ProfileCardResponse>>;
