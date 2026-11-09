using Gprojet.Backend.Entities.Deploiement;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Deploiement;

public sealed class EnvironnementConfiguration : ConfigurationEntiteAuditable<Environnement>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Environnement> builder)
    {
        builder.ToTable("environnement", "deploiement", t =>
            t.HasCheckConstraint("environnement_type_environnement_check", "type_environnement IN ('DEV','RECETTE','PREPROD','PROD')"));

        builder.Property(e => e.TypeEnvironnement).HasMaxLength(10);
        builder.Property(e => e.Nom).HasMaxLength(100);
        builder.Property(e => e.Url).HasMaxLength(500);
        builder.Property(e => e.Serveurs).HasMaxLength(1000);

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Responsable).WithMany().HasForeignKey(e => e.ResponsableId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.TypeEnvironnement }, "ux_environnement_type").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.ResponsableId, "ix_environnement_responsable");
    }
}
