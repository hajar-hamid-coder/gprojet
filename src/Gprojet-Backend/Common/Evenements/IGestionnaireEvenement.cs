namespace Gprojet.Backend.Common.Evenements;

/// <summary>
/// Consommateur d'événements de domaine (notifications en P9), enregistré en DI sous cette interface.
/// Reçoit tous les événements et ne traite que ceux qui l'intéressent ; appelé après le commit : la donnée est déjà validée.
/// </summary>
public interface IGestionnaireEvenement
{
    Task TraiterAsync(IEvenementDomaine evenement, CancellationToken ct = default);
}
