using FluentAssertions;
using Gprojet.Backend.Common;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>
/// Moteur du chemin critique (P6-T06, H-099), sans base : trois réseaux de référence calculés à la main. Notation : [ES, EF) et
/// [LS, LF) en index de jours ouvrés, fins exclusives ; MT = marge totale = LS − ES ; ML = marge libre.
/// </summary>
public sealed class MoteurCpmTests
{
    private static readonly Dictionary<string, Guid> Ids = [];
    private static readonly string[] CheminCritique = ["A", "B", "C", "E", "F", "J", "L", "N"];

    private static Guid Id(string nom)
    {
        lock (Ids)
        {
            return Ids.TryGetValue(nom, out var id) ? id : Ids[nom] = Guid.NewGuid();
        }
    }

    private static ActiviteCpm Act(string nom, decimal travail, decimal capacite = 1m, Dictionary<int, decimal>? capacites = null, int? debut = null, int? fin = null) =>
        new(Id(nom), travail, capacite, capacites, debut, fin);

    private static LienCpm Fd(string p, string s, int delai = 0) => new(Id(p), Id(s), TypeLienDependance.FinDebut, delai);

    private static void Verifier(ResultatCpm r, string nom, int es, int ef, int ls, int lf, int mt, int ml, bool critique) =>
        r.Activites[Id(nom)].Should().Be(new ResultatActiviteCpm(Id(nom), es, ef, ls, lf, mt, ml, critique), nom);

    /// <summary>
    /// Réseau 1 — classique de manuel : projet « Reliable Construction » (Hillier &amp; Lieberman, Introduction to Operations Research,
    /// chap. gestion de projet PERT/CPM), durées en semaines, tous liens FD sans délai.
    /// A excavation 2 ; B fondations 4 (A) ; C gros œuvre 10 (B) ; D toiture 6 (C) ; E plomberie ext. 4 (C) ; F plomberie int. 5 (E) ;
    /// G bardage 7 (D) ; H peinture ext. 9 (E, G) ; I électricité 7 (C) ; J cloisons 8 (F, I) ; K sols 4 (J) ; L peinture int. 5 (J) ;
    /// M finitions ext. 2 (H) ; N finitions int. 6 (K, L).
    /// Passe avant : A [0,2) ; B [2,6) ; C [6,16) ; D [16,22) ; E [16,20) ; I [16,23) ; G [22,29) ; F [20,25) ;
    /// H = max(EF E 20, EF G 29) → [29,38) ; J = max(EF F 25, EF I 23) → [25,33) ; M [38,40) ; K [33,37) ; L [33,38) ;
    /// N = max(37, 38) → [38,44). Fin du projet 44 semaines (résultat du manuel).
    /// Passe arrière (LF de départ 44) : N [38,44) ; M [42,44) ; L LF = LS N 38 → [33,38) ; K [34,38) ; J LF = min(LS K 34, LS L 33) = 33
    /// → [25,33) ; H LF = LS M 42 → [33,42) ; G LF = LS H 33 → [26,33) ; F LF = LS J 25 → [20,25) ; I [18,25) ;
    /// E LF = min(LS H 33, LS F 20) = 20 → [16,20) ; D LF = LS G 26 → [20,26) ; C LF = min(LS D 20, LS E 16, LS I 18) = 16 → [6,16) ;
    /// B [2,6) ; A [0,2).
    /// Marges totales : D 4, G 4, H 4, I 2, K 1, M 4, les autres 0 → chemin critique A-B-C-E-F-J-L-N (celui du manuel).
    /// Marges libres : I = ES J 25 − EF I 23 = 2 ; K = ES N 38 − EF K 37 = 1 ; M = fin 44 − EF M 40 = 4 ; D = ES G 22 − 22 = 0 ;
    /// G = ES H 29 − 29 = 0 ; H = ES M 38 − 38 = 0 : la marge de D, G, H est partagée le long de la chaîne D-G-H-M.
    /// </summary>
    private static (List<ActiviteCpm> Activites, List<LienCpm> Liens) Reliable(decimal dureeC = 10) =>
    (
        [Act("A", 2), Act("B", 4), Act("C", dureeC), Act("D", 6), Act("E", 4), Act("F", 5), Act("G", 7), Act("H", 9), Act("I", 7),
         Act("J", 8), Act("K", 4), Act("L", 5), Act("M", 2), Act("N", 6)],
        [Fd("A", "B"), Fd("B", "C"), Fd("C", "D"), Fd("C", "E"), Fd("C", "I"), Fd("E", "F"), Fd("D", "G"), Fd("E", "H"), Fd("G", "H"),
         Fd("F", "J"), Fd("I", "J"), Fd("J", "K"), Fd("J", "L"), Fd("H", "M"), Fd("K", "N"), Fd("L", "N")]
    );

