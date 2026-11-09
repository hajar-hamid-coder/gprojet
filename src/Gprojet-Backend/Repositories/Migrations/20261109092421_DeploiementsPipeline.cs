using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class DeploiementsPipeline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "pipeline_id",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "character varying(30)",
                maxLength: 30,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "pipeline_url",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tickets_inclus",
                schema: "deploiement",
                table: "execution_deploiement",
                type: "text",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "pipeline_id",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropColumn(
                name: "pipeline_url",
                schema: "deploiement",
                table: "execution_deploiement");

            migrationBuilder.DropColumn(
                name: "tickets_inclus",
                schema: "deploiement",
                table: "execution_deploiement");
        }
    }
}
