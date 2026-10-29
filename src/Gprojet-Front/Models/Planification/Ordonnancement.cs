using System.Globalization;
using Gprojet.Backend.Contracts.Planification;

namespace Gprojet.Front.Models.Planification;

/// <summary>
/// Planning d'un projet pour le Gantt, le réseau PERT et leur alternative tabulaire : tâches (dates prévues calculées par le
/// chemin critique côté serveur, version pour la concurrence), marges, dépendances. Jalon = tâche sans charge (durée nulle pour le CPM).
/// </summary>
public sealed class Ordonnancement
{
    private readonly Dictionary<Guid, PlanningTacheDto> _planning;

    public Ordonnancement(IReadOnlyList<TacheDto> taches, IReadOnlyList<PlanningTacheDto> planning, IReadOnlyList<DependanceDto> dependances)
    {
        // « 1.10 » après « 1.2 » : le code WBS se compare comme un numéro de version.
        Taches = [.. taches.OrderBy(t => Version.TryParse(t.CodeWbs, out var v) ? v : new Version())];
        _planning = planning.ToDictionary(p => p.Id);
        Dependances = dependances;
    }

    public IReadOnlyList<TacheDto> Taches { get; }

    public IReadOnlyList<DependanceDto> Dependances { get; }

    public PlanningTacheDto? Planning(Guid tacheId) => _planning.GetValueOrDefault(tacheId);

    public TacheDto? Tache(Guid id) => Taches.FirstOrDefault(t => t.Id == id);

    public IReadOnlyList<DependanceDto> Entrantes(Guid tacheId) => [.. Dependances.Where(d => d.SuccesseurId == tacheId)];

    public static bool EstJalon(TacheDto t) => t.ChargeEstimeeH is null or 0m;

    /// <summary>Barres du Gantt : seules les tâches datées (début et fin prévus) sont dessinées.</summary>
    public IReadOnlyList<BarreGantt> Barres() =>
        [.. Taches.Where(t => t.DateDebutPrevue is not null && t.DateFinPrevue is not null).Select(t => new BarreGantt(
            t.Id.ToString(),
            $"{t.CodeWbs} {t.Titre}",
            Iso(t.DateDebutPrevue!.Value),
            Iso(t.DateFinPrevue!.Value),
            t.AvancementPct,
            string.Join(",", Entrantes(t.Id).Select(d => d.PredecesseurId)),
            (EstJalon(t), t.EstCritique) switch
            {
                (true, true) => "gp-jalon-critique",
                (true, false) => "gp-jalon",
                (false, true) => "gp-critique",
                _ => null,
            }))];

    public IReadOnlyList<NoeudPert> Noeuds(Func<TacheDto, string> libelle) =>
        [.. Taches.Select(t => new NoeudPert(t.Id.ToString(), libelle(t), t.EstCritique, EstJalon(t)))];

    public IReadOnlyList<LienPert> Liens(Func<DependanceDto, string> libelle) =>
        [.. Dependances.Where(d => Tache(d.PredecesseurId) is not null && Tache(d.SuccesseurId) is not null).Select(d => new LienPert(
            d.Id.ToString(), d.PredecesseurId.ToString(), d.SuccesseurId.ToString(), libelle(d),
            Tache(d.PredecesseurId)!.EstCritique && Tache(d.SuccesseurId)!.EstCritique))];

    private static string Iso(DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
