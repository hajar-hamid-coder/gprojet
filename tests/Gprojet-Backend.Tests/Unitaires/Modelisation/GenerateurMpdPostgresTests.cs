using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Modelisation;

/// <summary>
/// Génération du MPD PostgreSQL (P10-T04), composant pur : une catégorie par test (PK, colonnes techniques, index unique partiel, CHECK d'énumération,
/// FK, réflexive, circulaire, N-N porteuse, héritage TPH / TPT / TPC, identifiants protégés), SQL attendu écrit en entier, et idempotence textuelle.
/// Le MLD d'entrée est celui de <see cref="TransformationMcdMld"/> (aucun nom dérivé par le générateur).
/// </summary>
public sealed class GenerateurMpdPostgresTests
{
    private static readonly Dictionary<TypeLogique, string> Types = new()
    {
        [TypeLogique.Texte] = "varchar({longueur})",
        [TypeLogique.TexteLong] = "text",
        [TypeLogique.Entier] = "integer",
        [TypeLogique.Decimal] = "numeric({precision},{echelle})",
        [TypeLogique.Booleen] = "boolean",
        [TypeLogique.Date] = "date",
        [TypeLogique.DateHeure] = "timestamptz",
        [TypeLogique.Uuid] = "uuid",
        [TypeLogique.Enum] = "varchar(30)",
        [TypeLogique.Json] = "jsonb",
        [TypeLogique.Fichier] = "uuid",
    };

    private const string EnTete = """
        -- =============================================================================
        -- MPD PostgreSQL généré depuis le MLD par GestionProjet : ne pas modifier à la main.
        --   * PK id uuid DEFAULT uuidv7() ; concurrence optimiste : colonne système xmin
        --   * Unicité : index uniques, partiels WHERE NOT est_supprime (suppression logique)
        --   * Clés étrangères en fin de script (références circulaires et réflexives)
        --   * Réexécutable : IF NOT EXISTS, une table existante n'est pas modifiée
        """;

    /// <summary>Colonnes techniques avec audit et suppression logique.</summary>
    private const string Techniques = """
            id uuid NOT NULL DEFAULT uuidv7(),
            cree_le timestamptz NOT NULL DEFAULT now(),
            cree_par uuid,
            modifie_le timestamptz,
            modifie_par uuid,
            est_supprime boolean NOT NULL DEFAULT false,
            supprime_le timestamptz,
            supprime_par uuid,
        """;

    private readonly ModeleDomaine _modele = new() { Id = Guid.CreateVersion7(), Nom = "M", NamespaceRacine = "A" };
    private readonly Module _module;

    public GenerateurMpdPostgresTests()
    {
        _module = new Module { Id = Guid.CreateVersion7(), ModeleId = _modele.Id, Code = "VENTE", Nom = "Vente", SchemaBd = "vente", Namespace = "A.Vente" };
        _modele.Modules.Add(_module);
    }

