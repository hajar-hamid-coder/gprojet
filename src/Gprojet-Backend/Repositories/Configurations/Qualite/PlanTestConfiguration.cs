using Gprojet.Backend.Entities.Qualite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Qualite;

public sealed class PlanTestConfiguration : ConfigurationEntiteAuditable<PlanTest>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PlanTest> builder)
    {
        builder.ToTable("plan_test", "qualite", t =>
            t.HasCheckConstraint("plan_test_statut_check", "statut IN ('BROUILLON','VALIDE','ARCHIVE')"));

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.VersionCible).HasMaxLength(100);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'BROUILLON'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_plan_test_numero").IsUnique();
    }
}
