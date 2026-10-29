namespace Gprojet.Backend.Services.Planification;

/// <summary>Dates au plus tôt / au plus tard (index de jours ouvrés, fins exclusives) et marges en jours ouvrés.</summary>
internal sealed record ResultatActiviteCpm(Guid Id, int DebutTot, int FinTot, int DebutTard, int FinTard, int MargeTotale, int MargeLibre, bool EstCritique);
