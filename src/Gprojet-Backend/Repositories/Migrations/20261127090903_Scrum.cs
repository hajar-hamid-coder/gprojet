using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Scrum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "sprint",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    objectif = table.Column<string>(type: "text", nullable: true),
                    date_debut = table.Column<DateOnly>(type: "date", nullable: false),
                    date_fin = table.Column<DateOnly>(type: "date", nullable: false),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'PLANIFIE'"),
                    points_engages = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
                    points_termines = table.Column<decimal>(type: "numeric(8,1)", precision: 8, scale: 1, nullable: true),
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
                    table.PrimaryKey("sprint_pkey", x => x.id);
                    table.CheckConstraint("ck_sprint_cloture", "statut <> 'TERMINE' OR (points_engages IS NOT NULL AND points_termines IS NOT NULL)");
                    table.CheckConstraint("ck_sprint_dates", "date_fin >= date_debut");
                    table.CheckConstraint("sprint_numero_check", "numero >= 1");
                    table.CheckConstraint("sprint_statut_check", "statut IN ('PLANIFIE','EN_COURS','TERMINE')");
                    table.ForeignKey(
                        name: "sprint_phase_id_fkey",
                        column: x => x.phase_id,
                        principalSchema: "planif",
                        principalTable: "phase",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "sprint_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "point_retrospective",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    sprint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    type_point = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    texte = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    auteur_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("point_retrospective_pkey", x => x.id);
                    table.CheckConstraint("point_retrospective_type_point_check", "type_point IN ('BIEN','A_AMELIORER','ACTION')");
                    table.ForeignKey(
                        name: "point_retrospective_auteur_id_fkey",
                        column: x => x.auteur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "point_retrospective_sprint_id_fkey",
                        column: x => x.sprint_id,
                        principalSchema: "planif",
                        principalTable: "sprint",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "point_retrospective_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "sprint_membre",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    sprint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    disponibilite_jh = table.Column<decimal>(type: "numeric(5,2)", precision: 5, scale: 2, nullable: false),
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
                    table.PrimaryKey("sprint_membre_pkey", x => x.id);
                    table.CheckConstraint("sprint_membre_disponibilite_jh_check", "disponibilite_jh >= 0");
                    table.ForeignKey(
                        name: "sprint_membre_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "sprint_membre_sprint_id_fkey",
                        column: x => x.sprint_id,
                        principalSchema: "planif",
                        principalTable: "sprint",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "sprint_ticket",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    sprint_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    points = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: true),
                    poker_revele = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    ajoute_le = table.Column<DateOnly>(type: "date", nullable: false),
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
                    table.PrimaryKey("sprint_ticket_pkey", x => x.id);
                    table.CheckConstraint("sprint_ticket_points_check", "points >= 0");
                    table.ForeignKey(
                        name: "sprint_ticket_sprint_id_fkey",
                        column: x => x.sprint_id,
                        principalSchema: "planif",
                        principalTable: "sprint",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "sprint_ticket_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vote_poker",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    sprint_ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    valeur = table.Column<decimal>(type: "numeric(5,1)", precision: 5, scale: 1, nullable: false),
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
                    table.PrimaryKey("vote_poker_pkey", x => x.id);
                    table.CheckConstraint("vote_poker_valeur_check", "valeur >= 0");
                    table.ForeignKey(
                        name: "vote_poker_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "vote_poker_sprint_ticket_id_fkey",
                        column: x => x.sprint_ticket_id,
                        principalSchema: "planif",
                        principalTable: "sprint_ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_point_retrospective_auteur",
                schema: "planif",
                table: "point_retrospective",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "ix_point_retrospective_sprint",
                schema: "planif",
                table: "point_retrospective",
                column: "sprint_id");

            migrationBuilder.CreateIndex(
                name: "ix_point_retrospective_ticket",
                schema: "planif",
                table: "point_retrospective",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ix_sprint_phase",
                schema: "planif",
                table: "sprint",
                column: "phase_id");

            migrationBuilder.CreateIndex(
                name: "ux_sprint_numero",
                schema: "planif",
                table: "sprint",
                columns: new[] { "projet_id", "numero" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_sprint_membre_agent",
                schema: "planif",
                table: "sprint_membre",
                column: "agent_id");

            migrationBuilder.CreateIndex(
                name: "ux_sprint_membre",
                schema: "planif",
                table: "sprint_membre",
                columns: new[] { "sprint_id", "agent_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_sprint_ticket_ticket",
                schema: "planif",
                table: "sprint_ticket",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ux_sprint_ticket",
                schema: "planif",
                table: "sprint_ticket",
                columns: new[] { "sprint_id", "ticket_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_vote_poker_agent",
                schema: "planif",
                table: "vote_poker",
                column: "agent_id");

            migrationBuilder.CreateIndex(
                name: "ux_vote_poker",
                schema: "planif",
                table: "vote_poker",
                columns: new[] { "sprint_ticket_id", "agent_id" },
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "point_retrospective",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "sprint_membre",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "vote_poker",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "sprint_ticket",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "sprint",
                schema: "planif");
        }
    }
}
