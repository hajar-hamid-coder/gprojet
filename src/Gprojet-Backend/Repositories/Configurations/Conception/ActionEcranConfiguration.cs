using Gprojet.Backend.Entities.Conception;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Conception;

public sealed class ActionEcranConfiguration : ConfigurationEntiteAuditable<ActionEcran>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ActionEcran> builder)
    {
        builder.ToTable("action_ecran", "conception", t =>
            t.HasCheckConstraint("action_ecran_type_action_check", "type_action IN ('CREER','MODIFIER','SUPPRIMER','VALIDER','EXPORTER','NAVIGUER','AUTRE')"));

        builder.Property(e => e.Ordre).HasDefaultValueSql("0");
        builder.Property(e => e.Libelle).HasMaxLength(150);
        builder.Property(e => e.TypeAction).HasMaxLength(15);
        builder.Property(e => e.EndpointApi).HasMaxLength(300);
        builder.Property(e => e.Message).HasMaxLength(500);

        builder.HasOne(e => e.Ecran).WithMany(x => x.Actions).HasForeignKey(e => e.EcranId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.EcranCible).WithMany().HasForeignKey(e => e.EcranCibleId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.EcranId, e.Ordre }, "ix_action_ecran_ecran");
        builder.HasIndex(e => e.EcranCibleId, "ix_action_ecran_cible");
    }
}
