using Gprojet.Backend.Entities.Deploiement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Deploiement;

public sealed class ExecutionDeploiementConfiguration : ConfigurationEntiteAuditable<ExecutionDeploiement>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ExecutionDeploiement> builder)
    {
        builder.ToTable("execution_deploiement", "deploiement", t =>
        {
            t.HasCheckConstraint("execution_deploiement_statut_check", "statut IN ('PLANIFIE','EN_COURS','REUSSI','ECHEC','ANNULE')");
            t.HasCheckConstraint("ck_execution_deploiement_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
        });

        builder.Property(e => e.Version).HasMaxLength(100);
        builder.Property(e => e.PipelineId).HasMaxLength(30);
        builder.Property(e => e.PipelineUrl).HasMaxLength(500);
        builder.Property(e => e.Statut).HasMaxLength(20).HasDefaultValueSql("'PLANIFIE'");

        builder.HasOne(e => e.Environnement).WithMany().HasForeignKey(e => e.EnvironnementId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.DeployePar).WithMany().HasForeignKey(e => e.DeployeParId).OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.ApprouvePar).WithMany().HasForeignKey(e => e.ApprouveParId).OnDelete(DeleteBehavior.SetNull);
        builder.Property(e => e.EstRollback).HasDefaultValue(false);

        builder.HasIndex(e => e.ApprouveParId, "ix_execution_deploiement_approuve_par");
        builder.HasIndex(e => new { e.EnvironnementId, e.DebutLe }, "ix_execution_deploiement_environnement").IsDescending(false, true);
        builder.HasIndex(e => e.DeployeParId, "ix_execution_deploiement_deploye_par");
    }
}
