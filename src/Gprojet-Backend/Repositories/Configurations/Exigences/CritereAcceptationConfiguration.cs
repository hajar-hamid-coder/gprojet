using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class CritereAcceptationConfiguration : ConfigurationEntiteAuditable<CritereAcceptation>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<CritereAcceptation> builder)
    {
        builder.ToTable("critere_acceptation", "exigences");

        builder.Property(e => e.Ordre).HasDefaultValueSql("0");

        builder.HasOne(e => e.UserStory).WithMany().HasForeignKey(e => e.UserStoryId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.UserStoryId, e.Ordre }, "ix_critere_acceptation_user_story");
    }
}
