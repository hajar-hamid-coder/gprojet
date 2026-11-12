using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Securite;

public sealed class PointControleConfiguration : ConfigurationEntiteAuditable<PointControle>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<PointControle> builder)
    {
        builder.ToTable("point_controle", "securite", t =>
            t.HasCheckConstraint("point_controle_statut_check", "statut IN ('A_VERIFIER','CONFORME','NON_CONFORME','NON_APPLICABLE')"));

        builder.Property(e => e.Ordre).HasDefaultValueSql("0");
        builder.Property(e => e.Code).HasMaxLength(30);
        builder.Property(e => e.Libelle).HasMaxLength(500);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'A_VERIFIER'");

        builder.HasOne(e => e.Checklist).WithMany(c => c.Points).HasForeignKey(e => e.ChecklistId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.VerifiePar).WithMany().HasForeignKey(e => e.VerifieParId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ChecklistId, e.Code }, "ux_point_controle_code").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => new { e.ChecklistId, e.Ordre }, "ix_point_controle_checklist");
        builder.HasIndex(e => e.VerifieParId, "ix_point_controle_verifie_par");
    }
}
