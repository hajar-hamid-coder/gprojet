using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class CadrageExigencesEcrans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "conception");

            migrationBuilder.EnsureSchema(
                name: "exigences");

            migrationBuilder.EnsureSchema(
                name: "cadrage");

            migrationBuilder.CreateTable(
                name: "ecran",
                schema: "conception",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    nom = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    module_fonctionnel = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    description = table.Column<string>(type: "text", nullable: true),
                    profils_autorises = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    type_ecran = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'FORMULAIRE'"),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'BROUILLON'"),
                    entite_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("ecran_pkey", x => x.id);
                    table.CheckConstraint("ecran_statut_check", "statut IN ('BROUILLON','A_VALIDER','VALIDE')");
                    table.CheckConstraint("ecran_type_ecran_check", "type_ecran IN ('LISTE','DETAIL','FORMULAIRE','TABLEAU_DE_BORD','AUTRE')");
                    table.ForeignKey(
                        name: "ecran_entite_id_fkey",
                        column: x => x.entite_id,
                        principalSchema: "modelisation",
                        principalTable: "entite",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "ecran_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "idee",
                schema: "cadrage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    contexte = table.Column<string>(type: "text", nullable: true),
                    problematique = table.Column<string>(type: "text", nullable: true),
                    objectifs = table.Column<string>(type: "text", nullable: true),
                    beneficiaires = table.Column<string>(type: "text", nullable: true),
                    contraintes_reglementaires = table.Column<string>(type: "text", nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'PROPOSEE'"),
                    valeur = table.Column<short>(type: "smallint", nullable: true),
                    effort = table.Column<short>(type: "smallint", nullable: true),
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
                    table.PrimaryKey("idee_pkey", x => x.id);
                    table.CheckConstraint("idee_effort_check", "effort BETWEEN 1 AND 5");
                    table.CheckConstraint("idee_statut_check", "statut IN ('PROPOSEE','RETENUE','ECARTEE','CONVERTIE')");
                    table.CheckConstraint("idee_valeur_check", "valeur BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "idee_auteur_id_fkey",
                        column: x => x.auteur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "idee_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "regle_gestion",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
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
                    table.PrimaryKey("regle_gestion_pkey", x => x.id);
                    table.ForeignKey(
                        name: "regle_gestion_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "session_atelier",
                schema: "cadrage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    type_atelier = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValueSql: "'LIBRE'"),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'PLANIFIEE'"),
                    animateur_id = table.Column<Guid>(type: "uuid", nullable: true),
                    debut_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fin_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    duree_minuteur_min = table.Column<short>(type: "smallint", nullable: true),
                    est_anonyme = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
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
                    table.PrimaryKey("session_atelier_pkey", x => x.id);
                    table.CheckConstraint("ck_session_atelier_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
                    table.CheckConstraint("session_atelier_duree_minuteur_min_check", "duree_minuteur_min > 0");
                    table.CheckConstraint("session_atelier_statut_check", "statut IN ('PLANIFIEE','EN_COURS','TERMINEE')");
                    table.CheckConstraint("session_atelier_type_atelier_check", "type_atelier IN ('LIBRE','SWOT','CINQ_POURQUOI','PERSONA','EMPATHY_MAP','LEAN_CANVAS','MOSCOW','PARTIES_PRENANTES')");
                    table.ForeignKey(
                        name: "session_atelier_animateur_id_fkey",
                        column: x => x.animateur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "session_atelier_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "terme_glossaire",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    terme = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    definition = table.Column<string>(type: "text", nullable: false),
                    synonymes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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
                    table.PrimaryKey("terme_glossaire_pkey", x => x.id);
                    table.ForeignKey(
                        name: "terme_glossaire_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "action_ecran",
                schema: "conception",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    ecran_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordre = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    type_action = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    endpoint_api = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    message = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ecran_cible_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("action_ecran_pkey", x => x.id);
                    table.CheckConstraint("action_ecran_type_action_check", "type_action IN ('CREER','MODIFIER','SUPPRIMER','VALIDER','EXPORTER','NAVIGUER','AUTRE')");
                    table.ForeignKey(
                        name: "action_ecran_ecran_cible_id_fkey",
                        column: x => x.ecran_cible_id,
                        principalSchema: "conception",
                        principalTable: "ecran",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "action_ecran_ecran_id_fkey",
                        column: x => x.ecran_id,
                        principalSchema: "conception",
                        principalTable: "ecran",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "champ_ecran",
                schema: "conception",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    ecran_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordre = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    libelle = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    nom_technique = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    type_champ = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'TEXTE'"),
                    est_obligatoire = table.Column<bool>(type: "boolean", nullable: false, defaultValueSql: "false"),
                    regle_validation = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    attribut_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("champ_ecran_pkey", x => x.id);
                    table.CheckConstraint("champ_ecran_type_champ_check", "type_champ IN ('TEXTE','ZONE_TEXTE','NOMBRE','DATE','LISTE','CASE_A_COCHER','FICHIER')");
                    table.ForeignKey(
                        name: "champ_ecran_attribut_id_fkey",
                        column: x => x.attribut_id,
                        principalSchema: "modelisation",
                        principalTable: "attribut",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "champ_ecran_ecran_id_fkey",
                        column: x => x.ecran_id,
                        principalSchema: "conception",
                        principalTable: "ecran",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "post_it",
                schema: "cadrage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    session_id = table.Column<Guid>(type: "uuid", nullable: false),
                    auteur_id = table.Column<Guid>(type: "uuid", nullable: true),
                    libelle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    groupe = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    position_x = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, defaultValueSql: "0"),
                    position_y = table.Column<decimal>(type: "numeric(10,2)", precision: 10, scale: 2, nullable: false, defaultValueSql: "0"),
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
                    table.PrimaryKey("post_it_pkey", x => x.id);
                    table.ForeignKey(
                        name: "post_it_auteur_id_fkey",
                        column: x => x.auteur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "post_it_session_id_fkey",
                        column: x => x.session_id,
                        principalSchema: "cadrage",
                        principalTable: "session_atelier",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "exigence",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    type_exigence = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    titre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    priorite = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'SHOULD'"),
                    source = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'BROUILLON'"),
                    idee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    post_it_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valide_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    valide_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("exigence_pkey", x => x.id);
                    table.CheckConstraint("exigence_priorite_check", "priorite IN ('MUST','SHOULD','COULD','WONT')");
                    table.CheckConstraint("exigence_statut_check", "statut IN ('BROUILLON','A_VALIDER','VALIDEE','REJETEE','OBSOLETE')");
                    table.CheckConstraint("exigence_type_exigence_check", "type_exigence IN ('FONCTIONNELLE','NON_FONCTIONNELLE')");
                    table.ForeignKey(
                        name: "exigence_idee_id_fkey",
                        column: x => x.idee_id,
                        principalSchema: "cadrage",
                        principalTable: "idee",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "exigence_post_it_id_fkey",
                        column: x => x.post_it_id,
                        principalSchema: "cadrage",
                        principalTable: "post_it",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "exigence_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "exigence_valide_par_id_fkey",
                        column: x => x.valide_par_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "vote",
                schema: "cadrage",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    agent_id = table.Column<Guid>(type: "uuid", nullable: false),
                    post_it_id = table.Column<Guid>(type: "uuid", nullable: true),
                    idee_id = table.Column<Guid>(type: "uuid", nullable: true),
                    poids = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "1"),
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
                    table.PrimaryKey("vote_pkey", x => x.id);
                    table.CheckConstraint("ck_vote_cible", "num_nonnulls(post_it_id, idee_id) = 1");
                    table.CheckConstraint("vote_poids_check", "poids BETWEEN 1 AND 10");
                    table.ForeignKey(
                        name: "vote_agent_id_fkey",
                        column: x => x.agent_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "vote_idee_id_fkey",
                        column: x => x.idee_id,
                        principalSchema: "cadrage",
                        principalTable: "idee",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "vote_post_it_id_fkey",
                        column: x => x.post_it_id,
                        principalSchema: "cadrage",
                        principalTable: "post_it",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "demande_changement",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "text", nullable: false),
                    exigence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    demandeur_id = table.Column<Guid>(type: "uuid", nullable: false),
                    analyse_impact = table.Column<string>(type: "text", nullable: true),
                    impact_charge_jh = table.Column<decimal>(type: "numeric(8,2)", precision: 8, scale: 2, nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'SOUMISE'"),
                    decideur_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decide_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    motif_decision = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("demande_changement_pkey", x => x.id);
                    table.CheckConstraint("ck_demande_changement_motif", "statut <> 'REJETEE' OR motif_decision IS NOT NULL");
                    table.CheckConstraint("demande_changement_impact_charge_jh_check", "impact_charge_jh >= 0");
                    table.CheckConstraint("demande_changement_statut_check", "statut IN ('SOUMISE','EN_ANALYSE','ACCEPTEE','REJETEE','REALISEE')");
                    table.ForeignKey(
                        name: "demande_changement_decideur_id_fkey",
                        column: x => x.decideur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "demande_changement_demandeur_id_fkey",
                        column: x => x.demandeur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "demande_changement_exigence_id_fkey",
                        column: x => x.exigence_id,
                        principalSchema: "exigences",
                        principalTable: "exigence",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "demande_changement_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "lien_tracabilite",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    exigence_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ecran_id = table.Column<Guid>(type: "uuid", nullable: true),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: true),
                    entite_id = table.Column<Guid>(type: "uuid", nullable: true),
                    regle_gestion_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("lien_tracabilite_pkey", x => x.id);
                    table.CheckConstraint("ck_lien_tracabilite_cible", "num_nonnulls(ecran_id, ticket_id, entite_id, regle_gestion_id) = 1");
                    table.ForeignKey(
                        name: "lien_tracabilite_ecran_id_fkey",
                        column: x => x.ecran_id,
                        principalSchema: "conception",
                        principalTable: "ecran",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "lien_tracabilite_entite_id_fkey",
                        column: x => x.entite_id,
                        principalSchema: "modelisation",
                        principalTable: "entite",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "lien_tracabilite_exigence_id_fkey",
                        column: x => x.exigence_id,
                        principalSchema: "exigences",
                        principalTable: "exigence",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "lien_tracabilite_regle_gestion_id_fkey",
                        column: x => x.regle_gestion_id,
                        principalSchema: "exigences",
                        principalTable: "regle_gestion",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "lien_tracabilite_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "user_story",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    exigence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    en_tant_que = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    je_veux = table.Column<string>(type: "text", nullable: false),
                    afin_de = table.Column<string>(type: "text", nullable: true),
                    priorite = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'SHOULD'"),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'BROUILLON'"),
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
                    table.PrimaryKey("user_story_pkey", x => x.id);
                    table.CheckConstraint("user_story_priorite_check", "priorite IN ('MUST','SHOULD','COULD','WONT')");
                    table.CheckConstraint("user_story_statut_check", "statut IN ('BROUILLON','PRETE','REALISEE','ABANDONNEE')");
                    table.ForeignKey(
                        name: "user_story_exigence_id_fkey",
                        column: x => x.exigence_id,
                        principalSchema: "exigences",
                        principalTable: "exigence",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "user_story_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "user_story_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "critere_acceptation",
                schema: "exigences",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    user_story_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordre = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    etant_donne = table.Column<string>(type: "text", nullable: false),
                    quand = table.Column<string>(type: "text", nullable: false),
                    alors = table.Column<string>(type: "text", nullable: false),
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
                    table.PrimaryKey("critere_acceptation_pkey", x => x.id);
                    table.ForeignKey(
                        name: "critere_acceptation_user_story_id_fkey",
                        column: x => x.user_story_id,
                        principalSchema: "exigences",
                        principalTable: "user_story",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_action_ecran_cible",
                schema: "conception",
                table: "action_ecran",
                column: "ecran_cible_id");

            migrationBuilder.CreateIndex(
                name: "ix_action_ecran_ecran",
                schema: "conception",
                table: "action_ecran",
                columns: new[] { "ecran_id", "ordre" });

            migrationBuilder.CreateIndex(
                name: "ix_champ_ecran_attribut",
                schema: "conception",
                table: "champ_ecran",
                column: "attribut_id");

            migrationBuilder.CreateIndex(
                name: "ux_champ_ecran_nom",
                schema: "conception",
                table: "champ_ecran",
                columns: new[] { "ecran_id", "nom_technique" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_critere_acceptation_user_story",
                schema: "exigences",
                table: "critere_acceptation",
                columns: new[] { "user_story_id", "ordre" });

            migrationBuilder.CreateIndex(
                name: "ix_demande_changement_decideur",
                schema: "exigences",
                table: "demande_changement",
                column: "decideur_id");

            migrationBuilder.CreateIndex(
                name: "ix_demande_changement_demandeur",
                schema: "exigences",
                table: "demande_changement",
                column: "demandeur_id");

            migrationBuilder.CreateIndex(
                name: "ix_demande_changement_exigence",
                schema: "exigences",
                table: "demande_changement",
                column: "exigence_id");

            migrationBuilder.CreateIndex(
                name: "ux_demande_changement_numero",
                schema: "exigences",
                table: "demande_changement",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_ecran_entite",
                schema: "conception",
                table: "ecran",
                column: "entite_id");

            migrationBuilder.CreateIndex(
                name: "ux_ecran_numero",
                schema: "conception",
                table: "ecran",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_exigence_idee",
                schema: "exigences",
                table: "exigence",
                column: "idee_id");

            migrationBuilder.CreateIndex(
                name: "ix_exigence_post_it",
                schema: "exigences",
                table: "exigence",
                column: "post_it_id");

            migrationBuilder.CreateIndex(
                name: "ix_exigence_valide_par",
                schema: "exigences",
                table: "exigence",
                column: "valide_par_id");

            migrationBuilder.CreateIndex(
                name: "ux_exigence_numero",
                schema: "exigences",
                table: "exigence",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_idee_auteur",
                schema: "cadrage",
                table: "idee",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "ux_idee_numero",
                schema: "cadrage",
                table: "idee",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_lien_tracabilite_ecran",
                schema: "exigences",
                table: "lien_tracabilite",
                column: "ecran_id");

            migrationBuilder.CreateIndex(
                name: "ix_lien_tracabilite_entite",
                schema: "exigences",
                table: "lien_tracabilite",
                column: "entite_id");

            migrationBuilder.CreateIndex(
                name: "ix_lien_tracabilite_regle",
                schema: "exigences",
                table: "lien_tracabilite",
                column: "regle_gestion_id");

            migrationBuilder.CreateIndex(
                name: "ix_lien_tracabilite_ticket",
                schema: "exigences",
                table: "lien_tracabilite",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ux_lien_tracabilite_ecran",
                schema: "exigences",
                table: "lien_tracabilite",
                columns: new[] { "exigence_id", "ecran_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ux_lien_tracabilite_entite",
                schema: "exigences",
                table: "lien_tracabilite",
                columns: new[] { "exigence_id", "entite_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ux_lien_tracabilite_regle",
                schema: "exigences",
                table: "lien_tracabilite",
                columns: new[] { "exigence_id", "regle_gestion_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ux_lien_tracabilite_ticket",
                schema: "exigences",
                table: "lien_tracabilite",
                columns: new[] { "exigence_id", "ticket_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_post_it_auteur",
                schema: "cadrage",
                table: "post_it",
                column: "auteur_id");

            migrationBuilder.CreateIndex(
                name: "ix_post_it_session",
                schema: "cadrage",
                table: "post_it",
                column: "session_id");

            migrationBuilder.CreateIndex(
                name: "ux_regle_gestion_numero",
                schema: "exigences",
                table: "regle_gestion",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_session_atelier_animateur",
                schema: "cadrage",
                table: "session_atelier",
                column: "animateur_id");

            migrationBuilder.CreateIndex(
                name: "ix_session_atelier_projet",
                schema: "cadrage",
                table: "session_atelier",
                column: "projet_id");

            migrationBuilder.CreateIndex(
                name: "ux_terme_glossaire",
                schema: "exigences",
                table: "terme_glossaire",
                columns: new[] { "projet_id", "terme" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_user_story_exigence",
                schema: "exigences",
                table: "user_story",
                column: "exigence_id");

            migrationBuilder.CreateIndex(
                name: "ix_user_story_ticket",
                schema: "exigences",
                table: "user_story",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ux_user_story_numero",
                schema: "exigences",
                table: "user_story",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_vote_idee",
                schema: "cadrage",
                table: "vote",
                column: "idee_id");

            migrationBuilder.CreateIndex(
                name: "ix_vote_post_it",
                schema: "cadrage",
                table: "vote",
                column: "post_it_id");

            migrationBuilder.CreateIndex(
                name: "ux_vote_idee",
                schema: "cadrage",
                table: "vote",
                columns: new[] { "agent_id", "idee_id" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ux_vote_post_it",
                schema: "cadrage",
                table: "vote",
                columns: new[] { "agent_id", "post_it_id" },
                unique: true,
                filter: "NOT est_supprime");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "action_ecran",
                schema: "conception");

            migrationBuilder.DropTable(
                name: "champ_ecran",
                schema: "conception");

            migrationBuilder.DropTable(
                name: "critere_acceptation",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "demande_changement",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "lien_tracabilite",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "terme_glossaire",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "vote",
                schema: "cadrage");

            migrationBuilder.DropTable(
                name: "user_story",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "ecran",
                schema: "conception");

            migrationBuilder.DropTable(
                name: "regle_gestion",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "exigence",
                schema: "exigences");

            migrationBuilder.DropTable(
                name: "idee",
                schema: "cadrage");

            migrationBuilder.DropTable(
                name: "post_it",
                schema: "cadrage");

            migrationBuilder.DropTable(
                name: "session_atelier",
                schema: "cadrage");
        }
    }
}
