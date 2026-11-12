using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Securite;

public sealed class VulnerabiliteConfiguration : ConfigurationEntiteAuditable<Vulnerabilite>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Vulnerabilite> builder)
    {
        builder.ToTable("vulnerabilite", "securite", t =>
        {
            t.HasCheckConstraint("vulnerabilite_source_check", "source IN ('MANUELLE','SAST','DAST','DEPENDANCES','CONTENEURS','SECRETS','PENTEST')");
            t.HasCheckConstraint("vulnerabilite_cvss_score_check", "cvss_score BETWEEN 0 AND 10");
            t.HasCheckConstraint("vulnerabilite_criticite_check", "criticite IN ('AUCUNE','FAIBLE','MOYENNE','ELEVEE','CRITIQUE')");
            t.HasCheckConstraint("vulnerabilite_cwe_check", "cwe ~ '^CWE-[0-9]+$'");
            t.HasCheckConstraint("vulnerabilite_cve_check", "cve ~ '^CVE-[0-9]{4}-[0-9]{4,}$'");
        });

        builder.Property(e => e.Source).HasMaxLength(15).HasDefaultValueSql("'MANUELLE'");
        builder.Property(e => e.CvssVecteur).HasMaxLength(200);
        builder.Property(e => e.CvssScore).HasPrecision(3, 1);
        builder.Property(e => e.Criticite).HasMaxLength(10).HasDefaultValueSql("'MOYENNE'");
        builder.Property(e => e.Cwe).HasMaxLength(20);
        builder.Property(e => e.Cve).HasMaxLength(30);
        builder.Property(e => e.Actif).HasMaxLength(250);
        builder.Property(e => e.Emplacement).HasMaxLength(500);
        builder.Property(e => e.Outil).HasMaxLength(100);
        builder.Property(e => e.Empreinte).HasMaxLength(64);
        builder.Property(e => e.DetecteeLe).HasDefaultValueSql("now()");

        builder.HasOne(e => e.Ticket).WithOne().HasForeignKey<Vulnerabilite>(e => e.TicketId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.TicketId, "ux_vulnerabilite_ticket").IsUnique();
        builder.HasIndex(e => new { e.ProjetId, e.Empreinte }, "ux_vulnerabilite_empreinte").IsUnique()
            .HasFilter("NOT est_supprime AND empreinte IS NOT NULL");
        builder.HasIndex(e => new { e.ProjetId, e.Criticite }, "ix_vulnerabilite_projet");
    }
}
