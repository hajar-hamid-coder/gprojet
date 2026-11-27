using Gprojet.Backend.Entities.Planification;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Planification;

public sealed class SprintConfiguration : ConfigurationEntiteAuditable<Sprint>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Sprint> builder)
    {
        builder.ToTable("sprint", "planif", t =>
        {
            t.HasCheckConstraint("sprint_numero_check", "numero >= 1");
            t.HasCheckConstraint("sprint_statut_check", "statut IN ('PLANIFIE','EN_COURS','TERMINE')");
            t.HasCheckConstraint("ck_sprint_dates", "date_fin >= date_debut");
            t.HasCheckConstraint("ck_sprint_cloture", "statut <> 'TERMINE' OR (points_engages IS NOT NULL AND points_termines IS NOT NULL)");
        });

        builder.Property(e => e.Nom).HasMaxLength(150);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'PLANIFIE'");
        builder.Property(e => e.PointsEngages).HasPrecision(8, 1);
        builder.Property(e => e.PointsTermines).HasPrecision(8, 1);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Phase).WithMany().HasForeignKey(e => e.PhaseId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_sprint_numero").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.PhaseId, "ix_sprint_phase");
    }
}
