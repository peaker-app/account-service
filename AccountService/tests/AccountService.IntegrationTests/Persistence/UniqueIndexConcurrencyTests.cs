using AccountService.Domain.Collections;
using AccountService.Domain.Profiles;
using AccountService.Infrastructure.Persistence;
using Common.Application.Exceptions;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AccountService.IntegrationTests.Persistence;

[Collection(nameof(AccountServiceCollection))]
public sealed class UniqueIndexConcurrencyTests(AccountServiceApiFactory factory)
{
    [Fact]
    public async Task SaveChanges_WithASlugTakenInTheMeantime_ThrowsAConcurrencyConflict()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AccountDbContext context = scope.ServiceProvider.GetRequiredService<AccountDbContext>();
        Profile winner = await SeededProfileAsync(context);
        Profile loser = await SeededProfileAsync(context);

        loser.ChangeSlug(winner.Slug);
        Func<Task> save = () => context.SaveChangesAsync();

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    [Fact]
    public async Task SaveChanges_WithACollectionNameTakenInTheMeantime_ThrowsAConcurrencyConflict()
    {
        await using AsyncServiceScope scope = factory.Services.CreateAsyncScope();
        AccountDbContext context = scope.ServiceProvider.GetRequiredService<AccountDbContext>();
        Profile profile = await SeededProfileAsync(context);
        CollectionDetails details = new(CollectionName.Create("Pirineos").Value, null);

        context.Collections.Add(Collection.Create(new CollectionDraft(profile.Id, details)).Value);
        await context.SaveChangesAsync();
        context.Collections.Add(Collection.Create(new CollectionDraft(profile.Id, details)).Value);
        Func<Task> save = () => context.SaveChangesAsync();

        await save.Should().ThrowAsync<ConcurrencyConflictException>();
    }

    private async Task<Profile> SeededProfileAsync(AccountDbContext context)
    {
        Guid userId = ApiTestHelpers.NewUserId();
        await factory.SeedProfileAsync(userId, ApiTestHelpers.UniqueUsername());

        return await context.Profiles.SingleAsync(profile => profile.UserId == userId);
    }
}
