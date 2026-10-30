using FluentAssertions;
using Gprojet.Backend.Entities.Modelisation;
using Gprojet.Backend.Services.Modelisation;

namespace Gprojet.Backend.Tests.Unitaires.Modelisation;

/// <summary>Contrôle de cohérence d'un modèle (P10-T02), composant pur : chaque règle isolée, combinaisons et absence de faux positif.</summary>
public sealed class ControleCoherenceTests
{
    private readonly ModeleDomaine _modele = new() { Id = Guid.CreateVersion7(), Nom = "M", NamespaceRacine = "A" };

    private Module Module(string schema, short ordre = 1)
    {
        var m = new Module { Id = Guid.CreateVersion7(), ModeleId = _modele.Id, Code = schema.ToUpperInvariant(), Nom = schema, SchemaBd = schema, Namespace = "A." + schema, Ordre = ordre };
        _modele.Modules.Add(m);
        return m;
    }

    /// <summary>Entité saine : identifiant <c>code</c> et libellé <c>libelle</c>.</summary>
    private static Entite Entite(Module m, string nom, Entite? parent = null, Stereotype stereotype = Stereotype.Entite, bool identifiant = true, bool libelle = true)
    {
        var e = new Entite { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom, NomPluriel = nom + "s", Stereotype = stereotype, EntiteParentId = parent?.Id };
        m.Entites.Add(e);
        if (parent is null && identifiant)
        {
            Attribut(e, "code", estIdentifiant: true);
        }

        if (libelle && parent is null)
        {
            e.AttributLibelleId = Attribut(e, "libelle").Id;
        }

        return e;
    }

