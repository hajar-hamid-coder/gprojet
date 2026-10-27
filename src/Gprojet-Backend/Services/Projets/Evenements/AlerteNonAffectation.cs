using Gprojet.Backend.Common.Evenements;

namespace Gprojet.Backend.Services.Projets.Evenements;

/// <summary>
/// Le projet attend la réponse de l'entité cible depuis plus que le délai autorisé. Émis à chaque exécution du job quotidien
/// (pas de déduplication, P9). <paramref name="ResponsableId"/> : chef de l'entité cible, null si elle n'en a pas.
/// </summary>
public sealed record AlerteNonAffectation(Guid ProjetId, Guid AffectationId, Guid EntiteCibleId, Guid? ResponsableId, int JoursEcoules) : IEvenementDomaine;