    [Fact]
    public void Reseau_1_manuel_Reliable_Construction()
    {
        var (activites, liens) = Reliable();
        var r = MoteurCpm.Calculer(activites, liens);

        r.FinProjet.Should().Be(44);
        Verifier(r, "A", 0, 2, 0, 2, 0, 0, true);
        Verifier(r, "B", 2, 6, 2, 6, 0, 0, true);
        Verifier(r, "C", 6, 16, 6, 16, 0, 0, true);
        Verifier(r, "D", 16, 22, 20, 26, 4, 0, false);
        Verifier(r, "E", 16, 20, 16, 20, 0, 0, true);
        Verifier(r, "F", 20, 25, 20, 25, 0, 0, true);
        Verifier(r, "G", 22, 29, 26, 33, 4, 0, false);
        Verifier(r, "H", 29, 38, 33, 42, 4, 0, false);
        Verifier(r, "I", 16, 23, 18, 25, 2, 2, false);
        Verifier(r, "J", 25, 33, 25, 33, 0, 0, true);
        Verifier(r, "K", 33, 37, 34, 38, 1, 1, false);
        Verifier(r, "L", 33, 38, 33, 38, 0, 0, true);
        Verifier(r, "M", 38, 40, 42, 44, 4, 4, false);
        Verifier(r, "N", 38, 44, 38, 44, 0, 0, true);
    }

    [Fact]
    public void Reseau_1_glissement_de_3_jours_d_une_tache_critique_repousse_la_fin_de_3()
    {
        var (activites, liens) = Reliable(dureeC: 13);
        var r = MoteurCpm.Calculer(activites, liens);

        r.FinProjet.Should().Be(47);
        r.Activites.Values.Where(a => a.EstCritique).Select(a => a.Id).Should()
            .BeEquivalentTo(CheminCritique.Select(Id));
    }

    /// <summary>
    /// Réseau 2 — les quatre types de liens et des délais (dont une avance) :
    /// A 4 ; B 3, DD depuis A +2 ; C 5, FD depuis A −1 ; D 2, FF depuis B +1 ; E 3, DF depuis C +4 ; F 2, FD depuis C, D et E.
    /// Passe avant : A [0,4) ; B : ES ≥ ES A + 2 = 2 → [2,5) ; C : ES ≥ EF A − 1 = 3 → [3,8) ; D : EF ≥ EF B + 1 = 6 → [4,6) ;
    /// E : EF ≥ ES C + 4 = 7 → [4,7) ; F : ES ≥ max(EF C 8, EF D 6, EF E 7) = 8 → [8,10). Fin 10.
    /// Passe arrière : F [8,10) ; E : LF ≤ LS F 8 → [5,8) ; D : LF ≤ 8 → [6,8) ;
    /// C : LF ≤ LS F 8 et LS ≤ LF E − 4 = 4 ; LS = 8 − 5 = 3 ≤ 4 → [3,8) ; B : LF ≤ LF D − 1 = 7 → [4,7) ;
    /// A : LS ≤ LS B − 2 = 2 et LF ≤ LS C + 1 = 4 → [0,4).
    /// MT : A 0, B 2, C 0, D 2, E 1, F 0 → critique A-C-F.
    /// ML : A = min(ES B − 2 − ES A, ES C + 1 − EF A) = min(0, 0) = 0 ; B = EF D − 1 − EF B = 0 ; C = min(ES F − EF C, EF E − 4 − ES C) = 0 ;
    /// D = ES F − EF D = 2 ; E = ES F − EF E = 1 ; F = 10 − 10 = 0.
    /// </summary>
    [Fact]
    public void Reseau_2_liens_FD_DD_FF_DF_et_delais()
    {
        var r = MoteurCpm.Calculer(
            [Act("A", 4), Act("B", 3), Act("C", 5), Act("D", 2), Act("E", 3), Act("F", 2)],
            [
                new LienCpm(Id("A"), Id("B"), TypeLienDependance.DebutDebut, 2),
                Fd("A", "C", -1),
                new LienCpm(Id("B"), Id("D"), TypeLienDependance.FinFin, 1),
                new LienCpm(Id("C"), Id("E"), TypeLienDependance.DebutFin, 4),
                Fd("C", "F"), Fd("D", "F"), Fd("E", "F"),
            ]);

        r.FinProjet.Should().Be(10);
        Verifier(r, "A", 0, 4, 0, 4, 0, 0, true);
        Verifier(r, "B", 2, 5, 4, 7, 2, 0, false);
        Verifier(r, "C", 3, 8, 3, 8, 0, 0, true);
        Verifier(r, "D", 4, 6, 6, 8, 2, 2, false);
        Verifier(r, "E", 4, 7, 5, 8, 1, 1, false);
        Verifier(r, "F", 8, 10, 8, 10, 0, 0, true);
    }

