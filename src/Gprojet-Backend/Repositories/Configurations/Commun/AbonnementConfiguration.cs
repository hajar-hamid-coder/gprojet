using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Commun;

public sealed class AbonnementConfiguration : ConfigurationEntiteAuditable<Abonnement>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Abonnement> builder)
    {
        builder.ToTable("abonnement", "commun");

        builder.Property(e => e.TypeCible).HasMaxLength(30);

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.AgentId, e.TypeCible, e.CibleId }, "ux_abonnement").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.TypeCible, e.CibleId }, "ix_abonnement_cible").HasFilter("NOT est_supprime");
    }
}
