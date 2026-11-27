using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class RegleAutomatisationConfiguration : ConfigurationEntiteAuditable<RegleAutomatisation>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<RegleAutomatisation> builder)
    {
        builder.ToTable("regle_automatisation", "planif", t =>
        {
            t.HasCheckConstraint("regle_automatisation_declencheur_check", "declencheur IN ('TICKET_CREE','TICKET_STATUT_MODIFIE','TICKET_INACTIF')");
            t.HasCheckConstraint("regle_automatisation_si_priorite_check", "si_priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')");
            t.HasCheckConstraint("regle_automatisation_si_jours_inactif_check", "si_jours_inactif BETWEEN 1 AND 365");
            t.HasCheckConstraint("ck_regle_automatisation_inactif", "(declencheur = 'TICKET_INACTIF') = (si_jours_inactif IS NOT NULL)");
        });

        builder.Property(e => e.Nom).HasMaxLength(150);
        builder.Property(e => e.EstActive).HasDefaultValueSql("true");
        builder.Property(e => e.Declencheur).HasMaxLength(25);
        builder.Property(e => e.SiPriorite).HasMaxLength(20);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.SiStatut).WithMany().HasForeignKey(e => e.SiStatutId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.SiTypeTicket).WithMany().HasForeignKey(e => e.SiTypeTicketId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.ProjetId, "ix_regle_automatisation_projet").HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.SiStatutId, "ix_regle_automatisation_statut");
        builder.HasIndex(e => e.SiTypeTicketId, "ix_regle_automatisation_type");
    }
}
