using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class VuesEnregistrees : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "vue_enregistree",
                schema: "commun",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    cible = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    requete = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    partage_entite_id = table.Column<Guid>(type: "uuid", nullable: true),
                    cree_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    cree_par = table.Column<Guid>(type: "uuid", nullable: true),
                    modifie_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    modifie_par = table.Column<Guid>(type: "uuid", nullable: true),
                    est_supprime = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    supprime_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    supprime_par = table.Column<Guid>(type: "uuid", nullable: true),
                    xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("vue_enregistree_pkey", x => x.id);
                    table.CheckConstraint("vue_enregistree_cible_check", "cible IN ('PROJET','TACHE','TICKET')");
                    table.ForeignKey(
                        name: "vue_enregistree_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "vue_enregistree_partage_entite_id_fkey",
                        column: x => x.partage_entite_id,
                        principalSchema: "org",
                        principalTable: "entite_organisationnelle",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_vue_enregistree_partage",
                schema: "commun",
                table: "vue_enregistree",
                column: "partage_entite_id",
                filter: "NOT est_supprime AND partage_entite_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_vue_enregistree_nom",
                schema: "commun",
                table: "vue_enregistree",
                columns: new[] { "agent_id", "cible", "nom" },
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "vue_enregistree",
                schema: "commun");
        }
    }
}
