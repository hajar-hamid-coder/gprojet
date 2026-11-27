using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class Automatisation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "regle_automatisation",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    est_active = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "true"),
                    declencheur = table.Column<string>(type: "character varying(25)", maxLength: 25, nullable: false),
                    si_statut_id = table.Column<Guid>(type: "uuid", nullable: true),
                    si_priorite = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    si_type_ticket_id = table.Column<Guid>(type: "uuid", nullable: true),
                    si_bloquant = table.Column<bool>(type: "boolean", nullable: true),
                    si_jours_inactif = table.Column<short>(type: "smallint", nullable: true),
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
                    table.PrimaryKey("regle_automatisation_pkey", x => x.id);
                    table.CheckConstraint("ck_regle_automatisation_inactif", "(declencheur = 'TICKET_INACTIF') = (si_jours_inactif IS NOT NULL)");
                    table.CheckConstraint("regle_automatisation_declencheur_check", "declencheur IN ('TICKET_CREE','TICKET_STATUT_MODIFIE','TICKET_INACTIF')");
                    table.CheckConstraint("regle_automatisation_si_jours_inactif_check", "si_jours_inactif BETWEEN 1 AND 365");
                    table.CheckConstraint("regle_automatisation_si_priorite_check", "si_priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')");
                    table.ForeignKey(
                        name: "regle_automatisation_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "regle_automatisation_si_statut_id_fkey",
                        column: x => x.si_statut_id,
                        principalSchema: "planif",
                        principalTable: "statut_workflow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "regle_automatisation_si_type_ticket_id_fkey",
                        column: x => x.si_type_ticket_id,
                        principalSchema: "planif",
                        principalTable: "type_ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "action_automatisation",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    regle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordre = table.Column<short>(type: "smallint", nullable: false),
                    type_action = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: true),
                    statut_id = table.Column<Guid>(type: "uuid", nullable: true),
                    destinataire = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: true),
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
                    table.PrimaryKey("action_automatisation_pkey", x => x.id);
                    table.CheckConstraint("action_automatisation_destinataire_check", "destinataire IN ('CHEF_PROJET','ASSIGNE','RAPPORTEUR')");
                    table.CheckConstraint("action_automatisation_ordre_check", "ordre >= 1");
                    table.CheckConstraint("action_automatisation_type_action_check", "type_action IN ('ASSIGNER','NOTIFIER','CHANGER_STATUT','ESCALADER')");
                    table.CheckConstraint("ck_action_automatisation_parametres", "(type_action = 'ASSIGNER') = (agent_id IS NOT NULL) AND (type_action = 'CHANGER_STATUT') = (statut_id IS NOT NULL) AND (type_action = 'NOTIFIER') = (destinataire IS NOT NULL)");
                    table.ForeignKey(
                        name: "action_automatisation_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "action_automatisation_regle_id_fkey",
                        column: x => x.regle_id,
                        principalSchema: "planif",
                        principalTable: "regle_automatisation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "action_automatisation_statut_id_fkey",
                        column: x => x.statut_id,
                        principalSchema: "planif",
                        principalTable: "statut_workflow",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "execution_automatisation",
                schema: "planif",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    regle_id = table.Column<Guid>(type: "uuid", nullable: false),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    date_execution = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    profondeur = table.Column<short>(type: "smallint", nullable: false),
                    resultat = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    detail = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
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
                    table.PrimaryKey("execution_automatisation_pkey", x => x.id);
                    table.CheckConstraint("execution_automatisation_profondeur_check", "profondeur >= 0");
                    table.CheckConstraint("execution_automatisation_resultat_check", "resultat IN ('SUCCES','ECHEC','BOUCLE')");
                    table.ForeignKey(
                        name: "execution_automatisation_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "execution_automatisation_regle_id_fkey",
                        column: x => x.regle_id,
                        principalSchema: "planif",
                        principalTable: "regle_automatisation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "execution_automatisation_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_action_automatisation_agent",
                schema: "planif",
                table: "action_automatisation",
                column: "agent_id");

            migrationBuilder.CreateIndex(
                name: "ix_action_automatisation_statut",
                schema: "planif",
                table: "action_automatisation",
                column: "statut_id");

            migrationBuilder.CreateIndex(
                name: "ux_action_automatisation_ordre",
                schema: "planif",
                table: "action_automatisation",
                columns: new[] { "regle_id", "ordre" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_execution_automatisation_projet",
                schema: "planif",
                table: "execution_automatisation",
                columns: new[] { "projet_id", "date_execution" });

            migrationBuilder.CreateIndex(
                name: "ix_execution_automatisation_regle",
                schema: "planif",
                table: "execution_automatisation",
                columns: new[] { "regle_id", "ticket_id" });

            migrationBuilder.CreateIndex(
                name: "ix_execution_automatisation_ticket",
                schema: "planif",
                table: "execution_automatisation",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ix_regle_automatisation_projet",
                schema: "planif",
                table: "regle_automatisation",
                column: "projet_id",
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_regle_automatisation_statut",
                schema: "planif",
                table: "regle_automatisation",
                column: "si_statut_id");

            migrationBuilder.CreateIndex(
                name: "ix_regle_automatisation_type",
                schema: "planif",
                table: "regle_automatisation",
                column: "si_type_ticket_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "action_automatisation",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "execution_automatisation",
                schema: "planif");

            migrationBuilder.DropTable(
                name: "regle_automatisation",
                schema: "planif");
        }
    }
}
