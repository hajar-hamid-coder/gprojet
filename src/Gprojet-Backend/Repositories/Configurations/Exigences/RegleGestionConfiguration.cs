using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class RegleGestionConfiguration : ConfigurationEntiteAuditable<RegleGestion>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<RegleGestion> builder)
    {
        builder.ToTable("regle_gestion", "exigences");

        builder.Property(e => e.Titre).HasMaxLength(250);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_regle_gestion_numero").IsUnique();
    }
}
