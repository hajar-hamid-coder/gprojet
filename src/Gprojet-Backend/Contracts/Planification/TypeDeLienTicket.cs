using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Planification;

/// <summary>Type de lien entre deux tickets (mêmes noms que l'énumération de l'entité) : la source bloque / duplique / est liée à / cause la cible.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeLienTicket
{
    Bloque,
    Duplique,
    LieA,
    Cause,
}