    /// <summary>
    /// Réseau 3 — capacités, absence, jalons, sur le calendrier : origine lundi 1er mars 2027, mercredi 3 mars férié, d'où les index
    /// 0 = lun. 1, 1 = mar. 2, 2 = jeu. 4, 3 = ven. 5, 4 = lun. 8, 5 = mar. 9, 6 = mer. 10.
    /// A 2 j ; B 1,5 j après A (FD), responsable absent le jour 2 ; C jalon après B ; D 3 j à mi-temps (capacité 0,5) sans prédécesseur ;
    /// E jalon de fin après C et D.
    /// Passe avant : A [0,2) ; B : ES ≥ 2, jour 2 d'absence → ES 3, 1 + 0,5 → [3,5) ; C [5,5) ; D : 6 jours à 0,5 → [0,6) ;
    /// E : max(5, 6) → [6,6). Fin 6 = index du mercredi 10 mars.
    /// Passe arrière : E [6,6) ; C [6,6) ; D [0,6) ; B : LF ≤ LS C 6, 1,5 j en remontant : jours 5 et 4 → [4,6) ; A : LF ≤ 4 → [2,4).
    /// MT : A 2, B 1, C 1, D 0, E 0 → critique D-E. ML : A = ES B 3 − EF A 2 = 1 ; B = ES C 5 − 5 = 0 ; C = ES E 6 − 5 = 1 ; D 0 ; E 0.
    /// </summary>
    [Fact]
    public void Reseau_3_capacite_absence_jalons_et_calendrier()
    {
        var r = MoteurCpm.Calculer(
            [Act("A", 2), Act("B", 1.5m, capacites: new() { [2] = 0m }), Act("C", 0), Act("D", 3, capacite: 0.5m), Act("E", 0)],
            [Fd("A", "B"), Fd("B", "C"), Fd("C", "E"), Fd("D", "E")]);

        r.FinProjet.Should().Be(6);
        Verifier(r, "A", 0, 2, 2, 4, 2, 1, false);
        Verifier(r, "B", 3, 5, 4, 6, 1, 0, false);
        Verifier(r, "C", 5, 5, 6, 6, 1, 1, false);
        Verifier(r, "D", 0, 6, 0, 6, 0, 0, true);
        Verifier(r, "E", 6, 6, 6, 6, 0, 0, true);

        var calendrier = new CalendrierOuvre(new DateOnly(2027, 3, 1), [1, 2, 3, 4, 5], new HashSet<DateOnly> { new(2027, 3, 3) });
        Enumerable.Range(0, 7).Select(calendrier.Jour).Should().Equal(
            new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 2), new DateOnly(2027, 3, 4), new DateOnly(2027, 3, 5),
            new DateOnly(2027, 3, 8), new DateOnly(2027, 3, 9), new DateOnly(2027, 3, 10));
        calendrier.Jour(r.Activites[Id("E")].DebutTot).Should().Be(new DateOnly(2027, 3, 10));
        calendrier.Index(new DateOnly(2027, 3, 3)).Should().Be(2, "un jour férié se ramène au jour ouvré suivant");
        calendrier.Index(new DateOnly(2027, 3, 6)).Should().Be(4, "un samedi se ramène au lundi");
        calendrier.Index(new DateOnly(2027, 2, 26)).Should().Be(-1);
        calendrier.Jour(-1).Should().Be(new DateOnly(2027, 2, 26));
    }

    [Fact]
    public void Dates_reelles_imposees()
    {
        // A réalisée sur [0,5) au lieu de 2 jours (durée réelle conservée en passe arrière) ; B 3 j après A ; C 9 j en parallèle fixe la fin à 9.
        var r = MoteurCpm.Calculer(
            [Act("A", 2, debut: 0, fin: 5), Act("B", 3), Act("C", 9)],
            [Fd("A", "B")]);

        r.FinProjet.Should().Be(9);
        Verifier(r, "A", 0, 5, 1, 6, 1, 0, false);
        Verifier(r, "B", 5, 8, 6, 9, 1, 1, false);

        var enRetard = MoteurCpm.Calculer([Act("A", 2, debut: 3), Act("B", 1, debut: 0, fin: 1)], [Fd("B", "A")]);
        enRetard.Activites[Id("A")].DebutTot.Should().Be(3, "un début réel n'est pas déplacé par ses prédécesseurs");
    }

    [Fact]
    public void Un_cycle_est_refuse()
    {
        var calcul = () => MoteurCpm.Calculer([Act("A", 1), Act("B", 1)], [Fd("A", "B"), Fd("B", "A")]);
        calcul.Should().Throw<RegleMetierException>();
    }

    [Fact]
    public void Reseau_vide()
    {
        MoteurCpm.Calculer([], []).FinProjet.Should().Be(0);
    }
}
