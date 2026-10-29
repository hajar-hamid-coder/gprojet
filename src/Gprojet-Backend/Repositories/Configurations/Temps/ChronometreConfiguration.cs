using Gprojet.Backend.Entities.Temps;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Temps;

public sealed class ChronometreConfiguration : ConfigurationEntiteAuditable<Chronometre>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Chronometre> builder)
    {
        builder.ToTable("chronometre", "temps");

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Tache).WithMany().HasForeignKey(e => e.TacheId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Categorie).WithMany().HasForeignKey(e => e.CategorieId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.AgentId, "ux_chronometre_agent").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.TicketId, "ix_chronometre_ticket");
        builder.HasIndex(e => e.TacheId, "ix_chronometre_tache");
        builder.HasIndex(e => e.ProjetId, "ix_chronometre_projet");
        builder.HasIndex(e => e.CategorieId, "ix_chronometre_categorie");
    }
}
