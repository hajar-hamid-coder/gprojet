using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class RechercheGlobale : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "ix_ticket_recherche",
                schema: "planif",
                table: "ticket",
                columns: new[] { "numero", "titre", "description" })
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:TsVectorConfig", "french");

            migrationBuilder.CreateIndex(
                name: "ix_tache_recherche",
                schema: "planif",
                table: "tache",
                columns: new[] { "code_wbs", "titre", "description" })
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:TsVectorConfig", "french");

            migrationBuilder.CreateIndex(
                name: "ix_projet_recherche",
                schema: "projet",
                table: "projet",
                columns: new[] { "code", "intitule", "description" })
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:TsVectorConfig", "french");

            migrationBuilder.CreateIndex(
                name: "ix_agent_recherche",
                schema: "org",
                table: "agent",
                columns: new[] { "matricule", "nom", "prenom" })
                .Annotation("Npgsql:IndexMethod", "gin")
                .Annotation("Npgsql:TsVectorConfig", "french");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_ticket_recherche",
                schema: "planif",
                table: "ticket");

            migrationBuilder.DropIndex(
                name: "ix_tache_recherche",
                schema: "planif",
                table: "tache");

            migrationBuilder.DropIndex(
                name: "ix_projet_recherche",
                schema: "projet",
                table: "projet");

            migrationBuilder.DropIndex(
                name: "ix_agent_recherche",
                schema: "org",
                table: "agent");
        }
    }
}
