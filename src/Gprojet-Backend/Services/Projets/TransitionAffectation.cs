using Gprojet.Backend.Common.Evenements;
using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Services.Projets;

/// <summary>
/// Résultat d'une transition d'affectation, appliquée en mémoire mais pas encore enregistrée.
/// <paramref name="Activation"/> (si non null) rend active une affectation (nouvelle ou précédente) : le cas d'usage doit
/// l'appeler APRÈS un premier enregistrement, car l'index unique partiel <c>ux_affectation_active</c> est contrôlé à chaque
/// instruction et l'ordre des UPDATE/INSERT d'un même SaveChanges n'est pas garanti.
/// </summary>
public sealed record TransitionAffectation(AffectationProjet Affectation, IEvenementDomaine Evenement, Action? Activation);
