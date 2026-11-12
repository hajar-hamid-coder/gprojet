using Gprojet.Backend.Entities.Qualite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Qualite;

public sealed class CampagneTestConfiguration : ConfigurationEntiteAuditable<CampagneTest>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<CampagneTest> builder)
    {
        builder.ToTable("campagne_test", "qualite", t =>
        {
            t.HasCheckConstraint("campagne_test_type_campagne_check", "type_campagne IN ('VABF','VSR','NON_REGRESSION','AUTRE')");
            t.HasCheckConstraint("campagne_test_statut_check", "statut IN ('PLANIFIEE','EN_COURS','TERMINEE','VALIDEE')");
            t.HasCheckConstraint("ck_campagne_test_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
            t.HasCheckConstraint("ck_campagne_test_validation", "statut <> 'VALIDEE' OR valide_le IS NOT NULL");
        });

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.TypeCampagne).HasMaxLength(15).HasDefaultValueSql("'VABF'");
        builder.Property(e => e.Version).HasMaxLength(100);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'PLANIFIEE'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.PlanTest).WithMany().HasForeignKey(e => e.PlanTestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Environnement).WithMany().HasForeignKey(e => e.EnvironnementId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.ValidePar).WithMany().HasForeignKey(e => e.ValideParId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_campagne_test_numero").IsUnique();
        builder.HasIndex(e => e.PlanTestId, "ix_campagne_test_plan");
        builder.HasIndex(e => e.EnvironnementId, "ix_campagne_test_environnement");
        builder.HasIndex(e => e.ValideParId, "ix_campagne_test_valide_par");
    }
}
