using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Cadrage;

public sealed class VoteConfiguration : ConfigurationEntiteAuditable<Vote>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Vote> builder)
    {
        builder.ToTable("vote", "cadrage", t =>
        {
            t.HasCheckConstraint("vote_poids_check", "poids BETWEEN 1 AND 10");
            t.HasCheckConstraint("ck_vote_cible", "num_nonnulls(post_it_id, idee_id) = 1");
        });

        builder.Property(e => e.Poids).HasDefaultValueSql("1");

        builder.HasOne(e => e.Agent).WithMany().HasForeignKey(e => e.AgentId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.PostIt).WithMany().HasForeignKey(e => e.PostItId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Idee).WithMany().HasForeignKey(e => e.IdeeId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.AgentId, e.PostItId }, "ux_vote_post_it").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.AgentId, e.IdeeId }, "ux_vote_idee").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.PostItId, "ix_vote_post_it");
        builder.HasIndex(e => e.IdeeId, "ix_vote_idee");
    }
}
