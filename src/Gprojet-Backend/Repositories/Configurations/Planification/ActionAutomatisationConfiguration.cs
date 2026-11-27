using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class ActionAutomatisationConfiguration : ConfigurationEntiteAuditable<ActionAutomatisation>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ActionAutomatisation> builder)
    {
        builder.ToTable("action_automatisation", "planif", t =>
        {
            t.HasCheckConstraint("action_automatisation_ordre_check", "ordre >= 1");
            t.HasCheckConstraint("action_automatisation_type_action_check", "type_action IN ('ASSIGNER','NOTIFIER','CHANGER_STATUT','ESCALADER')");
            t.HasCheckConstraint("action_automatisation_destinataire_check", "destinataire IN ('CHEF_PROJET','ASSIGNE','RAPPORTEUR')");
            t.HasCheckConstraint("ck_action_automatisation_parametres",
                "(type_action = 'ASSIGNER') = (agent_id IS NOT NULL) AND (type_action = 'CHANGER_STATUT') = (statut_id IS NOT NULL) AND (type_action = 'NOTIFIER') = (destinataire IS NOT NULL)");
        });

        builder.Property(e => e.TypeAction).HasMaxLength(15);
        builder.Property(e => e.Destinataire).HasMaxLength(15);

        builder.HasOne(e => e.Regle).WithMany(r => r.Actions).HasForeignKey(e => e.RegleId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Statut).WithMany().HasForeignKey(e => e.StatutId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.RegleId, e.Ordre }, "ux_action_automatisation_ordre").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.AgentId, "ix_action_automatisation_agent");
        builder.HasIndex(e => e.StatutId, "ix_action_automatisation_statut");
    }
}
