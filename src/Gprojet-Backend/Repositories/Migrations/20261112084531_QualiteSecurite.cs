using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Gprojet.Backend.Repositories.Migrations
{
    /// <inheritdoc />
    public partial class QualiteSecurite : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "qualite");

            migrationBuilder.EnsureSchema(
                name: "securite");

            migrationBuilder.CreateTable(
                name: "checklist_securite",
                schema: "securite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    phase_id = table.Column<Guid>(type: "uuid", nullable: true),
                    referentiel = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    statut = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'EN_COURS'"),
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
                    table.PrimaryKey("checklist_securite_pkey", x => x.id);
                    table.CheckConstraint("checklist_securite_referentiel_check", "referentiel IN ('OWASP_TOP10','ASVS','NATIONAL','AUTRE')");
                    table.CheckConstraint("checklist_securite_statut_check", "statut IN ('EN_COURS','TERMINEE')");
                    table.ForeignKey(
                        name: "checklist_securite_phase_id_fkey",
                        column: x => x.phase_id,
                        principalSchema: "planif",
                        principalTable: "phase",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "checklist_securite_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "menace",
                schema: "securite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    categorie_stride = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    element_cible = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    diagramme_id = table.Column<Guid>(type: "uuid", nullable: true),
                    probabilite = table.Column<short>(type: "smallint", nullable: true),
                    impact = table.Column<short>(type: "smallint", nullable: true),
                    contre_mesure = table.Column<string>(type: "text", nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'IDENTIFIEE'"),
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
                    table.PrimaryKey("menace_pkey", x => x.id);
                    table.CheckConstraint("menace_categorie_stride_check", "categorie_stride IN ('USURPATION','ALTERATION','REPUDIATION','DIVULGATION','DENI_DE_SERVICE','ELEVATION_PRIVILEGES')");
                    table.CheckConstraint("menace_impact_check", "impact BETWEEN 1 AND 5");
                    table.CheckConstraint("menace_probabilite_check", "probabilite BETWEEN 1 AND 5");
                    table.CheckConstraint("menace_statut_check", "statut IN ('IDENTIFIEE','ATTENUEE','ACCEPTEE','TRANSFEREE')");
                    table.ForeignKey(
                        name: "menace_diagramme_id_fkey",
                        column: x => x.diagramme_id,
                        principalSchema: "modelisation",
                        principalTable: "diagramme",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "menace_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "menace_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "plan_test",
                schema: "qualite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    description = table.Column<string>(type: "text", nullable: true),
                    version_cible = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'BROUILLON'"),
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
                    table.PrimaryKey("plan_test_pkey", x => x.id);
                    table.CheckConstraint("plan_test_statut_check", "statut IN ('BROUILLON','VALIDE','ARCHIVE')");
                    table.ForeignKey(
                        name: "plan_test_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "vulnerabilite",
                schema: "securite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    source = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'MANUELLE'"),
                    cvss_vecteur = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    cvss_score = table.Column<decimal>(type: "numeric(3,1)", precision: 3, scale: 1, nullable: true),
                    criticite = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'MOYENNE'"),
                    cwe = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    cve = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    actif = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true),
                    emplacement = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    outil = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    empreinte = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    detectee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    echeance_correction = table.Column<DateOnly>(type: "date", nullable: true),
                    corrigee_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("vulnerabilite_pkey", x => x.id);
                    table.CheckConstraint("vulnerabilite_criticite_check", "criticite IN ('AUCUNE','FAIBLE','MOYENNE','ELEVEE','CRITIQUE')");
                    table.CheckConstraint("vulnerabilite_cve_check", "cve ~ '^CVE-[0-9]{4}-[0-9]{4,}$'");
                    table.CheckConstraint("vulnerabilite_cvss_score_check", "cvss_score BETWEEN 0 AND 10");
                    table.CheckConstraint("vulnerabilite_cwe_check", "cwe ~ '^CWE-[0-9]+$'");
                    table.CheckConstraint("vulnerabilite_source_check", "source IN ('MANUELLE','SAST','DAST','DEPENDANCES','CONTENEURS','SECRETS','PENTEST')");
                    table.ForeignKey(
                        name: "vulnerabilite_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "vulnerabilite_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "point_controle",
                schema: "securite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    checklist_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordre = table.Column<short>(type: "smallint", nullable: false, defaultValueSql: "0"),
                    code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    libelle = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'A_VERIFIER'"),
                    commentaire = table.Column<string>(type: "text", nullable: true),
                    verifie_par_id = table.Column<Guid>(type: "uuid", nullable: true),
                    verifie_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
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
                    table.PrimaryKey("point_controle_pkey", x => x.id);
                    table.CheckConstraint("point_controle_statut_check", "statut IN ('A_VERIFIER','CONFORME','NON_CONFORME','NON_APPLICABLE')");
                    table.ForeignKey(
                        name: "point_controle_checklist_id_fkey",
                        column: x => x.checklist_id,
                        principalSchema: "securite",
                        principalTable: "checklist_securite",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "point_controle_verifie_par_id_fkey",
                        column: x => x.verifie_par_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "campagne_test",
                schema: "qualite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    plan_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    type_campagne = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'VABF'"),
                    version = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    environnement_id = table.Column<Guid>(type: "uuid", nullable: true),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'PLANIFIEE'"),
                    debut_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    fin_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    reserves = table.Column<string>(type: "text", nullable: true),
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
                    table.PrimaryKey("campagne_test_pkey", x => x.id);
                    table.CheckConstraint("campagne_test_statut_check", "statut IN ('PLANIFIEE','EN_COURS','TERMINEE','VALIDEE')");
                    table.CheckConstraint("campagne_test_type_campagne_check", "type_campagne IN ('VABF','VSR','NON_REGRESSION','AUTRE')");
                    table.CheckConstraint("ck_campagne_test_dates", "fin_le IS NULL OR debut_le IS NULL OR fin_le >= debut_le");
                    table.CheckConstraint("ck_campagne_test_validation", "statut <> 'VALIDEE' OR valide_le IS NOT NULL");
                    table.ForeignKey(
                        name: "campagne_test_environnement_id_fkey",
                        column: x => x.environnement_id,
                        principalSchema: "deploiement",
                        principalTable: "environnement",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "campagne_test_plan_test_id_fkey",
                        column: x => x.plan_test_id,
                        principalSchema: "qualite",
                        principalTable: "plan_test",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "campagne_test_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "campagne_test_valide_par_id_fkey",
                        column: x => x.valide_par_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "cas_test",
                schema: "qualite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    plan_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    projet_id = table.Column<Guid>(type: "uuid", nullable: false),
                    numero = table.Column<int>(type: "integer", nullable: false),
                    titre = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false),
                    preconditions = table.Column<string>(type: "text", nullable: true),
                    etapes = table.Column<string>(type: "text", nullable: true),
                    resultat_attendu = table.Column<string>(type: "text", nullable: true),
                    priorite = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'NORMALE'"),
                    type_cas = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'MANUEL'"),
                    nom_automatise = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    statut = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false, defaultValueSql: "'ACTIF'"),
                    exigence_id = table.Column<Guid>(type: "uuid", nullable: true),
                    critere_acceptation_id = table.Column<Guid>(type: "uuid", nullable: true),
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
                    table.PrimaryKey("cas_test_pkey", x => x.id);
                    table.CheckConstraint("cas_test_priorite_check", "priorite IN ('BASSE','NORMALE','HAUTE','CRITIQUE')");
                    table.CheckConstraint("cas_test_statut_check", "statut IN ('ACTIF','OBSOLETE')");
                    table.CheckConstraint("cas_test_type_cas_check", "type_cas IN ('MANUEL','AUTOMATISE')");
                    table.CheckConstraint("ck_cas_test_automatise", "type_cas <> 'AUTOMATISE' OR nom_automatise IS NOT NULL");
                    table.ForeignKey(
                        name: "cas_test_critere_acceptation_id_fkey",
                        column: x => x.critere_acceptation_id,
                        principalSchema: "exigences",
                        principalTable: "critere_acceptation",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "cas_test_exigence_id_fkey",
                        column: x => x.exigence_id,
                        principalSchema: "exigences",
                        principalTable: "exigence",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "cas_test_plan_test_id_fkey",
                        column: x => x.plan_test_id,
                        principalSchema: "qualite",
                        principalTable: "plan_test",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "cas_test_projet_id_fkey",
                        column: x => x.projet_id,
                        principalSchema: "projet",
                        principalTable: "projet",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "execution_test",
                schema: "qualite",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false, defaultValueSql: "uuidv7()"),
                    campagne_id = table.Column<Guid>(type: "uuid", nullable: false),
                    cas_test_id = table.Column<Guid>(type: "uuid", nullable: false),
                    statut = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'NON_EXECUTE'"),
                    source = table.Column<string>(type: "character varying(15)", maxLength: 15, nullable: false, defaultValueSql: "'MANUELLE'"),
                    executeur_id = table.Column<Guid>(type: "uuid", nullable: true),
                    execute_le = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    duree_ms = table.Column<int>(type: "integer", nullable: true),
                    etape_en_echec = table.Column<short>(type: "smallint", nullable: true),
                    commentaire = table.Column<string>(type: "text", nullable: true),
                    pipeline_id = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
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
                    table.PrimaryKey("execution_test_pkey", x => x.id);
                    table.CheckConstraint("ck_execution_test_date", "statut = 'NON_EXECUTE' OR execute_le IS NOT NULL");
                    table.CheckConstraint("execution_test_duree_ms_check", "duree_ms >= 0");
                    table.CheckConstraint("execution_test_etape_en_echec_check", "etape_en_echec > 0");
                    table.CheckConstraint("execution_test_source_check", "source IN ('MANUELLE','AUTOMATIQUE')");
                    table.CheckConstraint("execution_test_statut_check", "statut IN ('NON_EXECUTE','PASSE','ECHEC','BLOQUE','NON_APPLICABLE')");
                    table.ForeignKey(
                        name: "execution_test_campagne_id_fkey",
                        column: x => x.campagne_id,
                        principalSchema: "qualite",
                        principalTable: "campagne_test",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "execution_test_cas_test_id_fkey",
                        column: x => x.cas_test_id,
                        principalSchema: "qualite",
                        principalTable: "cas_test",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "execution_test_executeur_id_fkey",
                        column: x => x.executeur_id,
                        principalSchema: "org",
                        principalTable: "agent",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "execution_test_ticket_id_fkey",
                        column: x => x.ticket_id,
                        principalSchema: "planif",
                        principalTable: "ticket",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "ix_campagne_test_environnement",
                schema: "qualite",
                table: "campagne_test",
                column: "environnement_id");

            migrationBuilder.CreateIndex(
                name: "ix_campagne_test_plan",
                schema: "qualite",
                table: "campagne_test",
                column: "plan_test_id");

            migrationBuilder.CreateIndex(
                name: "ix_campagne_test_valide_par",
                schema: "qualite",
                table: "campagne_test",
                column: "valide_par_id");

            migrationBuilder.CreateIndex(
                name: "ux_campagne_test_numero",
                schema: "qualite",
                table: "campagne_test",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_cas_test_critere",
                schema: "qualite",
                table: "cas_test",
                column: "critere_acceptation_id");

            migrationBuilder.CreateIndex(
                name: "ix_cas_test_exigence",
                schema: "qualite",
                table: "cas_test",
                column: "exigence_id");

            migrationBuilder.CreateIndex(
                name: "ix_cas_test_plan",
                schema: "qualite",
                table: "cas_test",
                column: "plan_test_id");

            migrationBuilder.CreateIndex(
                name: "ux_cas_test_nom_automatise",
                schema: "qualite",
                table: "cas_test",
                columns: new[] { "plan_test_id", "nom_automatise" },
                unique: true,
                filter: "NOT est_supprime AND nom_automatise IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_cas_test_numero",
                schema: "qualite",
                table: "cas_test",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_checklist_securite_phase",
                schema: "securite",
                table: "checklist_securite",
                column: "phase_id");

            migrationBuilder.CreateIndex(
                name: "ix_checklist_securite_projet",
                schema: "securite",
                table: "checklist_securite",
                column: "projet_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_test_campagne",
                schema: "qualite",
                table: "execution_test",
                columns: new[] { "campagne_id", "cas_test_id" });

            migrationBuilder.CreateIndex(
                name: "ix_execution_test_cas",
                schema: "qualite",
                table: "execution_test",
                column: "cas_test_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_test_executeur",
                schema: "qualite",
                table: "execution_test",
                column: "executeur_id");

            migrationBuilder.CreateIndex(
                name: "ix_execution_test_ticket",
                schema: "qualite",
                table: "execution_test",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ix_menace_diagramme",
                schema: "securite",
                table: "menace",
                column: "diagramme_id");

            migrationBuilder.CreateIndex(
                name: "ix_menace_ticket",
                schema: "securite",
                table: "menace",
                column: "ticket_id");

            migrationBuilder.CreateIndex(
                name: "ux_menace_numero",
                schema: "securite",
                table: "menace",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_plan_test_numero",
                schema: "qualite",
                table: "plan_test",
                columns: new[] { "projet_id", "numero" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_point_controle_checklist",
                schema: "securite",
                table: "point_controle",
                columns: new[] { "checklist_id", "ordre" });

            migrationBuilder.CreateIndex(
                name: "ix_point_controle_verifie_par",
                schema: "securite",
                table: "point_controle",
                column: "verifie_par_id");

            migrationBuilder.CreateIndex(
                name: "ux_point_controle_code",
                schema: "securite",
                table: "point_controle",
                columns: new[] { "checklist_id", "code" },
                unique: true,
                filter: "NOT est_supprime");

            migrationBuilder.CreateIndex(
                name: "ix_vulnerabilite_projet",
                schema: "securite",
                table: "vulnerabilite",
                columns: new[] { "projet_id", "criticite" });

            migrationBuilder.CreateIndex(
                name: "ux_vulnerabilite_empreinte",
                schema: "securite",
                table: "vulnerabilite",
                columns: new[] { "projet_id", "empreinte" },
                unique: true,
                filter: "NOT est_supprime AND empreinte IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_vulnerabilite_ticket",
                schema: "securite",
                table: "vulnerabilite",
                column: "ticket_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "execution_test",
                schema: "qualite");

            migrationBuilder.DropTable(
                name: "menace",
                schema: "securite");

            migrationBuilder.DropTable(
                name: "point_controle",
                schema: "securite");

            migrationBuilder.DropTable(
                name: "vulnerabilite",
                schema: "securite");

            migrationBuilder.DropTable(
                name: "campagne_test",
                schema: "qualite");

            migrationBuilder.DropTable(
                name: "cas_test",
                schema: "qualite");

            migrationBuilder.DropTable(
                name: "checklist_securite",
                schema: "securite");

            migrationBuilder.DropTable(
                name: "plan_test",
                schema: "qualite");
        }
    }
}
