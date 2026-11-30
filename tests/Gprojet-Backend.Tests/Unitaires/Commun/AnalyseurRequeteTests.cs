using FluentAssertions;
using Gprojet.Backend.Contracts.Commun;
using Gprojet.Backend.Entities.Commun;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Entities.Projets;
using Gprojet.Backend.Services.Commun.Vues;

namespace Gprojet.Backend.Tests.Unitaires.Commun;

/// <summary>Langage de filtre des vues (P17-T02), sans base : analyseur (requêtes valides et invalides, position de l'erreur) et prédicat produit.</summary>
[Trait("Category", "Unitaire")]
public sealed class AnalyseurRequeteTests
{
    private static readonly Guid Moi = Guid.NewGuid();
    private static readonly DateOnly Jour = new(2032, 5, 10);

    private static Func<Ticket, bool> Ticket(string requete) =>
        ConstructeurPredicat.Construire<Ticket>(AnalyseurRequete.Analyser(CibleVue.Ticket, requete), Moi, Jour).Compile();

    private static Ticket T(string statut = "EN_COURS", Priorite priorite = Priorite.Normale, Severite? severite = null, Guid? assigne = null,
        bool bloquant = false, DateOnly? echeance = null, string titre = "Corriger le formulaire", CategorieStatut categorie = CategorieStatut.EnCours) =>
        new()
        {
            Numero = "T-1", Titre = titre, Priorite = priorite, Severite = severite, AssigneId = assigne, EstBloquant = bloquant, DateEcheance = echeance,
            Statut = new StatutWorkflow { Code = statut, Categorie = categorie },
        };

    private static ErreurRequeteException Refuse(string requete, CibleVue cible = CibleVue.Ticket) =>
        FluentActions.Invoking(() => AnalyseurRequete.Analyser(cible, requete)).Should().Throw<ErreurRequeteException>().Which;

    [Fact]
    public void Exemple_du_cahier_statut_egal_et_priorite_au_moins_haute()
    {
        var f = Ticket("statut = EN_COURS ET priorite >= HAUTE");

        f(T(priorite: Priorite.Haute)).Should().BeTrue();
        f(T(priorite: Priorite.Critique)).Should().BeTrue();
        f(T(priorite: Priorite.Normale)).Should().BeFalse();
        f(T(statut: "A_FAIRE", priorite: Priorite.Critique)).Should().BeFalse();
    }

    [Theory]
    [InlineData("priorite < HAUTE", false, true, false)]
    [InlineData("priorite <= HAUTE", true, true, false)]
    [InlineData("priorite > HAUTE", false, false, true)]
    [InlineData("priorite != HAUTE", false, true, true)]
    [InlineData("priorite DANS (BASSE, critique)", false, false, true)]
    [InlineData("priorite = haute", true, false, false)]
    public void Enumeration_compare_dans_l_ordre_de_declaration(string requete, bool haute, bool normale, bool critique)
    {
        var f = Ticket(requete);

        f(T(priorite: Priorite.Haute)).Should().Be(haute);
        f(T(priorite: Priorite.Normale)).Should().Be(normale);
        f(T(priorite: Priorite.Critique)).Should().Be(critique);
    }

    [Fact]
    public void Et_precede_Ou_et_les_parentheses_regroupent()
    {
        var sansParentheses = Ticket("statut = A_FAIRE OU priorite = HAUTE ET est_bloquant = VRAI");
        var avec = Ticket("(statut = A_FAIRE OU priorite = HAUTE) ET est_bloquant = VRAI");

        sansParentheses(T(statut: "A_FAIRE")).Should().BeTrue("ET lie plus fort : A_FAIRE suffit");
        avec(T(statut: "A_FAIRE")).Should().BeFalse("le groupe doit en plus être bloquant");
        avec(T(statut: "A_FAIRE", bloquant: true)).Should().BeTrue();
    }

