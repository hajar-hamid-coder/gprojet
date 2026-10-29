using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations;

/// <summary>Seuils d'occupation du plan de charge (H-122) : données de référence ajoutées après la migration initiale (SQL pur, modèle EF inchangé).</summary>
[DbContext(typeof(GpDbContext))]
[Migration("20261029180000_SeuilsOccupation")]
public partial class SeuilsOccupation : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        INSERT INTO commun.parametre (cle, valeur, type_valeur, description)
        SELECT v.cle, v.valeur, 'ENTIER', v.description
        FROM (VALUES
          ('temps.seuil_sous_charge_pct', '50',  'Taux d''occupation sous lequel on est en sous-charge'),
          ('temps.seuil_surcharge_pct',   '100', 'Taux d''occupation au-dessus duquel on est en surcharge')
        ) AS v(cle, valeur, description)
        WHERE NOT EXISTS (SELECT 1 FROM commun.parametre p WHERE p.cle = v.cle);
        """);

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DELETE FROM commun.parametre WHERE cle IN ('temps.seuil_sous_charge_pct', 'temps.seuil_surcharge_pct');");
}
