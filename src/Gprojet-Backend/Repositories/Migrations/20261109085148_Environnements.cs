using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Environnements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "deploiement");

            migrationBuilder.CreateTable(
                name: "environnement",
                schema: "deploiement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_environnement = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    nom = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    serveurs = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    responsable_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("environnement_pkey", x => x.id);
                    table.CheckConstraint("environnement_type_environnement_check", "type_environnement IN ('DEV','RECETTE','PREPROD','PROD')");
                    table.ForeignKey(
                        name: "environnement_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "environnement_responsable_id_fkey",
                        column: x => x.responsable_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "execution_deploiement",
                schema: "deploiement",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    environnement_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    statut = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'PLANIFIE'"),
                    debut_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fin_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    deploye_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    commentaire = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("execution_deploiement_pkey", x => x.id);
                    table.CheckConstraint("ck_execution_deploiement_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
                    table.CheckConstraint("execution_deploiement_statut_check", "statut IN ('PLANIFIE','EN_COURS','REUSSI','ECHEC','ANNULE')");
                    table.ForeignKey(
                        name: "execution_deploiement_deploye_par_id_fkey",
                        column: x => x.deploye_par_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "execution_deploiement_environnement_id_fkey",
                        column: x => x.environnement_id,
                        principalSchema: "deploiement",
                        principalTable: "environnement",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_environnement_responsable",
                schema: "deploiement",
                table: "environnement",
                column: "responsable_id");

            migrationBuilder.CreateIndex(
                name: "ux_environnement_type",
                schema: "deploiement",
                table: "environnement",
                columns: new[] { "projet_id", "type_environnement" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_execution_deploiement_deploye_par",
                schema: "deploiement",
                table: "execution_deploiement",
                column: "deploye_par_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_deploiement_environnement",
                schema: "deploiement",
                table: "execution_deploiement",
                columns: new[] { "environnement_id", "debut_le" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "execution_deploiement",
                schema: "deploiement");

            migrationBuilder.DropTable(
                name: "environnement",
                schema: "deploiement");
        }
    }
}