    [Fact]
    public void Non_inverse_et_les_mots_cles_sont_insensibles_a_la_casse()
    {
        var f = Ticket("non statut = termine et titre contient \"FORMULAIRE\"");

        f(T()).Should().BeTrue("la comparaison de texte ignore la casse");
        f(T(statut: "TERMINE")).Should().BeFalse();
    }

    [Fact]
    public void Moi_vide_et_aujourdhui()
    {
        var f = Ticket("assigne = MOI ET date_echeance < AUJOURDHUI");
        var g = Ticket("assigne = VIDE");

        f(T(assigne: Moi, echeance: Jour.AddDays(-1))).Should().BeTrue();
        f(T(assigne: Moi, echeance: Jour)).Should().BeFalse();
        f(T(assigne: Guid.NewGuid(), echeance: Jour.AddDays(-1))).Should().BeFalse();
        f(T(assigne: Moi)).Should().BeFalse("une échéance absente n'est jamais antérieure");
        g(T()).Should().BeTrue();
        g(T(assigne: Moi)).Should().BeFalse();
    }

    [Fact]
    public void Dates_nombres_et_booleens()
    {
        Ticket("date_echeance >= 2032-05-01 ET date_echeance <= 2032-05-31")(T(echeance: new DateOnly(2032, 5, 10))).Should().BeTrue();
        Ticket("est_bloquant = FAUX")(T()).Should().BeTrue();
        var projet = ConstructeurPredicat.Construire<Projet>(AnalyseurRequete.Analyser(CibleVue.Projet, "avancement >= 12.5 ET statut = EN_COURS"), Moi, Jour).Compile();
        projet(new Projet { AvancementPct = 20, Statut = StatutProjet.EnCours }).Should().BeTrue();
        projet(new Projet { AvancementPct = 12, Statut = StatutProjet.EnCours }).Should().BeFalse();
    }

    [Fact]
    public void Severite_absente_ne_correspond_a_aucune_comparaison_ordonnee()
    {
        var f = Ticket("severite >= MAJEURE");

        f(T(severite: Severite.Bloquante)).Should().BeTrue();
        f(T(severite: Severite.Mineure)).Should().BeFalse();
        f(T()).Should().BeFalse();
    }

    [Fact]
    public void Texte_entre_guillemets_peut_contenir_mots_reserves_et_guillemets()
    {
        Ticket("titre = \"a ET b\"")(T(titre: "a et b")).Should().BeTrue();
        Ticket("titre = \"dit \"\"oui\"\"\"")(T(titre: "dit \"oui\"")).Should().BeTrue();
    }

    [Theory]
    [InlineData("", 1, "vide")]
    [InlineData("   ", 1, "vide")]
    [InlineData("couleur = rouge", 1, "Champ inconnu")]
    [InlineData("statut = EN_COURS ET couleur = 1", 22, "Champ inconnu")]
    [InlineData("statut", 7, "opérateur")]
    [InlineData("statut CONTIENT X ET", 21, "nom de champ")]
    [InlineData("priorite = URGENTE", 12, "Valeurs : BASSE, NORMALE, HAUTE, CRITIQUE")]
    [InlineData("priorite CONTIENT HAUTE", 10, "ne s'applique pas")]
    [InlineData("est_bloquant < VRAI", 14, "ne s'applique pas")]
    [InlineData("est_bloquant = PEUT_ETRE", 16, "VRAI ou FAUX")]
    [InlineData("date_echeance = 2032-13-45", 17, "AAAA-MM-JJ")]
    [InlineData("date_echeance = 10/05/2032", 19, "Caractère inattendu")]
    [InlineData("assigne = 42", 11, "MOI ou VIDE")]
    [InlineData("titre = ET", 9, "mot réservé")]
    [InlineData("titre = \"ouvert", 9, "Guillemet fermant")]
    [InlineData("statut ! EN_COURS", 8, "doit être suivi")]
    [InlineData("statut = EN_COURS; DROP TABLE agent", 18, "Caractère inattendu")]
    [InlineData("(statut = EN_COURS", 19, "Parenthèse fermante")]
    [InlineData("statut = EN_COURS )", 19, "inattendu")]
    [InlineData("statut = EN_COURS statut = X", 19, "inattendu")]
    [InlineData("priorite DANS HAUTE", 15, "« ( » attendue")]
    [InlineData("priorite DANS (HAUTE", 21, "« , » ou « ) »")]
    public void Requete_invalide_refusee_avec_message_et_position(string requete, int position, string extrait)
    {
        var erreur = Refuse(requete);

        erreur.Position.Should().Be(position, erreur.Message);
        erreur.Message.Should().Contain(extrait);
        erreur.Message.Should().EndWith($"(position {position}).");
    }

