using Gprojet.Backend.Entities.Commun;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Commun;

public sealed class VueEnregistreeConfiguration : ConfigurationEntiteAuditable<VueEnregistree>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<VueEnregistree> builder)
    {
        builder.ToTable("vue_enregistree", "commun", t => t.HasCheckConstraint("vue_enregistree_cible_check", "cible IN ('PROJET','TACHE','TICKET')"));

        builder.Property(e => e.Nom).HasMaxLength(100);
        builder.Property(e => e.Cible).HasMaxLength(10);
        builder.Property(e => e.Requete).HasMaxLength(500);

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.PartageEntite).WithMany().HasForeignKey(e => e.PartageEntiteId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.AgentId, e.Cible, e.Nom }, "ux_vue_enregistree_nom").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.PartageEntiteId, "ix_vue_enregistree_partage").HasFilter("NOT est_supprime AND partage_entite_id IS NOT NULL");
    }
}
