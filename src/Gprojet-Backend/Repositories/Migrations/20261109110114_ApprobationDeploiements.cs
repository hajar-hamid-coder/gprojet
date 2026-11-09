using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class ApprobationDeploiements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "approuve_le",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "approuve_par_id",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "est_rollback",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "ix_execution_deploiement_approuve_par",
                schema: "deploiement",
                table: "execution_deploiement",
                column: "approuve_par_id");

            migrationBuilder.AddForeignKey(
                name: "execution_deploiement_approuve_par_id_fkey",
                schema: "deploiement",
                table: "execution_deploiement",
                column: "approuve_par_id",
                principalSchema: "org",
                principalTable: "agent",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "execution_deploiement_approuve_par_id_fkey",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropIndex(
                name: "ix_execution_deploiement_approuve_par",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropColumn(
                name: "approuve_le",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropColumn(
                name: "approuve_par_id",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropColumn(
                name: "est_rollback",
                schema: "deploiement",
                table: "execution_deploiement");
        }
    }
}