    [Fact]
    public void Avancement_non_numerique_refuse()
    {
        Refuse("avancement = beaucoup", CibleVue.Projet).Message.Should().Contain("n'est pas un nombre");
    }

    [Fact]
    public void Champs_propres_a_chaque_cible()
    {
        Refuse("est_bloquant = VRAI", CibleVue.Projet).Message.Should().Contain("Champ inconnu");
        FluentActions.Invoking(() => AnalyseurRequete.Analyser(CibleVue.Tache, "est_critique = VRAI ET categorie = TERMINE")).Should().NotThrow();
    }

    [Fact]
    public void Limites_longueur_conditions_profondeur_et_valeurs()
    {
        Refuse(new string('a', LimitesVue.RequeteMax + 1)).Position.Should().Be(LimitesVue.RequeteMax + 1);
        Refuse(string.Join(" ET ", Enumerable.Repeat("est_bloquant = VRAI", LimitesVue.ConditionsMax + 1))).Message.Should().Contain("Trop de conditions");
        AnalyseurRequete.Analyser(CibleVue.Ticket, string.Join(" ET ", Enumerable.Repeat("est_bloquant = VRAI", LimitesVue.ConditionsMax))).Should().NotBeNull();

        var tropProfond = new string('(', LimitesVue.ProfondeurMax + 1) + "est_bloquant = VRAI" + new string(')', LimitesVue.ProfondeurMax + 1);
        Refuse(tropProfond).Message.Should().Contain("Imbrication");
        Refuse(string.Concat(Enumerable.Repeat("NON ", LimitesVue.ProfondeurMax + 1)) + "est_bloquant = VRAI").Message.Should().Contain("Imbrication");

        Refuse($"statut DANS ({string.Join(",", Enumerable.Range(0, LimitesVue.ValeursMax + 1))})").Message.Should().Contain("Trop de valeurs");
        Refuse($"titre = \"{new string('x', LimitesVue.ValeurTexteMax + 1)}\"").Message.Should().Contain("trop longue");
    }

    [Fact]
    public void Les_valeurs_sont_des_constantes_jamais_du_code_une_injection_reste_un_simple_texte()
    {
        var texte = "x' OR 1=1; DROP TABLE agent --";
        var noeud = AnalyseurRequete.Analyser(CibleVue.Ticket, $"titre = \"{texte}\"");

        noeud.Should().BeOfType<NoeudRequete.Comparaison>().Which.Valeurs.Should().Equal(texte);
        Ticket($"titre = \"{texte}\"")(T(titre: "autre")).Should().BeFalse();
    }

    [Fact]
    public void Chaque_champ_du_catalogue_pointe_une_propriete_reelle_et_les_enums_sont_declarees()
    {
        foreach (var (cible, type) in new[] { (CibleVue.Projet, typeof(Projet)), (CibleVue.Tache, typeof(Tache)), (CibleVue.Ticket, typeof(Ticket)) })
        {
            foreach (var champ in CatalogueChamps.Pour(cible))
            {
                var courant = type;
                foreach (var nom in champ.Propriete.Split('.'))
                {
                    var p = courant.GetProperty(nom);
                    p.Should().NotBeNull($"{cible}.{champ.Nom} -> {champ.Propriete}");
                    courant = p!.PropertyType;
                }

                if (champ.Type == TypeChamp.Enum)
                {
                    (Nullable.GetUnderlyingType(courant) ?? courant).Should().Be(champ.TypeEnum);
                }
            }
        }
    }
}