    private static Attribut Attribut(Entite e, string nom, bool estIdentifiant = false, TypeLogique type = TypeLogique.Texte, bool calcule = false)
    {
        var a = new Attribut { Id = Guid.CreateVersion7(), EntiteId = e.Id, Nom = nom, NomTechnique = nom, TypeLogique = type, EstIdentifiant = estIdentifiant, EstCalcule = calcule };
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

    private static Enumeration Enumeration(Module m, string nom, params string[] valeurs)
    {
        var e = new Enumeration { Id = Guid.CreateVersion7(), ModuleId = m.Id, Nom = nom, NomTechnique = nom };
        short ordre = 1;
        foreach (var v in valeurs)
        {
            e.ValeurEnumerations.Add(new ValeurEnumeration { Id = Guid.CreateVersion7(), EnumerationId = e.Id, Code = v, Libelle = v, Ordre = ordre++ });
        }

        m.Enumerations.Add(e);
        return e;
    }

    private IReadOnlyList<DefautCoherence> Controler() => ControleCoherence.Controler(_modele);

    private IEnumerable<(string, TypeElementModele, string)> Codes() => Controler().Select(d => (d.Code, d.TypeElement, d.NomTechnique));

    /// <summary>Modèle sain : référentiel, FK, réflexive avec rôles, N—N porteuse, héritage TPH et TPT, énumération, identifiant <c>id</c> UUID.</summary>
    private void ModeleSain()
    {
        var org = Module("org");
        var plan = Module("planif", 2);
        var agent = Entite(org, "agent");
        var service = Entite(org, "entite_organisationnelle");
        var projet = Entite(plan, "projet");
        var phase = Entite(plan, "phase", identifiant: false);
        Attribut(phase, "id", estIdentifiant: true, type: TypeLogique.Uuid);
        var tache = Entite(plan, "tache");
        var jalon = Entite(plan, "jalon", tache);
        Attribut(jalon, "date_jalon", type: TypeLogique.Date);
        var document = Entite(plan, "document");
        document.StrategieHeritage = StrategieHeritage.Tpt;
        var livrable = Entite(plan, "livrable", document);
        Attribut(livrable, "code_livrable");
        var priorite = Enumeration(plan, "priorite", "BASSE", "HAUTE");
        Attribut(tache, "priorite", type: TypeLogique.Enum).EnumerationId = priorite.Id;
        Attribut(tache, "duree_calculee", calcule: true);

        Association("rattache", (agent, 1, CardinaliteMax.Un, null), (service, 0, CardinaliteMax.N, "entite"));
        Association("hierarchie", (service, 0, CardinaliteMax.Un, "enfant"), (service, 0, CardinaliteMax.N, "parent"));
        Association("dirige", (service, 0, CardinaliteMax.Un, "dirigee"), (agent, 0, CardinaliteMax.Un, "responsable"));
        Association("contient", (phase, 1, CardinaliteMax.Un, null), (projet, 0, CardinaliteMax.N, null));
        Association("decoupe", (tache, 1, CardinaliteMax.Un, null), (phase, 0, CardinaliteMax.N, null));
        Association("responsable", (tache, 0, CardinaliteMax.Un, null), (agent, 0, CardinaliteMax.N, "responsable"));
        var membre = Association("membre_projet", (projet, 0, CardinaliteMax.N, null), (agent, 0, CardinaliteMax.N, null));
        membre.Attributs.Add(new Attribut { Id = Guid.CreateVersion7(), AssociationId = membre.Id, Nom = "role", NomTechnique = "role", TypeLogique = TypeLogique.Texte });
        Association("joint", (livrable, 0, CardinaliteMax.Un, null), (tache, 0, CardinaliteMax.N, null));
    }

    [Fact]
    public void Modele_sain_aucun_defaut()
    {
        ModeleSain();
        Controler().Should().BeEmpty();
    }

    [Fact]
    public void Modele_vide_aucun_defaut() => Controler().Should().BeEmpty();

    [Fact]
    public void Entite_sans_identifiant_seule_la_racine_est_signalee()
    {
        var m = Module("ref");
        var racine = Entite(m, "racine", identifiant: false);
        Entite(m, "enfant", racine);
        Entite(m, "adresse", stereotype: Stereotype.Valeur, identifiant: false);
        Entite(m, "nommable", stereotype: Stereotype.Interface, identifiant: false);

        Codes().Should().Equal((CodesDefautCoherence.EntiteSansIdentifiant, TypeElementModele.Entite, "racine"));
    }

    [Fact]
    public void Association_a_moins_de_deux_pattes()
    {
        var m = Module("ref");
        var a = Entite(m, "a");
        Association("vide");
        Association("seule", (a, 0, CardinaliteMax.N, null));

        Codes().Should().Equal(
            (CodesDefautCoherence.AssociationIncomplete, TypeElementModele.Association, "seule"),
            (CodesDefautCoherence.AssociationIncomplete, TypeElementModele.Association, "vide"));
        Controler()[0].Message.Should().Contain("1 patte");
    }

    [Fact]
    public void Cardinalites_un_un_croisees_et_minimum_invalide()
    {
        var m = Module("ref");
        var a = Entite(m, "a");
        var b = Entite(m, "b");
        Association("jumelle", (a, 1, CardinaliteMax.Un, null), (b, 1, CardinaliteMax.Un, null));
        Association("etrange", (a, 2, CardinaliteMax.N, null), (b, 0, CardinaliteMax.N, null));

        Codes().Should().Equal(
            (CodesDefautCoherence.Cardinalite, TypeElementModele.Patte, "etrange.a"),
            (CodesDefautCoherence.Cardinalite, TypeElementModele.Association, "jumelle"));
    }

    [Fact]
    public void Un_un_avec_un_cote_optionnel_est_valide()
    {
        var m = Module("ref");
        Association("dirige", (Entite(m, "a"), 0, CardinaliteMax.Un, null), (Entite(m, "b"), 1, CardinaliteMax.Un, null));
        Controler().Should().BeEmpty();
    }

    [Fact]
    public void Heritage_cyclique_de_longueur_trois_un_seul_defaut()
    {
        var m = Module("ref");
        var a = Entite(m, "c_a");
        var b = Entite(m, "b_b", a);
        var c = Entite(m, "a_c", b);
        a.EntiteParentId = c.Id;
        Entite(m, "fille", c);

        var defauts = Controler();
        defauts.Select(d => (d.Code, d.NomTechnique)).Should().Equal((CodesDefautCoherence.HeritageCyclique, "a_c"));
        defauts[0].Message.Should().Contain("a_c → b_b → c_a → a_c");
    }

    [Fact]
    public void Heritage_cyclique_direct_et_deux_cycles_distincts()
    {
        var m = Module("ref");
        var a = Entite(m, "a");
        var b = Entite(m, "b", a);
        a.EntiteParentId = b.Id;
        var x = Entite(m, "x");
        x.EntiteParentId = x.Id;

        Codes().Should().Equal(
            (CodesDefautCoherence.HeritageCyclique, TypeElementModele.Entite, "a"),
            (CodesDefautCoherence.HeritageCyclique, TypeElementModele.Entite, "x"));
    }

    [Fact]
    public void Conflit_de_tables_entre_modules_de_meme_schema_et_table_d_association()
    {
        var m1 = Module("ref");
        var m2 = Module("ref", 2);
        var pays = Entite(m1, "pays");
        Entite(m2, "pays");
        Entite(m1, "pays_ville");
        Association("pays_ville", (pays, 0, CardinaliteMax.N, null), (Entite(m1, "ville"), 0, CardinaliteMax.N, null));

        Codes().Should().BeEquivalentTo(new[]
        {
            (CodesDefautCoherence.ConflitTable, TypeElementModele.Association, "pays_ville"),
            (CodesDefautCoherence.ConflitTable, TypeElementModele.Entite, "pays"),
        });
    }

    [Fact]
    public void Conflit_de_colonnes_attribut_technique_cle_etrangere_et_heritage_tph()
    {
        var m = Module("ref");
        var client = Entite(m, "client");
        var commande = Entite(m, "commande");
        Attribut(commande, "client_id", type: TypeLogique.Uuid);
        Attribut(commande, "cree_le", type: TypeLogique.DateHeure);
        Attribut(commande, "xmin");
        var passe = Association("passe", (commande, 1, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null));
        var particulier = Entite(m, "particulier", client);
        Attribut(particulier, "libelle");

        var defauts = Controler();
        Codes().Should().BeEquivalentTo(new[]
        {
            (CodesDefautCoherence.ConflitColonne, TypeElementModele.Attribut, "cree_le"),
            (CodesDefautCoherence.ConflitColonne, TypeElementModele.Attribut, "xmin"),
            (CodesDefautCoherence.ConflitColonne, TypeElementModele.Patte, "passe.client"),
            (CodesDefautCoherence.ConflitColonne, TypeElementModele.Attribut, "libelle"),
        });
        defauts.Single(d => d.TypeElement == TypeElementModele.Patte).ElementId.Should().Be(passe.Pattes.Last().Id);
    }

    [Fact]
    public void Sans_audit_ni_suppression_les_noms_techniques_sont_libres_et_tpt_separe_les_colonnes()
    {
        var m = Module("ref");
        var e = Entite(m, "journal");
        e.AvecAudit = false;
        e.AvecSuppressionLogique = false;
        Attribut(e, "cree_le", type: TypeLogique.DateHeure);
        Attribut(e, "est_supprime", type: TypeLogique.Booleen);
        e.StrategieHeritage = StrategieHeritage.Tpt;
        var fille = Entite(m, "journal_detail", e);
        Attribut(fille, "libelle");

        Controler().Should().BeEmpty();
    }

    [Fact]
    public void Tpc_copie_les_colonnes_heritees_et_ignore_la_racine_abstraite()
    {
        var m = Module("ref");
        var racine = Entite(m, "personne");
        racine.StrategieHeritage = StrategieHeritage.Tpc;
        racine.EstAbstraite = true;
        Entite(m, "employe", racine);
        Attribut(Entite(m, "stagiaire", racine), "code");

        Codes().Should().Equal((CodesDefautCoherence.ConflitColonne, TypeElementModele.Attribut, "code"));
    }

    [Fact]
    public void Libelle_absent_pour_referentiel_et_entite_referencee_herite_accepte()
    {
        var m = Module("ref");
        Entite(m, "pays", stereotype: Stereotype.Referentiel, libelle: false);
        var client = Entite(m, "client", libelle: false);
        var mere = Entite(m, "mere");
        var fille = Entite(m, "fille", mere);
        var commande = Entite(m, "commande", libelle: false);
        Association("passe", (commande, 1, CardinaliteMax.Un, null), (client, 0, CardinaliteMax.N, null));
        Association("vise", (commande, 0, CardinaliteMax.Un, null), (fille, 0, CardinaliteMax.N, null));

        var defauts = Controler();
        Codes().Should().Equal(
            (CodesDefautCoherence.LibelleAbsent, TypeElementModele.Entite, "client"),
            (CodesDefautCoherence.LibelleAbsent, TypeElementModele.Entite, "pays"));
        defauts.Should().OnlyContain(d => d.Gravite == GraviteDefaut.Avertissement);
    }

    [Fact]
    public void Libelle_designant_un_attribut_etranger_est_absent()
    {
        var m = Module("ref");
        var pays = Entite(m, "pays", stereotype: Stereotype.Referentiel);
        pays.AttributLibelleId = Guid.CreateVersion7();

        Codes().Should().Equal((CodesDefautCoherence.LibelleAbsent, TypeElementModele.Entite, "pays"));
    }

    [Fact]
    public void Enumeration_vide()
    {
        var m = Module("ref");
        Enumeration(m, "statut");
        Enumeration(m, "niveau", "BAS");

        Codes().Should().Equal((CodesDefautCoherence.EnumerationVide, TypeElementModele.Enumeration, "statut"));
    }

    [Fact]
    public void Combinaison_sur_un_modele_sain_tri_par_gravite_code_puis_nom()
    {
        ModeleSain();
        var m = _modele.Modules.First();
        Enumeration(m, "vide");
        Entite(m, "orpheline", identifiant: false, libelle: false);
        Entite(m, "pays", stereotype: Stereotype.Referentiel, libelle: false);
        Association("bancale", (m.Entites.First(), 0, CardinaliteMax.N, null));

        var defauts = Controler();
        defauts.Select(d => d.Code).Should().Equal(
            CodesDefautCoherence.AssociationIncomplete,
            CodesDefautCoherence.EntiteSansIdentifiant,
            CodesDefautCoherence.EnumerationVide,
            CodesDefautCoherence.LibelleAbsent);
        Controler().Should().Equal(defauts, "le rapport est déterministe");
    }
}
