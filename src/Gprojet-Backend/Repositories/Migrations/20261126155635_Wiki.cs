using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Wiki : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "wiki");

            migrationBuilder.CreateTable(
                name: "page_wiki",
                schema: "wiki",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    parent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contenu = table.Column<string>(type: "text", nullable: false, defaultValueSql: "''"),
                    ordre = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "0"),
                    numero_version = table.Column<int>(type: "integer", nullable: false, defaultValueSql: "1"),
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
                    table.PrimaryKey("page_wiki_pkey", x => x.id);
                    table.CheckConstraint("page_wiki_numero_version_check", "numero_version >= 1");
                    table.ForeignKey(
                        name: "page_wiki_parent_id_fkey",
                        column: x => x.parent_id,
                        principalSchema: "wiki",
                        principalTable: "page_wiki",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "page_wiki_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "version_page_wiki",
                schema: "wiki",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    page_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contenu = table.Column<string>(type: "text", nullable: false),
                    commentaire = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    auteur_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("version_page_wiki_pkey", x => x.id);
                    table.CheckConstraint("version_page_wiki_numero_check", "numero >= 1");
                    table.ForeignKey(
                        name: "version_page_wiki_auteur_id_fkey",
                        column: x => x.auteur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "version_page_wiki_page_id_fkey",
                        column: x => x.page_id,
                        principalSchema: "wiki",
                        principalTable: "page_wiki",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_page_wiki_parent",
                schema: "wiki",
                table: "page_wiki",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_page_wiki_projet",
                schema: "wiki",
                table: "page_wiki",
                columns: new[] { "projet_id", "parent_id", "ordre" });

            migrationBuilder.CreateIndex(
                name: "ix_version_page_wiki_auteur",
                schema: "wiki",
                table: "version_page_wiki",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "ux_version_page_wiki_numero",
                schema: "wiki",
                table: "version_page_wiki",
                columns: new[] { "page_id", "numero" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "version_page_wiki",
                schema: "wiki");

            migrationBuilder.DropTable(
                name: "page_wiki",
                schema: "wiki");
        }
    }
}
