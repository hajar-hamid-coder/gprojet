using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Modelisation;

/// <summary>Type logique d'un attribut (mêmes noms de valeurs que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeLogiqueDto
{
    Texte,
    TexteLong,
    Entier,
    [SuppressMessage("Naming", "CA1720", Justification = "Valeur métier DECIMAL du CHECK SQL.")]
    Decimal,
    Booleen,
    Date,
    DateHeure,
    Uuid,
    Enum,
    Json,
    Fichier,
}
