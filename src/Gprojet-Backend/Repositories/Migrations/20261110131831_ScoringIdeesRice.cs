using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class ScoringIdeesRice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "confiance",
                schema: "cadrage",
                table: "idee",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "impact",
                schema: "cadrage",
                table: "idee",
                type: "numeric(3,2)",
                precision: 3,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "reach",
                schema: "cadrage",
                table: "idee",
                type: "integer",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "idee_confiance_check",
                schema: "cadrage",
                table: "idee",
                sql: "confiance BETWEEN 0 AND 1");

            migrationBuilder.AddCheckConstraint(
                name: "idee_impact_check",
                schema: "cadrage",
                table: "idee",
                sql: "impact IN (0.25, 0.5, 1, 2, 3)");

            migrationBuilder.AddCheckConstraint(
                name: "idee_reach_check",
                schema: "cadrage",
                table: "idee",
                sql: "reach >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "idee_confiance_check",
                schema: "cadrage",
                table: "idee");

            migrationBuilder.DropCheckConstraint(
                name: "idee_impact_check",
                schema: "cadrage",
                table: "idee");

            migrationBuilder.DropCheckConstraint(
                name: "idee_reach_check",
                schema: "cadrage",
                table: "idee");

            migrationBuilder.DropColumn(
                name: "confiance",
                schema: "cadrage",
                table: "idee");

            migrationBuilder.DropColumn(
                name: "impact",
                schema: "cadrage",
                table: "idee");

            migrationBuilder.DropColumn(
                name: "reach",
                schema: "cadrage",
                table: "idee");
        }
    }
}
