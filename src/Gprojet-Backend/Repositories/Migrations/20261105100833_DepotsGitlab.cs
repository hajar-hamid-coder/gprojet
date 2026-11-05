using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class DepotsGitlab : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "depot_gitlab",
                schema: "projet",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_depot = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    groupe_gitlab_id = table.Column<long>(type: "bigint", nullable: false),
                    depot_gitlab_id = table.Column<long>(type: "bigint", nullable: false),
                    chemin = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    url_web = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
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
                    table.PrimaryKey("depot_gitlab_pkey", x => x.id);
                    table.CheckConstraint("depot_gitlab_type_depot_check", "type_depot IN ('BACKEND','FRONTEND','INFRA')");
                    table.ForeignKey(
                        name: "depot_gitlab_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ux_depot_gitlab_type",
                schema: "projet",
                table: "depot_gitlab",
                columns: new[] { "projet_id", "type_depot" },
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "depot_gitlab",
                schema: "projet");
        }
    }
}