    private Entite Entite(string nom, Entite? parent = null)
    {
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = _module.Id, Nom = nom, NomTechnique = nom, NomPluriel = nom + "s", EntiteParentId = parent?.Id };
        _module.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(Entite e, string nom, TypeLogique type = TypeLogique.Texte, bool obligatoire = false, bool identifiant = false)
    {
        var a = new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, Longueur = type == TypeLogique.Texte ? 50 : null,
            EstObligatoire = obligatoire, EstIdentifiant = identifiant, Ordre = (short)(e.Attributs.Count + 1),
        };
        e.Attributs.Add(a);
        return a;
    }

    private Association Association(string nom, params (Entite E, short Min, CardinaliteMax Max, string? Role)[] pattes)
    {
        var a = new Association { Id = Guid.CreateVersion7(), ModeleId = _modele.Id, Nom = nom, NomTechnique = nom };
        short ordre = 1;
        foreach (var (e, min, max, role) in pattes)
        {
            a.Pattes.Add(new Patte { Id = Guid.CreateVersion7(), AssociationId = a.Id, EntiteId = e.Id, CardMin = min, CardMax = max, Role = role, Ordre = ordre++ });
        }

        _modele.Associations.Add(a);
        return a;
    }

    private string Sql() => GenerateurMpdPostgres.Generer(TransformationMcdMld.Calculer(_modele, Types));

    /// <summary>Script attendu : en-tête, comptes, puis le corps (fins de ligne \n).</summary>
    private static string Script(int tables, int cles, string corps) =>
        $"{EnTete}\n-- Tables : {tables} ; clés étrangères : {cles}\n-- =============================================================================\n\n{corps}\n".ReplaceLineEndings("\n");

    /// <summary>Instruction CREATE TABLE d'une table et ses index uniques.</summary>
    private static string Bloc(string sql, string table)
    {
        var debut = sql.IndexOf($"CREATE TABLE IF NOT EXISTS {table} (", StringComparison.Ordinal);
        var fin = sql.IndexOf("\n\n", debut, StringComparison.Ordinal);
        return sql[debut..(fin < 0 ? sql.Length : fin)];
    }

    private static string Lignes(string texte) => texte.ReplaceLineEndings("\n");

    private static Attribut AttributAssociation(Association a, string nom)
    {
        var x = new Attribut { Id = Guid.CreateVersion7(), AssociationId = a.Id, Nom = nom, NomTechnique = nom, TypeLogique = TypeLogique.Texte, Longueur = 50, Ordre = 1 };
        a.Attributs.Add(x);
        return x;
    }

    private Enumeration Enumeration(string nom, StockageEnumeration stockage, params (string Code, int? Valeur)[] valeurs)
    {
        var en = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = _module.Id, Nom = nom, NomTechnique = nom, Stockage = stockage };
        short ordre = 1;
        foreach (var (code, valeur) in valeurs)
        {
            en.ValeurEnumerations.Add(new ValeurEnumeration { Code = code, Libelle = code, Valeur = valeur, Ordre = ordre++ });
        }

        _module.Enumerations.Add(en);
        return en;
    }

    [Fact]
    public void Pk_colonnes_techniques_selon_options_et_index_unique_partiel_seulement_avec_suppression_logique()
    {
        var client = Entite("client");
        Attribut(client, "code", identifiant: true);
        Attribut(client, "nom", obligatoire: true);
        var journal = Entite("journal");
        (journal.AvecAudit, journal.AvecSuppressionLogique, journal.AvecConcurrence) = (false, false, false);
        Attribut(journal, "id", TypeLogique.Uuid, identifiant: true);
        Attribut(journal, "message", TypeLogique.TexteLong, obligatoire: true);
        Attribut(journal, "ref").EstUnique = true;

        Sql().Should().Be(Script(2, 0, $$"""
            CREATE SCHEMA IF NOT EXISTS vente;

            CREATE TABLE IF NOT EXISTS vente.client (
            {{Techniques}}
                code varchar(50) NOT NULL,
                nom varchar(50) NOT NULL,
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_client_code ON vente.client (code) WHERE NOT est_supprime;

            CREATE TABLE IF NOT EXISTS vente.journal (
                id uuid NOT NULL DEFAULT uuidv7(),
                message text NOT NULL,
                ref varchar(50),
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_journal_ref ON vente.journal (ref);
            """));
    }

    [Fact]
    public void Fk_en_fin_de_script_et_check_d_enumeration_texte_et_entier()
    {
        var client = Entite("client");
        Attribut(client, "code", identifiant: true);
        var commande = Entite("commande");
        Attribut(commande, "code", identifiant: true);
        Attribut(commande, "statut", TypeLogique.Enum).EnumerationId = Enumeration("statut", StockageEnumeration.Texte, ("BROUILLON", null), ("L'ENVOI", null)).Id;
        Attribut(commande, "niveau", TypeLogique.Enum).EnumerationId = Enumeration("niveau", StockageEnumeration.Entier, ("BAS", 10), ("HAUT", 20)).Id;
        Association("passe", (commande, 1, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null)).Nature = NatureAssociation.Composition;

        Sql().Should().Be(Script(2, 1, $$"""
            CREATE SCHEMA IF NOT EXISTS vente;

            CREATE TABLE IF NOT EXISTS vente.client (
            {{Techniques}}
                code varchar(50) NOT NULL,
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_client_code ON vente.client (code) WHERE NOT est_supprime;

            CREATE TABLE IF NOT EXISTS vente.commande (
            {{Techniques}}
                code varchar(50) NOT NULL,
                statut varchar(30),
                niveau integer,
                client_id uuid NOT NULL,
                PRIMARY KEY (id),
                CONSTRAINT ck_commande_niveau CHECK (niveau IN (10, 20)),
                CONSTRAINT ck_commande_statut CHECK (statut IN ('BROUILLON', 'L''ENVOI'))
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_commande_code ON vente.commande (code) WHERE NOT est_supprime;

            -- Clés étrangères
            ALTER TABLE vente.commande DROP CONSTRAINT IF EXISTS fk_commande_client_id, ADD CONSTRAINT fk_commande_client_id FOREIGN KEY (client_id) REFERENCES vente.client (id) ON DELETE CASCADE;
            """));
    }

    [Fact]
    public void Reflexive_fk_vers_la_meme_table_nommee_par_le_role()
    {
        var entite = Entite("entite");
        Attribut(entite, "code", identifiant: true);
        Association("hierarchie", (entite, 0, CardinaliteMax.Un, "enfant"), (entite, 0, CardinaliteMax.N, "parent")).RegleSuppression = RegleSuppression.SetNull;

        Sql().Should().EndWith(Lignes("""
                code varchar(50) NOT NULL,
                parent_id uuid,
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_entite_code ON vente.entite (code) WHERE NOT est_supprime;

            -- Clés étrangères
            ALTER TABLE vente.entite DROP CONSTRAINT IF EXISTS fk_entite_parent_id, ADD CONSTRAINT fk_entite_parent_id FOREIGN KEY (parent_id) REFERENCES vente.entite (id) ON DELETE SET NULL;

            """));
    }

    [Fact]
    public void Fk_circulaires_toutes_apres_les_tables()
    {
        var agent = Entite("agent");
        Attribut(agent, "matricule", identifiant: true);
        var entite = Entite("entite");
        Attribut(entite, "code", identifiant: true);
        Association("rattachement", (agent, 1, CardinaliteMax.Un, null), (entite, 0, CardinaliteMax.N, null));
        Association("responsable", (entite, 0, CardinaliteMax.Un, null), (agent, 0, CardinaliteMax.N, "responsable"));

        var sql = Sql();
        sql.IndexOf("ALTER TABLE", StringComparison.Ordinal).Should().BeGreaterThan(sql.LastIndexOf("CREATE", StringComparison.Ordinal));
        sql.Should().EndWith(Lignes("""
            -- Clés étrangères
            ALTER TABLE vente.agent DROP CONSTRAINT IF EXISTS fk_agent_entite_id, ADD CONSTRAINT fk_agent_entite_id FOREIGN KEY (entite_id) REFERENCES vente.entite (id) ON DELETE RESTRICT;
            ALTER TABLE vente.entite DROP CONSTRAINT IF EXISTS fk_entite_responsable_id, ADD CONSTRAINT fk_entite_responsable_id FOREIGN KEY (responsable_id) REFERENCES vente.agent (id) ON DELETE RESTRICT;

            """));
    }

    [Fact]
    public void N_n_porteuse_table_d_association_unicite_du_couple_et_deux_fk()
    {
        var projet = Entite("projet");
        Attribut(projet, "code", identifiant: true);
        var agent = Entite("agent");
        Attribut(agent, "matricule", identifiant: true);
        AttributAssociation(Association("membre_projet", (projet, 0, CardinaliteMax.N, null), (agent, 0, CardinaliteMax.N, null)), "role");

        var sql = Sql();
        Bloc(sql, "vente.membre_projet").Should().Be(Lignes($$"""
            CREATE TABLE IF NOT EXISTS vente.membre_projet (
            {{Techniques}}
                projet_id uuid NOT NULL,
                agent_id uuid NOT NULL,
                role varchar(50),
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_membre_projet_projet_id_agent_id ON vente.membre_projet (projet_id, agent_id) WHERE NOT est_supprime;
            """));
        sql.Should().EndWith(Lignes("""
            ALTER TABLE vente.membre_projet DROP CONSTRAINT IF EXISTS fk_membre_projet_agent_id, ADD CONSTRAINT fk_membre_projet_agent_id FOREIGN KEY (agent_id) REFERENCES vente.agent (id) ON DELETE RESTRICT;
            ALTER TABLE vente.membre_projet DROP CONSTRAINT IF EXISTS fk_membre_projet_projet_id, ADD CONSTRAINT fk_membre_projet_projet_id FOREIGN KEY (projet_id) REFERENCES vente.projet (id) ON DELETE RESTRICT;

            """));
    }

    [Fact]
    public void Heritage_tph_une_table_avec_discriminant_et_colonnes_des_sous_entites_nullables()
    {
        var personne = Entite("personne");
        Attribut(personne, "code", identifiant: true);
        Attribut(Entite("employe", personne), "matricule", obligatoire: true);

        Sql().Should().Be(Script(1, 0, $$"""
            CREATE SCHEMA IF NOT EXISTS vente;

            CREATE TABLE IF NOT EXISTS vente.personne (
            {{Techniques}}
                discriminant varchar(63) NOT NULL,
                code varchar(50) NOT NULL,
                matricule varchar(50),
                PRIMARY KEY (id),
                CONSTRAINT ck_personne_discriminant CHECK (discriminant IN ('personne', 'employe'))
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_personne_code ON vente.personne (code) WHERE NOT est_supprime;
            """));
    }

    [Fact]
    public void Heritage_tpt_sous_table_cle_primaire_et_fk_cascade_vers_la_table_parente()
    {
        var document = Entite("document");
        document.StrategieHeritage = StrategieHeritage.Tpt;
        Attribut(document, "code", identifiant: true);
        Attribut(Entite("facture", document), "numero", obligatoire: true);

        var sql = Sql();
        Bloc(sql, "vente.facture").Should().Be(Lignes("""
            CREATE TABLE IF NOT EXISTS vente.facture (
                id uuid NOT NULL,
                numero varchar(50) NOT NULL,
                PRIMARY KEY (id)
            );
            """));
        sql.Should().EndWith(Lignes("""
            ALTER TABLE vente.facture DROP CONSTRAINT IF EXISTS fk_facture_id, ADD CONSTRAINT fk_facture_id FOREIGN KEY (id) REFERENCES vente.document (id) ON DELETE CASCADE;

            """));
    }

    [Fact]
    public void Heritage_tpc_une_table_par_entite_concrete_avec_les_colonnes_de_sa_lignee()
    {
        var vehicule = Entite("vehicule");
        (vehicule.StrategieHeritage, vehicule.EstAbstraite) = (StrategieHeritage.Tpc, true);
        Attribut(vehicule, "immatriculation", identifiant: true);
        Attribut(Entite("voiture", vehicule), "places", TypeLogique.Entier);

        Sql().Should().Be(Script(1, 0, $$"""
            CREATE SCHEMA IF NOT EXISTS vente;

            CREATE TABLE IF NOT EXISTS vente.voiture (
            {{Techniques}}
                immatriculation varchar(50) NOT NULL,
                places integer,
                PRIMARY KEY (id)
            );
            CREATE UNIQUE INDEX IF NOT EXISTS ux_voiture_immatriculation ON vente.voiture (immatriculation) WHERE NOT est_supprime;
            """));
    }

    [Fact]
    public void Identifiants_reserves_ou_hors_snake_case_entre_guillemets()
    {
        var table = new TableCalculee("Ventes", "user", Guid.NewGuid(), null,
            [
                new ColonneCalculee("id", "uuid", false, true, "uuidv7()", 1, null, null),
                new ColonneCalculee("order", "varchar(30)", true, false, "'A'", 2, null, null),
                new ColonneCalculee("nom\"x", "numeric(12, 2)", true, false, null, 3, null, null),
            ],
            [new CleEtrangereCalculee("fk_user_order", "order", Guid.NewGuid(), "Ventes", "user", "id", RegleSuppression.Restrict, null)],
            [
                new ContrainteCalculee("ck_user_order", TypeContrainte.Check, ["order"], "order IN ('A', 'B')"),
                new ContrainteCalculee("unique", TypeContrainte.Unique, ["order", "nom\"x"], null),
            ]);

        GenerateurMpdPostgres.Generer([table]).Should().Be(Script(1, 1, """
            CREATE SCHEMA IF NOT EXISTS "Ventes";

            CREATE TABLE IF NOT EXISTS "Ventes"."user" (
                id uuid NOT NULL DEFAULT uuidv7(),
                "order" varchar(30) DEFAULT 'A',
                "nom""x" numeric(12, 2),
                PRIMARY KEY (id),
                CONSTRAINT ck_user_order CHECK ("order" IN ('A', 'B'))
            );
            CREATE UNIQUE INDEX IF NOT EXISTS "unique" ON "Ventes"."user" ("order", "nom""x");

            -- Clés étrangères
            ALTER TABLE "Ventes"."user" DROP CONSTRAINT IF EXISTS fk_user_order, ADD CONSTRAINT fk_user_order FOREIGN KEY ("order") REFERENCES "Ventes"."user" (id) ON DELETE RESTRICT;
            """));
    }

    /// <summary>Type ou valeur par défaut hors liste blanche (injection, contrainte ou colonne glissée, fonction arbitraire) : refusé (422).</summary>
    [Theory]
    [InlineData("integer); DROP TABLE x; --", null)]
    [InlineData("integer primary key", null)]
    [InlineData("integer unique", null)]
    [InlineData("integer not null", null)]
    [InlineData("varchar(30) references t(id)", null)]
    [InlineData("money", null)]
    [InlineData("varchar(30)\n", null)]
    [InlineData("varchar(30)", "'a'; DROP TABLE x")]
    [InlineData("varchar(30)", "x'); DROP TABLE y;--")]
    [InlineData("varchar(30)", "'l'apostrophe'")]
    [InlineData("varchar(30)", "'ouverte")]
    [InlineData("varchar(30)", "1 -- commentaire")]
    [InlineData("varchar(30)", "1 /* commentaire */")]
    [InlineData("integer", "0, autre_col int")]
    [InlineData("integer", "1 REFERENCES t(id)")]
    [InlineData("integer", "1 CHECK (c > 0)")]
    [InlineData("integer", "pg_sleep(1000)")]
    [InlineData("integer", "1\n")]
    [InlineData("varchar(30)", "BROUILLON")]
    [InlineData("varchar(30)", "\"EUR\"")]
    [InlineData("timestamptz", "now() + interval '1 day'")]
    [InlineData("uuid", "uuidv7(1)")]
    [InlineData("integer", "١")]
    public void Type_ou_defaut_hors_liste_blanche_refuse(string type, string? defaut)
    {
        var table = new TableCalculee("vente", "t", null, null, [new ColonneCalculee("c", type, true, false, defaut, 1, null, null)], [], []);

        FluentActions.Invoking(() => GenerateurMpdPostgres.Generer([table])).Should().Throw<RegleMetierException>().WithMessage("*vente.t.c*");
    }

    /// <summary>
    /// La saisie d'un attribut (SaisieAttributDtoValidator, 400) applique la même liste blanche que la génération : on échoue tôt, sur les mêmes valeurs.
    /// </summary>
    [Theory]
    [InlineData("0, autre_col int", false)]
    [InlineData("1 REFERENCES t(id)", false)]
    [InlineData("1 CHECK (c > 0)", false)]
    [InlineData("pg_sleep(1000)", false)]
    [InlineData("x'); DROP TABLE y;--", false)]
    [InlineData("'l'apostrophe'", false)]
    [InlineData("'1'\n", false)]
    [InlineData("'L''ENVOI'", true)]
    [InlineData("-3.5", true)]
    [InlineData("now()", true)]
    [InlineData(null, true)]
    public void Saisie_d_attribut_meme_liste_blanche_que_la_generation(string? defaut, bool valide)
    {
        GenerateurMpdPostgres.MotifDefaut.Should().Be(Contracts.Modelisation.ReglesModelisation.MotifValeurDefautSql);
        new Contracts.Modelisation.SaisieAttributDtoValidator()
            .Validate(new Contracts.Modelisation.SaisieAttributDto("N", "n", Contracts.Modelisation.TypeLogiqueDto.Texte, ValeurDefaut: defaut)).IsValid.Should().Be(valide);
    }

    /// <summary>Types de correspondance_type (02-donnees-reference.sql), types courants et valeurs par défaut admises : repris tels quels.</summary>
    [Theory]
    [InlineData("varchar", null)]
    [InlineData("varchar(50)", "'L''ENVOI'")]
    [InlineData("varchar(30)", "''")]
    [InlineData("text", "'a;b -- pas un commentaire'")]
    [InlineData("integer", "0")]
    [InlineData("integer", "-12")]
    [InlineData("numeric(12,2)", "+3.14")]
    [InlineData("numeric(12, 2)", "0")]
    [InlineData("numeric", null)]
    [InlineData("bigint", "null")]
    [InlineData("smallint", null)]
    [InlineData("boolean", "false")]
    [InlineData("boolean", "TRUE")]
    [InlineData("date", "current_date")]
    [InlineData("time", null)]
    [InlineData("timestamp", null)]
    [InlineData("timestamp without time zone", null)]
    [InlineData("timestamp with time zone", "current_timestamp")]
    [InlineData("timestamptz", "now()")]
    [InlineData("uuid", "uuidv7()")]
    [InlineData("uuid", "gen_random_uuid()")]
    [InlineData("jsonb", null)]
    [InlineData("bytea", null)]
    [InlineData("double precision", "1.5")]
    [InlineData("real", null)]
    [InlineData("text[]", null)]
    public void Type_et_defaut_de_la_liste_blanche_acceptes(string type, string? defaut)
    {
        var table = new TableCalculee("vente", "t", null, null, [new ColonneCalculee("c", type, true, false, defaut, 1, null, null)], [], []);

        GenerateurMpdPostgres.Generer([table]).Should().Contain($"    c {type}{(defaut is null ? "" : " DEFAULT " + defaut)}\n");
    }

    /// <summary>Modèle couvrant toutes les catégories : FK, CHECK, réflexive, circulaire, N-N porteuse, TPH, TPT.</summary>
    private void ModeleRiche()
    {
        var agent = Entite("agent");
        Attribut(agent, "matricule", identifiant: true);
        var entite = Entite("entite");
        Attribut(entite, "code", identifiant: true);
        Attribut(entite, "niveau", TypeLogique.Enum).EnumerationId = Enumeration("niveau", StockageEnumeration.Texte, ("DIRECTION", null), ("SERVICE", null)).Id;
        Association("rattachement", (agent, 1, CardinaliteMax.Un, null), (entite, 0, CardinaliteMax.N, null));
        Association("responsable", (entite, 0, CardinaliteMax.Un, null), (agent, 0, CardinaliteMax.N, "responsable"));
        Association("hierarchie", (entite, 0, CardinaliteMax.Un, "enfant"), (entite, 0, CardinaliteMax.N, "parent"));
        var projet = Entite("projet");
        Attribut(projet, "code", identifiant: true);
        AttributAssociation(Association("membre_projet", (projet, 0, CardinaliteMax.N, null), (agent, 0, CardinaliteMax.N, null)), "role");
        Attribut(Entite("projet_dev", projet), "depot");
        var document = Entite("document");
        document.StrategieHeritage = StrategieHeritage.Tpt;
        Attribut(document, "code", identifiant: true);
        Attribut(Entite("facture", document), "numero");
    }

    [Fact]
    public void Idempotence_textuelle_deux_generations_identiques_quel_que_soit_l_ordre_d_entree()
    {
        ModeleRiche();
        var mld = TransformationMcdMld.Calculer(_modele, Types);
        var sql = GenerateurMpdPostgres.Generer(mld);

        GenerateurMpdPostgres.Generer(mld).Should().Be(sql);
        sql.Should().NotContain("\r");

        // MLD d'entrée dans l'ordre inverse (tables, colonnes, FK, contraintes) : octets identiques.
        var inverse = mld.Reverse().Select(t => t with
        {
            Colonnes = [.. t.Colonnes.Reverse()],
            ClesEtrangeres = [.. t.ClesEtrangeres.Reverse()],
            Contraintes = [.. t.Contraintes.Reverse()],
        });
        System.Text.Encoding.UTF8.GetBytes(GenerateurMpdPostgres.Generer(inverse)).Should().Equal(System.Text.Encoding.UTF8.GetBytes(sql));

        // MCD saisi dans l'ordre inverse (entités, attributs, associations, pattes, énumérations), mêmes identifiants : même script.
        Inverser(_module.Entites);
        foreach (var e in _module.Entites)
        {
            Inverser(e.Attributs);
        }

        Inverser(_module.Enumerations);
        Inverser(_modele.Associations);
        foreach (var a in _modele.Associations)
        {
            Inverser(a.Pattes);
        }

        Sql().Should().Be(sql);
    }

    private static void Inverser<T>(ICollection<T> elements)
    {
        var copie = elements.Reverse().ToList();
        elements.Clear();
        foreach (var x in copie)
        {
            elements.Add(x);
        }
    }

    [Fact]
    public void Fusion_du_mld_persiste_surcharges_et_contraintes_recalculees_suivent_le_nom_persiste()
    {
        var client = Entite("client");
        var code = Attribut(client, "code", identifiant: true);
        Attribut(client, "statut", TypeLogique.Enum).EnumerationId = Enumeration("statut", StockageEnumeration.Texte, ("A", null)).Id;
        var calcule = TransformationMcdMld.Calculer(_modele, Types);
        var table = new TableBd { Id = Guid.CreateVersion7(), EntiteSourceId = client.Id, SchemaBd = "vente", Nom = "clients", EstSurchargee = true };
        foreach (var c in calcule.Single().Colonnes.Where(c => c.Nom != "statut"))
        {
            var renommee = c.AttributSourceId == code.Id;
            table.Colonnes.Add(new Colonne
            {
                Id = Guid.CreateVersion7(), TableId = table.Id, AttributSourceId = c.AttributSourceId, Nom = renommee ? "code_client" : c.Nom,
                TypePhysique = renommee ? "varchar(20)" : c.TypePhysique, EstNullable = c.EstNullable, EstClePrimaire = c.EstClePrimaire,
                ValeurDefaut = c.ValeurDefaut, Ordre = c.Ordre, EstSurchargee = renommee,
            });
        }

        // La colonne statut n'est plus persistée : son CHECK recalculé est omis ; l'index unique suit le nom surchargé.
        var sql = GenerateurMpdPostgres.Generer(MpdService.Fusionner([table], [], calcule));

        sql.Should().Contain("CREATE TABLE IF NOT EXISTS vente.clients (").And.Contain("    code_client varchar(20) NOT NULL,\n")
            .And.Contain("CREATE UNIQUE INDEX IF NOT EXISTS ux_client_code ON vente.clients (code_client) WHERE NOT est_supprime;")
            .And.NotContain("statut");
    }
}
