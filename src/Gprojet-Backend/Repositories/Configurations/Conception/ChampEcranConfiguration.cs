using Gprojet.Backend.Entities.Conception;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Gprojet.Backend.Repositories.Configurations.Conception;

public sealed class ChampEcranConfiguration : ConfigurationEntiteAuditable<ChampEcran>
{
    protected override void ConfigurerEntite(EntityTypeBuilder<ChampEcran> builder)
    {
        builder.ToTable("champ_ecran", "conception", t =>
            t.HasCheckConstraint("champ_ecran_type_champ_check", "type_champ IN ('TEXTE','ZONE_TEXTE','NOMBRE','DATE','LISTE','CASE_A_COCHER','FICHIER')"));

        builder.Property(e => e.Ordre).HasDefaultValueSql("0");
        builder.Property(e => e.Libelle).HasMaxLength(150);
        builder.Property(e => e.NomTechnique).HasMaxLength(100);
        builder.Property(e => e.TypeChamp).HasMaxLength(15).HasDefaultValueSql("'TEXTE'");
        builder.Property(e => e.EstObligatoire).HasDefaultValueSql("false");
        builder.Property(e => e.RegleValidation).HasMaxLength(500);
        builder.Property(e => e.Source).HasMaxLength(200);

        builder.HasOne(e => e.Ecran).WithMany(x => x.Champs).HasForeignKey(e => e.EcranId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne(e => e.Attribut).WithMany().HasForeignKey(e => e.AttributId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.EcranId, e.NomTechnique }, "ux_champ_ecran_nom").IsUnique().HasFilter("NOT est_supprime");
        builder.HasIndex(e => e.AttributId, "ix_champ_ecran_attribut");
    }
}
