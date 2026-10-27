using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations;

/// <summary>Schéma « quartz » du planificateur de tâches (H-087) : SQL pur, hors modèle EF et hors schéma métier de référence.</summary>
[DbContext(typeof(GpDbContext))]
[Migration("20261027090000_SchemaQuartz")]
public partial class SchemaQuartz : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        using var flux = typeof(SchemaQuartz).Assembly.GetManifestResourceStream("Migrations.Sql.20261027090000_SchemaQuartz.sql")
                         ?? throw new InvalidOperationException("Ressource embarquée introuvable : Migrations.Sql.20261027090000_SchemaQuartz.sql");
        using var lecteur = new StreamReader(flux);
        migrationBuilder.Sql(lecteur.ReadToEnd());
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("DROP SCHEMA quartz CASCADE;");
}
