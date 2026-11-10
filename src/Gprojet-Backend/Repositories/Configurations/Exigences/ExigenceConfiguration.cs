using Gprojet.Backend.Entities.Exigences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Exigences;

public sealed class ExigenceConfiguration : ConfigurationEntiteAuditable<Exigence>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Exigence> builder)
    {
        builder.ToTable("exigence", "exigences", t =>
        {
            t.HasCheckConstraint("exigence_type_exigence_check", "type_exigence IN ('FONCTIONNELLE','NON_FONCTIONNELLE')");
            t.HasCheckConstraint("exigence_priorite_check", "priorite IN ('MUST','SHOULD','COULD','WONT')");
            t.HasCheckConstraint("exigence_statut_check", "statut IN ('BROUILLON','A_VALIDER','VALIDEE','REJETEE','OBSOLETE')");
        });

        builder.Property(e => e.TypeExigence).HasMaxLength(20);
        builder.Property(e => e.Titre).HasMaxLength(250);
        builder.Property(e => e.Priorite).HasMaxLength(10).HasDefaultValueSql("'SHOULD'");
        builder.Property(e => e.Source).HasMaxLength(200);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'BROUILLON'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Idee).WithMany().HasForeignKey(e => e.IdeeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.PostIt).WithMany().HasForeignKey(e => e.PostItId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.ValidePar).WithMany().HasForeignKey(e => e.ValideParId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_exigence_numero").IsUnique();
        builder.HasIndex(e => e.IdeeId, "ix_exigence_idee");
        builder.HasIndex(e => e.PostItId, "ix_exigence_post_it");
        builder.HasIndex(e => e.ValideParId, "ix_exigence_valide_par");
    }
}
