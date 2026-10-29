using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Chronometre : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "chronometre",
                schema: "temps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tache_id = table.Column<Guid>(type: "uuid", nullable: false),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    categorie_id = table.Column<Guid>(type: "uuid", nullable: false),
                    debut = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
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
                    table.PrimaryKey("chronometre_pkey", x => x.id);
                    table.ForeignKey(
                        name: "chronometre_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chronometre_categorie_id_fkey",
                        column: x => x.categorie_id,
                        principalSchema: "temps",
                        principalTable: "categorie_activite",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chronometre_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chronometre_tache_id_fkey",
                        column: x => x.tache_id,
                        principalSchema: "planif",
                        principalTable: "tache",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "chronometre_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_chronometre_categorie",
                schema: "temps",
                table: "chronometre",
                column: "categorie_id");

            migrationBuilder.CreateIndex(
                name: "ix_chronometre_projet",
                schema: "temps",
                table: "chronometre",
                column: "projet_id");

            migrationBuilder.CreateIndex(
                name: "ix_chronometre_tache",
                schema: "temps",
                table: "chronometre",
                column: "tache_id");

            migrationBuilder.CreateIndex(
                name: "ix_chronometre_ticket",
                schema: "temps",
                table: "chronometre",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ux_chronometre_agent",
                schema: "temps",
                table: "chronometre",
                column: "agent_id",
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "chronometre",
                schema: "temps");
        }
    }
}
