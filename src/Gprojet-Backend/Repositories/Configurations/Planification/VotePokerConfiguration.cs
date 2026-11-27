using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class VotePokerConfiguration : ConfigurationEntiteAuditable<VotePoker>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<VotePoker> builder)
    {
        builder.ToTable("vote_poker", "planif", t => t.HasCheckConstraint("vote_poker_valeur_check", "valeur >= 0"));

        builder.Property(e => e.Valeur).HasPrecision(5, 1);

        builder.HasOne(e => e.SprintTicket).WithMany().HasForeignKey(e => e.SprintTicketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.SprintTicketId, e.AgentId }, "ux_vote_poker").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.AgentId, "ix_vote_poker_agent");
    }
}
