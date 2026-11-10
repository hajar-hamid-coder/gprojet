using Gprojet.Backend.Entities.Conception;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Conception;

public sealed class EcranConfiguration : ConfigurationEntiteAuditable<Ecran>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<Ecran> builder)
    {
        builder.ToTable("ecran", "conception", t =>
        {
            t.HasCheckConstraint("ecran_type_ecran_check", "type_ecran IN ('LISTE','DETAIL','FORMULAIRE','TABLEAU_DE_BORD','AUTRE')");
            t.HasCheckConstraint("ecran_statut_check", "statut IN ('BROUILLON','A_VALIDER','VALIDE')");
        });

        builder.Property(e => e.Nom).HasMaxLength(150);
        builder.Property(e => e.ModuleFonctionnel).HasMaxLength(100);
        builder.Property(e => e.ProfilsAutorises).HasMaxLength(500);
        builder.Property(e => e.TypeEcran).HasMaxLength(20).HasDefaultValueSql("'FORMULAIRE'");
        builder.Property(e => e.Statut).HasMaxLength(15).HasDefaultValueSql("'BROUILLON'");

        builder.HasOne(e => e.Projet).WithMany().HasForeignKey(e => e.ProjetId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Entite).WithMany().HasForeignKey(e => e.EntiteId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ProjetId, e.Numero }, "ux_ecran_numero").IsUnique();
        builder.HasIndex(e => e.EntiteId, "ix_ecran_entite");
    }
}
