using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class SprintMembreConfiguration : ConfigurationEntiteAuditable<SprintMembre>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<SprintMembre> builder)
    {
        builder.ToTable("sprint_membre", "planif", t => t.HasCheckConstraint("sprint_membre_disponibilite_jh_check", "disponibilite_jh >= 0"));

        builder.Property(e => e.DisponibiliteJh).HasPrecision(5, 2);

        builder.HasOne(e => e.Sprint).WithMany().HasForeignKey(e => e.SprintId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.SprintId, e.AgentId }, "ux_sprint_membre").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.AgentId, "ix_sprint_membre_agent");
    }
}
