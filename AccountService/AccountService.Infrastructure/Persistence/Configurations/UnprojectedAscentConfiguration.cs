using AccountService.Domain.ProfileAscents;
using Common.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AccountService.Infrastructure.Persistence.Configurations;

internal sealed class UnprojectedAscentConfiguration : EntityConfiguration<UnprojectedAscent>
{
    private const int VisibilityLength = 20;

    public override void Configure(EntityTypeBuilder<UnprojectedAscent> builder)
    {
        base.Configure(builder);

        builder.ToTable("unprojected_ascents");
        builder.Ignore(ascent => ascent.PendingChange);

        builder.Property(ascent => ascent.Id).HasColumnName("ascent_id");
        builder.Property(ascent => ascent.IsDeleted).HasColumnName("is_deleted").IsRequired();
        builder.Property(ascent => ascent.AscentDate).HasColumnName("ascent_date");
        builder.Property(ascent => ascent.IsModerationHidden).HasColumnName("moderation_hidden").IsRequired();
        builder.Property(ascent => ascent.LastEventAtUtc).HasColumnName("last_event_at_utc").IsRequired();

        builder.Property(ascent => ascent.Visibility)
            .HasColumnName("visibility")
            .HasMaxLength(VisibilityLength)
            .HasConversion<string>();
    }
}
