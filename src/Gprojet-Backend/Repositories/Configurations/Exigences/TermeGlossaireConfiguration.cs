using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class TermeGlossaireConfiguration : ConfigurationEntiteAuditable<TermeGlossaire>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<TermeGlossaire> builder)
    {
        builder.ToTable("terme_glossaire", "exigences");

        builder.Property(e => e.Terme).HasMaxLength(150);
        builder.Property(e => e.Synonymes).HasMaxLength(500);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ProjetId, e.Terme }, "ux_terme_glossaire").IsUnique().HasFilter("NOT est_supprime");
    }
}
