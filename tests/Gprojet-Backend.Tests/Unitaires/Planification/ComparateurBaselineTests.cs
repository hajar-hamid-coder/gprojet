using FluentAssertions;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>
/// Comparaison baseline / planifié / réel (P6-T09, H-105), sans base. Calendrier lun.–ven. sans férié, jours de mars 2091 :
/// lun. 5 (index 0), mar. 6 (1), mer. 7 (2), jeu. 8 (3), ven. 9 (4), lun. 12 (5), mar. 13 (6), mer. 14 (7). Écart = index(actuel) − index(baseline).
/// </summary>
public sealed class ComparateurBaselineTests
{
    private static readonly DateOnly Origine = new(2091, 3, 5);
    private static readonly Phase P1 = new() { Id = Guid.NewGuid(), Nom = "Conception" };
    private static readonly Phase P2 = new() { Id = Guid.NewGuid(), Nom = "Réalisation" };

    private static DateOnly J(int jour) => new(2091, 3, jour);

    private static Tache T(string code, Phase phase, int? debut, int? fin, decimal? charge) => new()
    {
        Id = Guid.NewGuid(),
        PhaseId = phase.Id,
        CodeWbs = code,
        Titre = "Tâche " + code,
        DateDebutPrevue = debut is null ? null : J(debut.Value),
        DateFinPrevue = fin is null ? null : J(fin.Value),
        ChargeEstimeeH = charge,
    };

    private static BaselineTache Photo(Tache t, int debut, int fin, decimal charge) =>
        new() { TacheId = t.Id, Tache = t, DateDebut = J(debut), DateFin = J(fin), ChargeH = charge };

    private static ComparaisonBaseline Comparer(IReadOnlyList<BaselineTache> lignes, IReadOnlyList<Tache> courantes)
    {
        var calendrier = new CalendrierOuvre(Origine, [1, 2, 3, 4, 5], new HashSet<DateOnly>());
        return ComparateurBaseline.Comparer(lignes, courantes, [P1, P2], (de, vers) => calendrier.Index(vers) - calendrier.Index(de));
    }

    [Fact]
    public void Glissement_ajout_suppression_et_reel_donnent_les_ecarts_calcules_a_la_main()
    {
        // Photo : A 5–6 16 h ; B 7–8 16 h ; D 9–9 8 h (P1) ; C 12–12 8 h (P2).
        var a = T("1.1", P1, 5, 6, 16m);
        var b = T("1.2", P1, 7, 8, 16m);
        var d = T("1.3", P1, 9, 9, 8m);
        var c = T("2.1", P2, 12, 12, 8m);
        var lignes = new[] { Photo(a, 5, 6, 16m), Photo(b, 7, 8, 16m), Photo(d, 9, 9, 8m), Photo(c, 12, 12, 8m) };

        // Depuis : B glisse en 12–13 et passe à 40 h ; D supprimée ; E ajoutée 5–5 8 h ; C commencée le 13 (reste 4 h), finie le 14.
        var bActuelle = T("1.2", P1, 12, 13, 40m);
        bActuelle.Id = b.Id;
        var e = T("1.4", P1, 5, 5, 8m);
        var cActuelle = T("2.1", P2, 12, 12, 8m);
        cActuelle.Id = c.Id;
        cActuelle.DateDebutReelle = J(13);
        cActuelle.DateFinReelle = J(14);
        cActuelle.ResteAFaireH = 4m;
        var aActuelle = T("1.1", P1, 5, 6, 16m);
        aActuelle.Id = a.Id;

        var r = Comparer(lignes, [aActuelle, bActuelle, e, cActuelle]);

        r.Taches.Select(t => t.CodeWbs).Should().Equal("1.1", "1.2", "1.4", "2.1", "1.3");
        var parCode = r.Taches.ToDictionary(t => t.CodeWbs!);
        parCode["1.1"].Should().Match<LigneComparaison>(t => t.Etat == EtatComparaison.Presente && t.EcartDebutJ == 0 && t.EcartFinJ == 0 && t.EcartChargeH == 0m);
        // B : début 7 → 12 = index 2 → 5 = +3 ; fin 8 → 13 = 3 → 6 = +3 ; charge 40 − 16.
        parCode["1.2"].Should().Match<LigneComparaison>(t => t.EcartDebutJ == 3 && t.EcartFinJ == 3 && t.EcartChargeH == 24m);
        parCode["1.4"].Should().Match<LigneComparaison>(t => t.Etat == EtatComparaison.Ajoutee && t.Baseline == null && t.EcartFinJ == null);
        parCode["1.3"].Should().Match<LigneComparaison>(t => t.Etat == EtatComparaison.Supprimee && t.Prevu == null && t.EcartFinJ == null && t.ResteH == null);
        // C : réel début 13 vs baseline 12 = +1 ; fin réelle 14 vs 12 = +2.
        parCode["2.1"].Should().Match<LigneComparaison>(t => t.EcartDebutJ == 0 && t.EcartDebutReelJ == 1 && t.EcartFinReelleJ == 2 && t.ResteH == 4m);

        // P1 photo : début 5, fin 9, charge 40 ; actuel (A, B, E) : début 5, fin 13, charge 16 + 40 + 8 = 64 → fin +2 (index 4 → 6), charge +24.
        r.Phases.Select(p => p.Libelle).Should().Equal("Conception", "Réalisation");
        var p1 = r.Phases[0];
        p1.Baseline.Should().Be(new PhotoPlanning(J(5), J(9), 40m));
        p1.Prevu.Should().Be(new PhotoPlanning(J(5), J(13), 64m));
        (p1.EcartDebutJ, p1.EcartFinJ, p1.EcartChargeH).Should().Be((0, 2, 24m));
        p1.FinReelle.Should().BeNull("aucune de ses tâches actuelles n'est terminée");
        var p2 = r.Phases[1];
        (p2.EcartDebutJ, p2.EcartFinJ, p2.EcartChargeH, p2.EcartDebutReelJ, p2.EcartFinReelleJ).Should().Be((0, 0, 0m, 1, 2));
    }

    [Fact]
    public void Sans_ecart_toutes_les_valeurs_sont_nulles_et_une_baseline_vide_ne_donne_que_des_ajouts()
    {
        var a = T("1.1", P1, 5, 6, 16m);
        var r = Comparer([Photo(a, 5, 6, 16m)], [a]);
        r.Taches.Single().Should().Match<LigneComparaison>(t => t.EcartDebutJ == 0 && t.EcartFinJ == 0 && t.EcartChargeH == 0m);
        r.Phases.Single().Should().Match<LigneComparaison>(t => t.EcartDebutJ == 0 && t.EcartFinJ == 0 && t.EcartChargeH == 0m);

        Comparer([], [a]).Taches.Single().Etat.Should().Be(EtatComparaison.Ajoutee);
    }
}
