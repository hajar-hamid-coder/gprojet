using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class DemandeChangementConfiguration : ConfigurationEntiteAuditable<DemandeChangement>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<DemandeChangement> builder)
    {
        builder.ToTable("demande_changement", "exigences", t =>
        {
            t.HasCheckConstraint("demande_changement_impact_charge_jh_check", "impact_charge_jh >= 0");
            t.HasCheckConstraint("demande_changement_statut_check", "statut IN ('SOUMISE','EN_ANALYSE','ACCEPTEE','REJETEE','REALISEE')");
            t.HasCheckConstraint("ck_demande_changement_motif", "statut <> 'REJETEE' OR motif_decision IS NOT NULL");
        });

        builder.Property(e => e.Titre).HasMaxLength(250);
        builder.Property(e => e.TitrePropose).HasMaxLength(250);
        builder.Property(e => e.ImpactChargeJh).HasPrecision(8, 2);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'SOUMISE'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Exigence).WithMany().HasForeignKey(e => e.ExigenceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Demandeur).WithMany().HasForeignKey(e => e.DemandeurId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Decideur).WithMany().HasForeignKey(e => e.DecideurId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_demande_changement_numero").IsUnique();
        builder.HasIndex(e => e.ExigenceId, "ix_demande_changement_exigence");
        builder.HasIndex(e => e.DemandeurId, "ix_demande_changement_demandeur");
        builder.HasIndex(e => e.DecideurId, "ix_demande_changement_decideur");
    }
}
