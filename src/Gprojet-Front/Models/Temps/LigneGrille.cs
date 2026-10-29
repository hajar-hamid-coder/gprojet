using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Ligne de la grille : une catégorie et, pour le temps de projet, la tâche et le ticket imputés.</summary>
public sealed record LigneGrille(Guid CategorieId, Guid? TacheId, Guid? TicketId, IReadOnlyList<SaisieTempsDto> Saisies)
{
    public decimal Total => Saisies.Sum(s => s.DureeH);

    public IEnumerable<SaisieTempsDto> Du(DateOnly jour) => Saisies.Where(s => s.DateSaisie == jour);
}
