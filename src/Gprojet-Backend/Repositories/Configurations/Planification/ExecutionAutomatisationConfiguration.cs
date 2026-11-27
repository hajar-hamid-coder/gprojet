using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class ExecutionAutomatisationConfiguration : ConfigurationEntiteAuditable<ExecutionAutomatisation>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ExecutionAutomatisation> builder)
    {
        builder.ToTable("execution_automatisation", "planif", t =>
        {
            t.HasCheckConstraint("execution_automatisation_profondeur_check", "profondeur >= 0");
            t.HasCheckConstraint("execution_automatisation_resultat_check", "resultat IN ('SUCCES','ECHEC','BOUCLE')");
        });

        builder.Property(e => e.Resultat).HasMaxLength(10);
        builder.Property(e => e.Detail).HasMaxLength(1000);

        builder.HasOne(e => e.Regle).WithMany().HasForeignKey(e => e.RegleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Projet>().WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Ticket>().WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.RegleId, e.TicketId }, "ix_execution_automatisation_regle");
        builder.HasIndex(e => new { e.ProjetId, e.DateExecution }, "ix_execution_automatisation_projet");
        builder.HasIndex(e => e.TicketId, "ix_execution_automatisation_ticket");
    }
}
