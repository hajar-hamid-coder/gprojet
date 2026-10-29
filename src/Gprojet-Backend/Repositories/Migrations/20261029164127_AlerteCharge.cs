using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class AlerteCharge : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "alerte_charge",
                schema: "temps",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_element = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    element_id = table.Column<Guid>(type: "uuid", nullable: false),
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
                    table.PrimaryKey("alerte_charge_pkey", x => x.id);
                    table.CheckConstraint("alerte_charge_type_element_check", "type_element IN ('PROJET','PHASE','TACHE')");
                    table.ForeignKey(
                        name: "alerte_charge_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_alerte_charge_projet",
                schema: "temps",
                table: "alerte_charge",
                column: "projet_id");

            migrationBuilder.CreateIndex(
                name: "ux_alerte_charge_element",
                schema: "temps",
                table: "alerte_charge",
                columns: new[] { "type_element", "element_id" },
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "alerte_charge",
                schema: "temps");
        }
    }
}
