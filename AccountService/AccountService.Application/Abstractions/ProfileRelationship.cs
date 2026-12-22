namespace AccountService.Application.Abstractions;

public sealed record ProfileRelationship(bool Follows, bool Blocked)
{
    public static readonly ProfileRelationship Stranger = new(Follows: false, Blocked: false);
}
