using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Grille hebdomadaire (lundi à dimanche) construite depuis une feuille ; porte les totaux et le contrôle des 24 h par jour.</summary>
public sealed record GrilleSemaine(DateOnly Debut, IReadOnlyList<LigneGrille> Lignes, IReadOnlyList<SaisieTempsDto> Saisies)
{
    public const decimal LimiteJour = 24m;

    public IReadOnlyList<DateOnly> Jours => [.. Enumerable.Range(0, 7).Select(Debut.AddDays)];

    public decimal Total => Saisies.Sum(s => s.DureeH);

    /// <summary>Total du jour, hors la saisie en cours de modification.</summary>
    public decimal TotalJour(DateOnly jour, Guid? sauf = null) => Saisies.Where(s => s.DateSaisie == jour && s.Id != sauf).Sum(s => s.DureeH);

    public bool Depasse(DateOnly jour, decimal duree, Guid? sauf = null) => TotalJour(jour, sauf) + duree > LimiteJour;

    public static GrilleSemaine De(FeuilleTempsDto f) => new(f.SemaineDebut,
        [.. f.Saisies.GroupBy(s => (s.CategorieId, s.TacheId, s.TicketId))
            .Select(g => new LigneGrille(g.Key.CategorieId, g.Key.TacheId, g.Key.TicketId, [.. g]))
            .OrderBy(l => l.CategorieId).ThenBy(l => l.TacheId).ThenBy(l => l.TicketId)],
        f.Saisies);

    public static DateOnly Lundi(DateOnly d) => d.AddDays(-(((int)d.DayOfWeek + 6) % 7));
}
