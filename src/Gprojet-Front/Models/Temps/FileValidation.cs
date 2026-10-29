using Gprojet.Backend.Contracts.Temps;

namespace Gprojet.Front.Models.Temps;

/// <summary>Feuilles SOUMISE du périmètre du valideur (telles que renvoyées par l'API) et catégories pour libeller le détail.</summary>
public sealed record FileValidation(IReadOnlyList<FeuilleAValiderDto> Feuilles, IReadOnlyList<CategorieActiviteDto> Categories);
