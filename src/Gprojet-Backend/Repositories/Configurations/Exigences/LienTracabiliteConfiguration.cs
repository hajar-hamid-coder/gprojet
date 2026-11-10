using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class LienTracabiliteConfiguration : ConfigurationEntiteAuditable<LienTracabilite>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<LienTracabilite> builder)
    {
        builder.ToTable("lien_tracabilite", "exigences", t =>
            t.HasCheckConstraint("ck_lien_tracabilite_cible", "num_nonnulls(ecran_id, ticket_id, entite_id, regle_gestion_id) = 1"));

        builder.HasOne(e => e.Exigence).WithMany().HasForeignKey(e => e.ExigenceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Ecran).WithMany().HasForeignKey(e => e.EcranId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Entite).WithMany().HasForeignKey(e => e.EntiteId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.RegleGestion).WithMany().HasForeignKey(e => e.RegleGestionId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ExigenceId, e.EcranId }, "ux_lien_tracabilite_ecran").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.ExigenceId, e.TicketId }, "ux_lien_tracabilite_ticket").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.ExigenceId, e.EntiteId }, "ux_lien_tracabilite_entite").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.ExigenceId, e.RegleGestionId }, "ux_lien_tracabilite_regle").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.EcranId, "ix_lien_tracabilite_ecran");
        builder.HasIndex(e => e.TicketId, "ix_lien_tracabilite_ticket");
        builder.HasIndex(e => e.EntiteId, "ix_lien_tracabilite_entite");
        builder.HasIndex(e => e.RegleGestionId, "ix_lien_tracabilite_regle");
    }
}
