using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Colonnes de la matrice de traçabilité, dans l'ordre d'affichage.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ColonneTracabilite
{
    CasUtilisation,
    Ecran,
    Entite,
    Ticket,
    Test,
    MergeRequest,
    RegleGestion,
}
