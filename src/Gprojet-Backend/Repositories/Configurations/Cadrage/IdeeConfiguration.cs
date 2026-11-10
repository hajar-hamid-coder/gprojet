using Gprojet.Backend.Entities.Cadrage;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Cadrage;

public sealed class IdeeConfiguration : ConfigurationEntiteAuditable<Idee>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Idee> builder)
    {
        builder.ToTable("idee", "cadrage", t =>
        {
            t.HasCheckConstraint("idee_statut_check", "statut IN ('PROPOSEE','RETENUE','ECARTEE','CONVERTIE')");
            t.HasCheckConstraint("idee_valeur_check", "valeur BETWEEN 1 AND 5");
            t.HasCheckConstraint("idee_effort_check", "effort BETWEEN 1 AND 5");
        });

        builder.Property(e => e.Titre).HasMaxLength(200);
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'PROPOSEE'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Auteur).WithMany().HasForeignKey(e => e.AuteurId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_idee_numero").IsUnique();
        builder.HasIndex(e => e.AuteurId, "ix_idee_auteur");
    }
}
