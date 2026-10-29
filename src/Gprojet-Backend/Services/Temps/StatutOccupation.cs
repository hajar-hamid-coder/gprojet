namespace Gprojet.Backend.Services.Temps;

/// <summary>Verdict du taux d'occupation : au-dessus du seuil de surcharge, sous le seuil de sous-charge, ou dans la cible.</summary>
public enum StatutOccupation
{
    Ok,
    Surcharge,
    SousCharge,
}
