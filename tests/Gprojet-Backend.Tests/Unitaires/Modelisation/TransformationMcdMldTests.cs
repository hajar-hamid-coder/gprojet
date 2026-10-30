using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Modelisation;

/// <summary>
/// Transformation MCD → MLD (P10-T03), composant pur : une règle R1…R10 (03-mcd.md §8) par test, MLD attendu écrit en entier
/// (une ligne par table, colonne, FK et contrainte, dans l'ordre), traçabilité vers la source et déterminisme.
/// </summary>
public sealed class TransformationMcdMldTests
{
    /// <summary>Correspondances POSTGRESQL de database/02-donnees-reference.sql.</summary>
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

    /// <summary>Colonnes techniques R1 (audit et suppression logique activés).</summary>
    private static readonly string[] Techniques =
    [
        "id uuid NOT NULL PK DEFAULT uuidv7()",
        "cree_le timestamptz NOT NULL DEFAULT now()",
        "cree_par uuid",
        "modifie_le timestamptz",
        "modifie_par uuid",
        "est_supprime boolean NOT NULL DEFAULT false",
        "supprime_le timestamptz",
        "supprime_par uuid",
    ];

    private readonly ModeleDomaine _modele = new() { Id = Guid.CreateVersion7(), Nom = "M", NamespaceRacine = "A" };
    private readonly Module _module;

    public TransformationMcdMldTests()
    {
        _module = new Module { Id = Guid.CreateVersion7(), ModeleId = _modele.Id, Code = "VENTE", Nom = "Vente", SchemaBd = "vente", Namespace = "A.Vente" };
        _modele.Modules.Add(_module);
    }

