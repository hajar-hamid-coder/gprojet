using FluentAssertions;
using Gprojet.Backend.Entities.Deploiement;
using Gprojet.Backend.Services.Deploiement;

namespace Gprojet.Backend.Tests.Unitaires.Deploiement;

/// <summary>Indicateurs DORA (P13-T05) : valeurs exactes sur un historique simulé, au 31 mars 2026 12:00 UTC.</summary>
public sealed class CalculateurDoraTests
{
    private static readonly DateTimeOffset Maintenant = new(2026, 3, 31, 12, 0, 0, TimeSpan.Zero);

    private static ExecutionDeploiement E(StatutDeploiement statut, string debut, string fin, bool rollback = false) => new()
    {
        Id = Guid.CreateVersion7(),
        Version = "v",
        Statut = statut,
        DebutLe = DateTimeOffset.Parse(debut + "Z", System.Globalization.CultureInfo.InvariantCulture),
        FinLe = DateTimeOffset.Parse(fin + "Z", System.Globalization.CultureInfo.InvariantCulture),
        EstRollback = rollback,
    };

    private static List<ExecutionDeploiement> Historique() =>
    [
        E(StatutDeploiement.Reussi, "2026-02-01T10:00", "2026-02-01T10:30"),   // hors fenêtre de 30 jours
        E(StatutDeploiement.Reussi, "2026-03-02T10:00", "2026-03-02T10:30"),   // 0,5 h
        E(StatutDeploiement.Reussi, "2026-03-10T09:00", "2026-03-10T11:00"),   // 2 h
        E(StatutDeploiement.Echec, "2026-03-15T14:00", "2026-03-15T14:20"),    // échec
        E(StatutDeploiement.Reussi, "2026-03-15T15:00", "2026-03-15T15:20", rollback: true), // rétablit : 1 h
        E(StatutDeploiement.Reussi, "2026-03-20T08:00", "2026-03-20T09:30"),   // 1,5 h, puis rollback => échec
        E(StatutDeploiement.Reussi, "2026-03-20T12:00", "2026-03-20T12:10", rollback: true), // rétablit : 2 h 40
        E(StatutDeploiement.Reussi, "2026-03-25T10:00", "2026-03-25T10:30"),   // 0,5 h
        E(StatutDeploiement.Annule, "2026-03-26T10:00", "2026-03-26T10:30"),   // ignoré
        E(StatutDeploiement.EnCours, "2026-03-27T10:00", "2026-03-27T10:30"),  // ignoré
    ];

    [Fact]
    public void Historique_simule_donne_les_valeurs_attendues()
    {
        var r = CalculateurDora.Calculer(Historique(), Maintenant, 30);

        r.DeploiementsReussis.Should().Be(4, "les rollbacks et l'échec ne sont pas comptés");
        r.DeploiementsParSemaine.Should().BeApproximately(4 / (30 / 7.0), 1e-9);
        r.DelaiLivraisonMedianH.Should().BeApproximately(1.0, 1e-9);   // 0,5 ; 0,5 ; 1,5 ; 2
        r.DelaiLivraisonMoyenH.Should().BeApproximately(1.125, 1e-9);
        r.DeploiementsTermines.Should().Be(5);
        r.Echecs.Should().Be(2);
        r.TauxEchec.Should().BeApproximately(0.4, 1e-9);
        r.Retablissements.Should().Be(2);
        r.TempsRetablissementMedianH.Should().BeApproximately((1 + (2 + 40 / 60.0)) / 2, 1e-9);
        r.Classement.Should().Be("Faible", "le taux d'échec de 40 % tire le classement vers le bas");
    }

    [Fact]
    public void Fenetre_courte_ne_garde_que_les_deploiements_recents()
    {
        var r = CalculateurDora.Calculer(Historique(), Maintenant, 7);

        r.DeploiementsReussis.Should().Be(1);
        r.DeploiementsParSemaine.Should().BeApproximately(1.0, 1e-9);
        r.DelaiLivraisonMedianH.Should().BeApproximately(0.5, 1e-9);
        r.TauxEchec.Should().Be(0);
        r.Retablissements.Should().Be(0);
        r.TempsRetablissementMedianH.Should().BeNull();
    }

    [Fact]
    public void Historique_vide_donne_des_valeurs_nulles_sans_exception()
    {
        var r = CalculateurDora.Calculer([], Maintenant, 30);

        r.DeploiementsReussis.Should().Be(0);
        r.DeploiementsParSemaine.Should().BeNull();
        r.DelaiLivraisonMedianH.Should().BeNull();
        r.DelaiLivraisonMoyenH.Should().BeNull();
        r.TauxEchec.Should().BeNull();
        r.TempsRetablissementMedianH.Should().BeNull();
        r.Classement.Should().BeNull();
    }

    [Fact]
    public void Un_seul_deploiement_reussi()
    {
        var r = CalculateurDora.Calculer([E(StatutDeploiement.Reussi, "2026-03-25T10:00", "2026-03-25T11:00")], Maintenant, 30);

        r.DeploiementsReussis.Should().Be(1);
        r.DelaiLivraisonMedianH.Should().Be(1);
        r.DelaiLivraisonMoyenH.Should().Be(1);
        r.TauxEchec.Should().Be(0);
        r.TempsRetablissementMedianH.Should().BeNull();
    }

    [Fact]
    public void Echec_non_retabli_compte_dans_le_taux_mais_pas_dans_le_retablissement()
    {
        var r = CalculateurDora.Calculer([E(StatutDeploiement.Echec, "2026-03-25T10:00", "2026-03-25T11:00")], Maintenant, 30);

        r.TauxEchec.Should().Be(1);
        r.Retablissements.Should().Be(0);
        r.DeploiementsParSemaine.Should().BeNull();
    }

    [Fact]
    public void Serie_d_echecs_est_mesuree_depuis_le_premier_echec()
    {
        var r = CalculateurDora.Calculer(
        [
            E(StatutDeploiement.Echec, "2026-03-25T08:00", "2026-03-25T08:00"),
            E(StatutDeploiement.Echec, "2026-03-25T09:00", "2026-03-25T09:00"),
            E(StatutDeploiement.Reussi, "2026-03-25T12:00", "2026-03-25T12:00"),
        ], Maintenant, 30);

        r.Retablissements.Should().Be(1);
        r.TempsRetablissementMedianH.Should().Be(4);
        r.TauxEchec.Should().BeApproximately(2 / 3.0, 1e-9);
    }
}
