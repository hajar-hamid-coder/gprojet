using Gprojet.Backend.Entities.Projets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Projets;

public sealed class DepotGitlabConfiguration : ConfigurationEntiteAuditable<DepotGitlab>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<DepotGitlab> builder)
    {
        builder.ToTable("depot_gitlab", "projet", t =>
            t.HasCheckConstraint("depot_gitlab_type_depot_check", "type_depot IN ('BACKEND','FRONTEND','INFRA')"));

        builder.Property(e => e.TypeDepot).HasMaxLength(20);
        builder.Property(e => e.Chemin).HasMaxLength(300);
        builder.Property(e => e.UrlWeb).HasMaxLength(500);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ProjetId, e.TypeDepot }, "ux_depot_gitlab_type").IsUnique().HasFilter("NOT est_supprime");
    }
}
