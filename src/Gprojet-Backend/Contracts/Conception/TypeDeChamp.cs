using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Conception;

/// <summary>Composant d'un champ d'écran (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeChamp
{
    Texte,
    ZoneTexte,
    Nombre,
    Date,
    Liste,
    CaseACocher,
    Fichier,
}
