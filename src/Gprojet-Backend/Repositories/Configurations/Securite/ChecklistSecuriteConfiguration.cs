using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Securite;

public sealed class ChecklistSecuriteConfiguration : ConfigurationEntiteAuditable<ChecklistSecurite>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ChecklistSecurite> builder)
    {
        builder.ToTable("checklist_securite", "securite", t =>
        {
            t.HasCheckConstraint("checklist_securite_referentiel_check", "referentiel IN ('OWASP_TOP10','ASVS','NATIONAL','AUTRE')");
            t.HasCheckConstraint("checklist_securite_statut_check", "statut IN ('EN_COURS','TERMINEE')");
        });

        builder.Property(e => e.Referentiel).HasMaxLength(15);
        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.Statut).HasMaxLength(10).HasDefaultValueSql("'EN_COURS'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Phase).WithMany().HasForeignKey(e => e.PhaseId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.ProjetId, "ix_checklist_securite_projet");
        builder.HasIndex(e => e.PhaseId, "ix_checklist_securite_phase");
    }
}
