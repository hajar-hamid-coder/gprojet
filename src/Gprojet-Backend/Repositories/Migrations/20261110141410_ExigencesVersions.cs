using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class ExigencesVersions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_exigence_numero",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.AddColumn<bool>(
                name: "est_courante",
                schema: "exigences",
                table: "exigence",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "version",
                schema: "exigences",
                table: "exigence",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<Guid>(
                name: "version_precedente_id",
                schema: "exigences",
                table: "exigence",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "description_proposee",
                schema: "exigences",
                table: "demande_changement",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "titre_propose",
                schema: "exigences",
                table: "demande_changement",
                type: "character varying(250)",
                maxLength: 250,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_exigence_version_precedente",
                schema: "exigences",
                table: "exigence",
                column: "version_precedente_id");

            migrationBuilder.CreateIndex(
                name: "ux_exigence_courante",
                schema: "exigences",
                table: "exigence",
                columns: new[] { "projet_id", "numero" },
                unique: true,
                filter: "est_courante");

            migrationBuilder.CreateIndex(
                name: "ux_exigence_numero",
                schema: "exigences",
                table: "exigence",
                columns: new[] { "projet_id", "numero", "version" },
                unique: true);

            migrationBuilder.AddCheckConstraint(
                name: "exigence_version_check",
                schema: "exigences",
                table: "exigence",
                sql: "version >= 1");

            migrationBuilder.AddForeignKey(
                name: "exigence_version_precedente_id_fkey",
                schema: "exigences",
                table: "exigence",
                column: "version_precedente_id",
                principalSchema: "exigences",
                principalTable: "exigence",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "exigence_version_precedente_id_fkey",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropIndex(
                name: "ix_exigence_version_precedente",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropIndex(
                name: "ux_exigence_courante",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropIndex(
                name: "ux_exigence_numero",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropCheckConstraint(
                name: "exigence_version_check",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropColumn(
                name: "est_courante",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropColumn(
                name: "version",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropColumn(
                name: "version_precedente_id",
                schema: "exigences",
                table: "exigence");

            migrationBuilder.DropColumn(
                name: "description_proposee",
                schema: "exigences",
                table: "demande_changement");

            migrationBuilder.DropColumn(
                name: "titre_propose",
                schema: "exigences",
                table: "demande_changement");

            migrationBuilder.CreateIndex(
                name: "ux_exigence_numero",
                schema: "exigences",
                table: "exigence",
                columns: new[] { "projet_id", "numero" },
                unique: true);
        }
    }
}
