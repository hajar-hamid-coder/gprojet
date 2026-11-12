using Gprojet.Backend.Entities.Qualite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Qualite;

public sealed class CasTestConfiguration : ConfigurationEntiteAuditable<CasTest>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<CasTest> builder)
    {
        builder.ToTable("cas_test", "qualite", t =>
        {
            t.HasCheckConstraint("cas_test_priorite_check", "priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')");
            t.HasCheckConstraint("cas_test_type_cas_check", "type_cas IN ('MANUEL','AUTOMATISE')");
            t.HasCheckConstraint("cas_test_statut_check", "statut IN ('ACTIF','OBSOLETE')");
            t.HasCheckConstraint("ck_cas_test_automatise", "type_cas <> 'AUTOMATISE' OR nom_automatise IS NOT NULL");
        });

        builder.Property(e => e.Titre).HasMaxLength(250);
        builder.Property(e => e.Priorite).HasMaxLength(10).HasDefaultValueSql("'NORMALE'");
        builder.Property(e => e.TypeCas).HasMaxLength(10).HasDefaultValueSql("'MANUEL'");
        builder.Property(e => e.NomAutomatise).HasMaxLength(300);
        builder.Property(e => e.Statut).HasMaxLength(10).HasDefaultValueSql("'ACTIF'");

        builder.HasOne(e => e.PlanTest).WithMany(p => p.Cas).HasForeignKey(e => e.PlanTestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Exigence).WithMany().HasForeignKey(e => e.ExigenceId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.CritereAcceptation).WithMany().HasForeignKey(e => e.CritereAcceptationId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_cas_test_numero").IsUnique();
        builder.HasIndex(e => new { e.PlanTestId, e.NomAutomatise }, "ux_cas_test_nom_automatise").IsUnique()
            .HasFilter("NOT est_supprime AND nom_automatise IS NOT NULL");
        builder.HasIndex(e => e.PlanTestId, "ix_cas_test_plan");
        builder.HasIndex(e => e.ExigenceId, "ix_cas_test_exigence");
        builder.HasIndex(e => e.CritereAcceptationId, "ix_cas_test_critere");
    }
}
