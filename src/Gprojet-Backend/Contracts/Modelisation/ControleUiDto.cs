using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Contrôle d'interface proposé pour un attribut (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ControleUiDto
{
    Texte,
    Zone,
    Nombre,
    Date,
    Liste,
    Case,
    Fichier,
}
