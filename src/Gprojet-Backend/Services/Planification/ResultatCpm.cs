namespace Gprojet.Backend.Services.Planification;

/// <summary>Résultat du CPM ; <see cref="FinProjet"/> = plus grande fin au plus tôt (exclusive), 0 pour un réseau vide.</summary>
internal sealed record ResultatCpm(IReadOnlyDictionary<Guid, ResultatActiviteCpm> Activites, int FinProjet);
