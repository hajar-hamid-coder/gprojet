using FluentAssertions;
using Gprojet.Backend.Entities.Planification;
using Gprojet.Backend.Services.Planification;

namespace Gprojet.Backend.Tests.Unitaires.Planification;

/// <summary>Calculs du mode Scrum (P16-T03) sur un sprint simulé, sans base : capacité, burndown, burnup, flux cumulé, vélocité, poker.</summary>
public sealed class CalculSprintTests
{
    private static readonly DateOnly[] Jours =
        [.. new[] { 1, 2, 3, 4, 5, 8, 9, 10, 11, 12 }.Select(j => new DateOnly(2027, 3, j))]; // 10 jours ouvrés

    private static DateOnly D(int jour) => new(2027, 3, jour);

    private static ChangementCategorie C(int jour, CategorieStatut c) => new(D(jour), c);

    // A 5 pts : en cours le 2, terminé le 4 ; B 3 pts : terminé le 8 ; C 8 pts : en cours le 3, terminé le 10 ;
    // D 2 pts embarqué le 5 (le périmètre grossit) : en cours le 8, terminé le 11.
    private static readonly TicketSprintHistorique[] Tickets =
    [
        new(5m, D(1), CategorieStatut.AFaire, [C(2, CategorieStatut.EnCours), C(4, CategorieStatut.Termine)]),
        new(3m, D(1), CategorieStatut.AFaire, [C(8, CategorieStatut.Termine)]),
        new(8m, D(1), CategorieStatut.AFaire, [C(3, CategorieStatut.EnCours), C(10, CategorieStatut.Termine)]),
        new(2m, D(5), CategorieStatut.AFaire, [C(8, CategorieStatut.EnCours), C(11, CategorieStatut.Termine)]),
    ];

    [Fact]
    public void Burndown_burnup_et_flux_cumule_du_sprint_simule_jour_par_jour()
    {
        var suivi = CalculSprint.Suivre(Jours, Tickets, DateOnly.MaxValue);

        suivi.Should().HaveCount(10);
        // (jour, idéal, périmètre, à faire, en cours, terminé, restant)
        suivi.Select(j => (j.Jour.Day, j.Ideal, j.Portee, j.AFaire, j.EnCours, j.Termine, j.Restant)).Should().Equal(
            (1, 16m, 16m, 16m, 0m, 0m, 16m),
            (2, 14.22m, 16m, 11m, 5m, 0m, 16m),
            (3, 12.44m, 16m, 3m, 13m, 0m, 16m),
            (4, 10.67m, 16m, 3m, 8m, 5m, 11m),
            (5, 8.89m, 18m, 5m, 8m, 5m, 13m),
            (8, 7.11m, 18m, 0m, 10m, 8m, 10m),
            (9, 5.33m, 18m, 0m, 10m, 8m, 10m),
            (10, 3.56m, 18m, 0m, 2m, 16m, 2m),
            (11, 1.78m, 18m, 0m, 0m, 18m, 0m),
            (12, 0m, 18m, 0m, 0m, 18m, 0m));
    }

    [Fact]
    public void Les_jours_a_venir_n_ont_pas_de_mesure_mais_gardent_la_ligne_ideale()
    {
        var suivi = CalculSprint.Suivre(Jours, Tickets, D(10));

        suivi.Where(j => j.Portee is not null).Select(j => j.Jour.Day).Should().Equal(1, 2, 3, 4, 5, 8, 9, 10);
        suivi.Where(j => j.Jour > D(10)).Should().OnlyContain(j => j.Portee == null && j.Termine == null && j.Restant == null);
        suivi[^1].Ideal.Should().Be(0m);
    }

    [Fact]
    public void Capacite_du_sprint_est_la_somme_des_disponibilites()
    {
        CalculSprint.Capacite([8.5m, 10m, 7.5m]).Should().Be(26m);
        CalculSprint.Capacite([]).Should().Be(0m);
    }

    [Fact]
    public void Disponibilite_par_defaut_retire_les_absences_ouvrees_du_sprint()
    {
        // 10 jours ouvrés ; 3-4 mars absent (2) ; demi-journée le 9 (0,5) ; absence hors sprint et week-end (6-7) sans effet.
        var absences = new (DateOnly, DateOnly, bool)[] { (D(3), D(4), false), (D(9), D(9), true), (D(6), D(7), false), (new DateOnly(2027, 2, 1), new DateOnly(2027, 2, 5), false) };

        CalculSprint.DisponibiliteParDefaut(Jours, absences).Should().Be(7.5m);
        CalculSprint.DisponibiliteParDefaut(Jours, []).Should().Be(10m);
    }

    [Fact]
    public void Velocite_est_la_moyenne_des_trois_derniers_sprints_clotures()
    {
        CalculSprint.Velocite([20m, 30m, 25m, 35m]).Should().Be(30m);
        CalculSprint.Velocite([8m, 13m]).Should().Be(10.5m);
        CalculSprint.Velocite([]).Should().Be(0m);
    }

    [Fact]
    public void Statistiques_des_votes_du_poker()
    {
        CalculSprint.StatistiquesVotes([3m, 5m, 5m, 8m]).Should().Be((3m, 8m, 5.3m, 5m));
        CalculSprint.StatistiquesVotes([13m, 1m, 2m]).Should().Be((1m, 13m, 5.3m, 2m));
        CalculSprint.StatistiquesVotes([]).Should().BeNull();
    }
}