    private Entite Entite(string nom, Entite? parent = null, Module? module = null)
    {
        var m = module ?? _module;
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom, NomPluriel = nom + "s", EntiteParentId = parent?.Id };
        m.Entites.Add(e);
        return e;
    }

    private static Attribut Attribut(Entite e, string nom, TypeLogique type = TypeLogique.Texte, int? longueur = 50, bool obligatoire = false, bool identifiant = false)
    {
        var a = new Attribut
        {
            Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, Longueur = type == TypeLogique.Texte ? longueur : null,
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

    private IReadOnlyList<TableCalculee> Calculer() => TransformationMcdMld.Calculer(_modele, Types);

    private TableCalculee Table(string nom) => Calculer().Single(t => t.Nom == nom);

    /// <summary>MLD lisible d'une table : en-tête, colonnes, FK puis contraintes, dans l'ordre calculé.</summary>
    private static string[] Rendu(TableCalculee t) =>
    [
        $"TABLE {t.Schema}.{t.Nom}",
        .. t.Colonnes.Select(c => $"{c.Nom} {c.TypePhysique}{(c.EstNullable ? "" : " NOT NULL")}{(c.EstClePrimaire ? " PK" : "")}{(c.ValeurDefaut is { } d ? " DEFAULT " + d : "")}"),
        .. t.ClesEtrangeres.Select(k => $"FK {k.Nom} ({k.Colonne}) -> {k.SchemaReference}.{k.TableReference}({k.ColonneReference}) ON DELETE {k.OnDelete}"),
        .. t.Contraintes.Select(c => c.Type == TypeContrainte.Unique ? $"UNIQUE {c.Nom} ({string.Join(", ", c.Colonnes)})" : $"CHECK {c.Nom} {c.Expression}"),
    ];

    private string[] Rendu(string nom) => Rendu(Table(nom));

    [Fact]
    public void R1_entite_table_pk_id_colonnes_techniques_selon_options_attributs_et_identifiant()
    {
        var client = Entite("client");
        var code = Attribut(client, "code", longueur: 20, identifiant: true);
        Attribut(client, "nom", longueur: 100, obligatoire: true);
        var solde = Attribut(client, "solde", TypeLogique.Decimal);
        (solde.PrecisionNum, solde.Echelle, solde.ValeurDefaut) = ((short)12, (short)2, "0");
        Attribut(client, "total", TypeLogique.Decimal).EstCalcule = true;
        var journal = Entite("journal");
        (journal.AvecAudit, journal.AvecSuppressionLogique, journal.AvecConcurrence) = (false, false, false);
        var id = Attribut(journal, "id", TypeLogique.Uuid, identifiant: true);
        Attribut(journal, "message", TypeLogique.TexteLong, obligatoire: true);

        Rendu("client").Should().Equal(
        [
            "TABLE vente.client", .. Techniques,
            "code varchar(20) NOT NULL",
            "nom varchar(100) NOT NULL",
            "solde numeric(12,2) DEFAULT 0",
            "UNIQUE ux_client_code (code)",
        ]);
        Rendu("journal").Should().Equal("TABLE vente.journal", "id uuid NOT NULL PK DEFAULT uuidv7()", "message text NOT NULL");

        // Traçabilité : table → entité, colonne → attribut (l'identifiant UUID « id » devient la source de la PK), colonne technique sans source.
        Table("client").EntiteSourceId.Should().Be(client.Id);
        Table("client").Colonnes.Single(c => c.Nom == "code").AttributSourceId.Should().Be(code.Id);
        Table("client").Colonnes[0].AttributSourceId.Should().BeNull();
        Table("journal").Colonnes[0].AttributSourceId.Should().Be(id.Id);
        Table("client").Colonnes.Select(c => c.Ordre).Should().Equal(Enumerable.Range(1, 11).Select(i => (short)i));
    }

    [Fact]
    public void R2_binaire_un_n_fk_cote_max_un_not_null_si_min_un()
    {
        var client = Entite("client");
        var commande = Entite("commande");
        var passe = Association("passe", (commande, 1, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null));
        Association("parraine", (client, 0, CardinaliteMax.Un, "parrain_commande"), (commande, 0, CardinaliteMax.N, "origine"));

        Rendu("commande").Should().Equal(
        [
            "TABLE vente.commande", .. Techniques,
            "client_id uuid NOT NULL",
            "FK fk_commande_client_id (client_id) -> vente.client(id) ON DELETE Restrict",
        ]);
        Rendu("client").Should().Equal(
        [
            "TABLE vente.client", .. Techniques,
            "origine_id uuid",
            "FK fk_client_origine_id (origine_id) -> vente.commande(id) ON DELETE Restrict",
        ]);
        Calculer().Should().HaveCount(2, "une binaire (x,1)—(x,n) ne crée pas de table");
        var patteClient = passe.Pattes.Single(p => p.EntiteId == client.Id).Id;
        Table("commande").Colonnes.Single(c => c.Nom == "client_id").PatteSourceId.Should().Be(patteClient);
        Table("commande").ClesEtrangeres.Single().PatteSourceId.Should().Be(patteClient);
    }

    [Fact]
    public void R3_n_n_table_d_association_deux_fk_pk_id_et_unique()
    {
        var produit = Entite("produit");
        var categorie = Entite("categorie");
        var classe = Association("classe", (produit, 0, CardinaliteMax.N, null), (categorie, 1, CardinaliteMax.N, null));

        Rendu("classe").Should().Equal(
        [
            "TABLE vente.classe", .. Techniques,
            "produit_id uuid NOT NULL",
            "categorie_id uuid NOT NULL",
            "FK fk_classe_produit_id (produit_id) -> vente.produit(id) ON DELETE Restrict",
            "FK fk_classe_categorie_id (categorie_id) -> vente.categorie(id) ON DELETE Restrict",
            "UNIQUE ux_classe_produit_id_categorie_id (produit_id, categorie_id)",
        ]);
        Table("classe").AssociationSourceId.Should().Be(classe.Id);
        Table("classe").EstTableAssociation.Should().BeTrue();
        Rendu("produit").Should().Equal(["TABLE vente.produit", .. Techniques]);
    }

    [Fact]
    public void R4_association_porteuse_toujours_en_table_d_association()
    {
        var agent = Entite("agent");
        var projet = Entite("projet");
        var affecte = Association("affecte", (agent, 0, CardinaliteMax.Un, null), (projet, 0, CardinaliteMax.N, null));
        var depuis = new Attribut { Id = Guid.CreateVersion7(), AssociationId = affecte.Id, Nom = "Depuis", NomTechnique = "depuis", TypeLogique = TypeLogique.Date, EstObligatoire = true };
        affecte.Attributs.Add(depuis);

        Rendu("affecte").Should().Equal(
        [
            "TABLE vente.affecte", .. Techniques,
            "agent_id uuid NOT NULL",
            "projet_id uuid NOT NULL",
            "depuis date NOT NULL",
            "FK fk_affecte_agent_id (agent_id) -> vente.agent(id) ON DELETE Restrict",
            "FK fk_affecte_projet_id (projet_id) -> vente.projet(id) ON DELETE Restrict",
        ]);
        Table("affecte").Colonnes.Single(c => c.Nom == "depuis").AttributSourceId.Should().Be(depuis.Id);
        Rendu("agent").Should().Equal(["TABLE vente.agent", .. Techniques], "la FK n'est pas portée par l'entité");
    }

    [Fact]
    public void R5_un_un_fk_cote_un_un_et_unique()
    {
        var personne = Entite("personne");
        var passeport = Entite("passeport");
        Association("detient", (personne, 0, CardinaliteMax.Un, null), (passeport, 1, CardinaliteMax.Un, null));
        var bureau = Entite("bureau");
        Association("occupe", (personne, 0, CardinaliteMax.Un, null), (bureau, 0, CardinaliteMax.Un, null));

        Rendu("passeport").Should().Equal(
        [
            "TABLE vente.passeport", .. Techniques,
            "personne_id uuid NOT NULL",
            "FK fk_passeport_personne_id (personne_id) -> vente.personne(id) ON DELETE Restrict",
            "UNIQUE ux_passeport_personne_id (personne_id)",
        ]);
        // (0,1)—(0,1) : aucune patte min 1, la FK va côté 2e patte, nullable et unique.
        Rendu("bureau").Should().Equal(
        [
            "TABLE vente.bureau", .. Techniques,
            "personne_id uuid",
            "FK fk_bureau_personne_id (personne_id) -> vente.personne(id) ON DELETE Restrict",
            "UNIQUE ux_bureau_personne_id (personne_id)",
        ]);
        Rendu("personne").Should().Equal(["TABLE vente.personne", .. Techniques]);
    }

    [Fact]
    public void R6_n_aire_table_d_association_a_n_fk_dans_le_schema_de_la_premiere_patte()
    {
        var ecole = new Module { Id = Guid.CreateVersion7(), ModeleId = _modele.Id, Code = "ECOLE", Nom = "École", SchemaBd = "ecole", Namespace = "A.Ecole", Ordre = 2 };
        _modele.Modules.Add(ecole);
        var professeur = Entite("professeur", module: ecole);
        var matiere = Entite("matiere");
        var classe = Entite("classe");
        Association("enseigne", (professeur, 0, CardinaliteMax.N, null), (matiere, 1, CardinaliteMax.N, null), (classe, 0, CardinaliteMax.Un, null));

        Rendu("enseigne").Should().Equal(
        [
            "TABLE ecole.enseigne", .. Techniques,
            "professeur_id uuid NOT NULL",
            "matiere_id uuid NOT NULL",
            "classe_id uuid NOT NULL",
            "FK fk_enseigne_professeur_id (professeur_id) -> ecole.professeur(id) ON DELETE Restrict",
            "FK fk_enseigne_matiere_id (matiere_id) -> vente.matiere(id) ON DELETE Restrict",
            "FK fk_enseigne_classe_id (classe_id) -> vente.classe(id) ON DELETE Restrict",
        ]);
        Calculer().Select(t => $"{t.Schema}.{t.Nom}").Should().Equal("vente.classe", "vente.matiere", "ecole.professeur", "ecole.enseigne");
    }

    [Fact]
    public void R7_reflexive_fk_vers_la_meme_table_nommee_par_le_role()
    {
        var employe = Entite("employe");
        Attribut(employe, "matricule", longueur: 10, identifiant: true);
        Association("encadre", (employe, 0, CardinaliteMax.Un, "subordonne"), (employe, 0, CardinaliteMax.N, "manager"));

        Rendu("employe").Should().Equal(
        [
            "TABLE vente.employe", .. Techniques,
            "matricule varchar(10) NOT NULL",
            "manager_id uuid",
            "FK fk_employe_manager_id (manager_id) -> vente.employe(id) ON DELETE Restrict",
            "UNIQUE ux_employe_matricule (matricule)",
        ]);
    }

    [Fact]
    public void R8_composition_cascade_agregation_set_null_simple_selon_regle_de_suppression()
    {
        var commande = Entite("commande");
        var ligne = Entite("ligne");
        var equipe = Entite("equipe");
        var joueur = Entite("joueur");
        var client = Entite("client");
        Association("compose", (ligne, 1, CardinaliteMax.Un, null), (commande, 0, CardinaliteMax.N, null)).Nature = NatureAssociation.Composition;
        Association("regroupe", (joueur, 0, CardinaliteMax.Un, null), (equipe, 0, CardinaliteMax.N, null)).Nature = NatureAssociation.Agregation;
        Association("capitaine", (equipe, 1, CardinaliteMax.Un, "capitaine_de"), (joueur, 0, CardinaliteMax.N, "capitaine")).Nature = NatureAssociation.Agregation;
        Association("passe", (commande, 0, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null)).RegleSuppression = RegleSuppression.SetNull;

        Calculer().SelectMany(t => t.ClesEtrangeres).Select(k => $"{k.Nom} {k.OnDelete}").Should().BeEquivalentTo(
            "fk_ligne_commande_id Cascade",      // composition
            "fk_joueur_equipe_id SetNull",       // agrégation, colonne nullable
            "fk_equipe_capitaine_id Restrict",   // agrégation sur une colonne NOT NULL : SET NULL impossible
            "fk_commande_client_id SetNull");    // simple : regle_suppression de l'association
        Rendu("ligne").Should().Equal(
        [
            "TABLE vente.ligne", .. Techniques,
            "commande_id uuid NOT NULL",
            "FK fk_ligne_commande_id (commande_id) -> vente.commande(id) ON DELETE Cascade",
        ]);
    }

    [Fact]
    public void R9_enumeration_varchar_ou_integer_avec_check()
    {
        var statut = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = _module.Id, Nom = "Statut", NomTechnique = "statut", Stockage = StockageEnumeration.Texte };
        statut.ValeurEnumerations.Add(new ValeurEnumeration { Code = "VALIDE", Libelle = "Validé", Ordre = 2 });
        statut.ValeurEnumerations.Add(new ValeurEnumeration { Code = "BROUILLON", Libelle = "Brouillon", Ordre = 1 });
        var niveau = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = _module.Id, Nom = "Niveau", NomTechnique = "niveau", Stockage = StockageEnumeration.Entier };
        niveau.ValeurEnumerations.Add(new ValeurEnumeration { Code = "BAS", Libelle = "Bas", Valeur = 10, Ordre = 1 });
        niveau.ValeurEnumerations.Add(new ValeurEnumeration { Code = "HAUT", Libelle = "Haut", Valeur = 20, Ordre = 2 });
        _module.Enumerations.Add(statut);
        _module.Enumerations.Add(niveau);
        var dossier = Entite("dossier");
        var s = Attribut(dossier, "statut", TypeLogique.Enum, obligatoire: true);
        s.EnumerationId = statut.Id;
        s.ValeurDefaut = "BROUILLON";
        Attribut(dossier, "niveau", TypeLogique.Enum).EnumerationId = niveau.Id;

        Rendu("dossier").Should().Equal(
        [
            "TABLE vente.dossier", .. Techniques,
            "statut varchar(30) NOT NULL DEFAULT BROUILLON",
            "niveau integer",
            "CHECK ck_dossier_statut statut IN ('BROUILLON', 'VALIDE')",
            "CHECK ck_dossier_niveau niveau IN (10, 20)",
        ]);
    }

    [Fact]
    public void R10_tph_par_defaut_table_racine_discriminant_et_colonnes_filles_nullables()
    {
        var personne = Entite("personne");
        personne.EstAbstraite = true;
        Attribut(personne, "nom", obligatoire: true);
        var employe = Entite("employe", personne);
        Attribut(employe, "salaire", TypeLogique.Entier, obligatoire: true);
        var client = Entite("client", personne);
        Attribut(client, "fidelite", TypeLogique.Booleen);
        var service = Entite("service");
        Association("travaille", (employe, 1, CardinaliteMax.Un, null), (service, 0, CardinaliteMax.N, null));
        var commande = Entite("commande");
        Association("passe", (commande, 1, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null));

        Rendu("personne").Should().Equal(
        [
            "TABLE vente.personne", .. Techniques,
            "discriminant varchar(63) NOT NULL",
            "nom varchar(50) NOT NULL",
            "fidelite boolean",
            "salaire integer",
            "service_id uuid",
            "FK fk_personne_service_id (service_id) -> vente.service(id) ON DELETE Restrict",
            "CHECK ck_personne_discriminant discriminant IN ('client', 'employe')",
        ]);
        // Une FK vers une sous-entité TPH vise la table racine.
        Table("commande").ClesEtrangeres.Single().Should().Match<CleEtrangereCalculee>(k => k.TableReference == "personne" && k.Colonne == "client_id");
        Calculer().Select(t => t.Nom).Should().Equal("commande", "personne", "service");
    }

    [Fact]
    public void R10_tpt_une_table_par_entite_sous_table_reliee_par_id()
    {
        var document = Entite("document");
        document.StrategieHeritage = StrategieHeritage.Tpt;
        Attribut(document, "titre", obligatoire: true);
        var facture = Entite("facture", document);
        Attribut(facture, "montant", TypeLogique.Decimal).PrecisionNum = 10;
        var client = Entite("client");
        Association("adressee", (facture, 0, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null));

        Rendu("document").Should().Equal(["TABLE vente.document", .. Techniques, "titre varchar(50) NOT NULL"]);
        Rendu("facture").Should().Equal(
            "TABLE vente.facture",
            "id uuid NOT NULL PK",
            "montant numeric(10,0)",
            "client_id uuid",
            "FK fk_facture_id (id) -> vente.document(id) ON DELETE Cascade",
            "FK fk_facture_client_id (client_id) -> vente.client(id) ON DELETE Restrict");
        Table("facture").ClesEtrangeres[0].PatteSourceId.Should().BeNull("le lien d'héritage n'a pas de patte source");
    }

    [Fact]
    public void R10_tpc_une_table_par_entite_concrete_avec_les_colonnes_heritees()
    {
        var vehicule = Entite("vehicule");
        (vehicule.StrategieHeritage, vehicule.EstAbstraite) = (StrategieHeritage.Tpc, true);
        Attribut(vehicule, "immatriculation", longueur: 9, identifiant: true);
        var voiture = Entite("voiture", vehicule);
        Attribut(voiture, "portes", TypeLogique.Entier);
        Entite("camion", vehicule);
        var garage = Entite("garage");
        Association("gare", (vehicule, 0, CardinaliteMax.Un, null), (garage, 0, CardinaliteMax.N, null));
        Association("abrite", (garage, 0, CardinaliteMax.Un, null), (vehicule, 0, CardinaliteMax.N, null));

        Rendu("voiture").Should().Equal(
        [
            "TABLE vente.voiture", .. Techniques,
            "immatriculation varchar(9) NOT NULL",
            "garage_id uuid",
            "portes integer",
            "FK fk_voiture_garage_id (garage_id) -> vente.garage(id) ON DELETE Restrict",
            "UNIQUE ux_voiture_immatriculation (immatriculation)",
        ]);
        Rendu("camion").Should().Equal(
        [
            "TABLE vente.camion", .. Techniques,
            "immatriculation varchar(9) NOT NULL",
            "garage_id uuid",
            "FK fk_camion_garage_id (garage_id) -> vente.garage(id) ON DELETE Restrict",
            "UNIQUE ux_camion_immatriculation (immatriculation)",
        ]);
        // Racine abstraite : aucune table ; une FK vers elle garde sa colonne mais n'a pas de contrainte.
        Calculer().Select(t => t.Nom).Should().Equal("camion", "garage", "voiture");
        Rendu("garage").Should().Equal(["TABLE vente.garage", .. Techniques, "vehicule_id uuid"]);
    }

    [Fact]
    public void Calcul_deterministe_et_sans_correspondances_les_types_restent_logiques()
    {
        var client = Entite("client");
        Attribut(client, "nom");
        Association("parraine", (client, 0, CardinaliteMax.Un, "filleul"), (client, 0, CardinaliteMax.N, "parrain"));

        Calculer().SelectMany(Rendu).Should().Equal(Calculer().SelectMany(Rendu));
        TransformationMcdMld.Calculer(_modele).Single().Colonnes.Single(c => c.Nom == "nom").TypePhysique.Should().Be("TEXTE");
    }
}
