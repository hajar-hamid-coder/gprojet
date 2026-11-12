using Gprojet.Backend.Entities.Securite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Securite;

public sealed class MenaceConfiguration : ConfigurationEntiteAuditable<Menace>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Menace> builder)
    {
        builder.ToTable("menace", "securite", t =>
        {
            t.HasCheckConstraint("menace_categorie_stride_check",
                "categorie_stride IN ('USURPATION','ALTERATION','REPUDIATION','DIVULGATION','DENI_DE_SERVICE','ELEVATION_PRIVILEGES')");
            t.HasCheckConstraint("menace_probabilite_check", "probabilite BETWEEN 1 AND 5");
            t.HasCheckConstraint("menace_impact_check", "impact BETWEEN 1 AND 5");
            t.HasCheckConstraint("menace_statut_check", "statut IN ('IDENTIFIEE','ATTENUEE','ACCEPTEE','TRANSFEREE')");
        });

        builder.Property(e => e.Titre).HasMaxLength(250);
        builder.Property(e => e.CategorieStride).HasMaxLength(20);
        builder.Property(e => e.ElementCible).HasMaxLength(250);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'IDENTIFIEE'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Diagramme).WithMany().HasForeignKey(e => e.DiagrammeId).OnDelete(DeleteBehavior.SetNull);
        builder.HasOne(e => e.Ticket).WithMany().HasForeignKey(e => e.TicketId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_menace_numero").IsUnique();
        builder.HasIndex(e => e.DiagrammeId, "ix_menace_diagramme");
        builder.HasIndex(e => e.TicketId, "ix_menace_ticket");
    }
}
