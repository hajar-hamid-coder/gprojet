using System.Globalization;
using Gprojet.Backend.Common.Reporting;
using Gprojet.Backend.Contracts.Reporting;

namespace Gprojet.Backend.Mapping.Reporting;

/// <summary>Met les tableaux de bord (DTO déjà bornés au périmètre) en rapports tabulaires exportables. Libellés en français (H-007).</summary>
public static class RapportExportMapper
{
    private static readonly string[] ProjetsCols = ["Projet", "Intitulé", "Météo", "Avancement (%)", "Fin prévue", "Retard (j)", "Tâches en retard"];

    public static RapportExport VersRapport(TableauDeBordDirecteurDto t, string titre, string libelleSousEntite) => new(titre, Entite(t.Fil, "Direction"), t.Date,
    [
        Section("Indicateurs", ["Indicateur", "Valeur"],
            new[] { Ligne("Projets", N(t.NbProjets)) }
                .Concat(t.ParStatut.Select(s => Ligne($"Statut {s.Key}", N(s.Value))))
                .Concat(t.ParMeteo.Select(m => Ligne($"Météo {m.Key}", N(m.Value))))),
        Section(libelleSousEntite, [libelleSousEntite, "Projets", "En retard", "Avancement (%)", "Estimé (j)", "Consommé (j)", "Reste (j)", "Écart (j)"],
            t.Divisions.Select(d => Ligne(d.Libelle, N(d.NbProjets), N(d.NbEnRetard), D(d.AvancementMoyenPct), D(d.EstimeJ), D(d.ConsommeJ), D(d.ResteJ), D(d.EcartJ)))),
        Section("Projets non affectés", ["Projet", "Intitulé", "Entité cible", "Attente (j)"],
            t.NonAffectes.Select(a => Ligne(a.ProjetCode, a.ProjetIntitule, a.EntiteCible, N(a.JoursDAttente)))),
        Section("Projets en retard", ProjetsCols, t.Retards.Select(Projet)),
        Section("Validations attendues", ["Projet", "Phase", "Valideur", "Attente (j)"],
            t.Validations.Select(v => Ligne(v.ProjetCode, v.PhaseNom, v.ValideurNom, N(v.JoursDAttente)))),
        Section("Jalons proches", ["Projet", "Jalon", "Date prévue", "Jours restants"],
            t.Jalons.Select(j => Ligne(j.ProjetCode, j.Libelle, Dt(j.DatePrevue), N(j.JoursRestants)))),
        Section("Risques critiques", ["Projet", "Risque", "Criticité", "Échéance", "Responsable"],
            t.Risques.Select(r => Ligne(r.ProjetCode, r.Titre, N(r.Criticite), Dt(r.Echeance), r.ResponsableNom ?? "-"))),
    ]);

    public static RapportExport VersRapport(TableauDeBordServiceDto t, string titre) => new(titre, "Service", t.Date,
    [
        Section("Projets actifs", ProjetsCols, t.Projets.Select(Projet)),
        Section("Équipes à constituer", ["Projet", "Intitulé", "Priorité", "Fin prévue"],
            t.Equipes.Select(e => Ligne(e.ProjetCode, e.ProjetIntitule, e.Priorite.ToString(), Dt(e.DateFinPrevue)))),
        Section("Charge par agent", ["Agent", "Tâches", "Reste (j)", "Capacité hebdo (j)"],
            t.Charges.Select(c => Ligne(c.AgentNom, N(c.NbTaches), D(c.ResteJ), D(c.CapaciteHebdoJ)))),
        Section("Feuilles à valider", ["Agent", "Semaine", "Total (h)", "Attente (j)"],
            t.Feuilles.Select(f => Ligne(f.AgentNom, Dt(f.SemaineDebut), D(f.TotalH), N(f.JoursDAttente)))),
        Section("Tâches à surveiller", ["Projet", "WBS", "Tâche", "Critique", "Tickets bloquants", "Fin prévue", "Responsable"],
            t.Taches.Select(k => Ligne(k.ProjetCode, k.CodeWbs, k.Titre, k.EstCritique ? "Oui" : "Non", N(k.NbTicketsBloquants), Dt(k.DateFinPrevue), k.ResponsableNom ?? "-"))),
        Section("Tickets en retard", ["Projet", "Ticket", "Titre", "Priorité", "Échéance", "Retard (j)", "Assigné"],
            t.Tickets.Select(k => Ligne(k.ProjetCode, k.Numero, k.Titre, k.Priorite.ToString(), Dt(k.DateEcheance), N(k.JoursDeRetard), k.AssigneNom ?? "-"))),
    ]);

    public static RapportExport VersRapport(TableauDeBordAgentDto t, string titre) => new(titre, "Agent", t.Date,
    [
        Section("Temps de la semaine", ["Semaine", "Saisi (j)", "Capacité (j)"], [Ligne(Dt(t.Temps.Debut), D(t.Temps.SaisiJ), D(t.Temps.CapaciteJ))]),
        Section("Mes tâches", ["Projet", "WBS", "Tâche", "Priorité", "Avancement (%)", "Reste (j)", "Fin prévue"],
            t.Taches.Select(k => Ligne(k.ProjetCode, k.CodeWbs, k.Titre, k.Priorite.ToString(), D(k.AvancementPct), D(k.ResteJ), Dt(k.DateFinPrevue)))),
        Section("Mes tickets", ["Projet", "Ticket", "Titre", "Priorité", "Bloquant", "Statut", "Échéance"],
            t.Tickets.Select(k => Ligne(k.ProjetCode, k.Numero, k.Titre, k.Priorite.ToString(), k.EstBloquant ? "Oui" : "Non", k.Statut, Dt(k.DateEcheance)))),
        Section("Échéances", ["Type", "Projet", "Référence", "Libellé", "Date", "Jours restants"],
            t.Echeances.Select(e => Ligne(e.EstTicket ? "Ticket" : "Tâche", e.ProjetCode, e.Reference, e.Libelle, Dt(e.Date), N(e.JoursRestants)))),
    ]);

    private static string[] Projet(ProjetEnRetardDto p) =>
        Ligne(p.Code, p.Intitule, p.Meteo.ToString(), D(p.AvancementPct), Dt(p.DateFinPrevue), N(p.JoursDeRetard), N(p.TachesEnRetard));

    private static string[] Ligne(params string[] valeurs) => valeurs;

    private static SectionExport Section(string titre, IReadOnlyList<string> colonnes, IEnumerable<IReadOnlyList<string>> lignes) => new(titre, colonnes, [.. lignes]);

    private static string Entite(IReadOnlyList<ElementFilArianeDto>? fil, string defaut) => fil is { Count: > 0 } ? fil[^1].Libelle : defaut;

    private static string N(int v) => v.ToString(CultureInfo.InvariantCulture);

    private static string D(decimal v) => v.ToString("0.##", CultureInfo.InvariantCulture);

    private static string Dt(DateOnly? d) => d?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture) ?? "-";
}
