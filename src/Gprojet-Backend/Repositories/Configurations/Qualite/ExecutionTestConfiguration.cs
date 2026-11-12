using Gprojet.Backend.Entities.Qualite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Qualite;

public sealed class ExecutionTestConfiguration : ConfigurationEntiteAuditable<ExecutionTest>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ExecutionTest> builder)
    {
        builder.ToTable("execution_test", "qualite", t =>
        {
            t.HasCheckConstraint("execution_test_statut_check", "statut IN ('NON_EXECUTE','PASSE','ECHEC','BLOQUE','NON_APPLICABLE')");
            t.HasCheckConstraint("execution_test_source_check", "source IN ('MANUELLE','AUTOMATIQUE')");
            t.HasCheckConstraint("execution_test_duree_ms_check", "duree_ms >= 0");
            t.HasCheckConstraint("execution_test_etape_en_echec_check", "etape_en_echec > 0");
            t.HasCheckConstraint("ck_execution_test_date", "statut = 'NON_EXECUTE' OR execute_le IS NOT NULL");
        });

        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'NON_EXECUTE'");
        builder.Property(e => e.Source).HasMaxLength(15).HasDefaultValueSql("'MANUELLE'");
        builder.Property(e => e.PipelineId).HasMaxLength(30);

        builder.HasOne(e => e.Campagne).WithMany(c => c.Executions).HasForeignKey(e => e.CampagneId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.CasTest).WithMany().HasForeignKey(e => e.CasTestId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Executeur).WithMany().HasForeignKey(e => e.ExecuteurId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.CampagneId, e.CasTestId }, "ix_execution_test_campagne");
        builder.HasIndex(e => e.CasTestId, "ix_execution_test_cas");
        builder.HasIndex(e => e.ExecuteurId, "ix_execution_test_executeur");
        builder.HasIndex(e => e.TicketId, "ix_execution_test_ticket");
    }
}
