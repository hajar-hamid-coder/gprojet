using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Temps;

public sealed class AlerteChargeConfiguration : ConfigurationEntiteAuditable<AlerteCharge>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<AlerteCharge> builder)
    {
        builder.ToTable("alerte_charge", "temps", t =>
            t.HasCheckConstraint("alerte_charge_type_element_check", "type_element IN ('PROJET','PHASE','TACHE')"));

        builder.Property(e => e.TypeElement).HasMaxLength(10);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.TypeElement, e.ElementId }, "ux_alerte_charge_element").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.ProjetId, "ix_alerte_charge_projet");
    }
}
