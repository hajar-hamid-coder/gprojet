using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Élément commentable (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TypeDeCibleCommentaire
{
    Projet,
    Phase,
    Tache,
    Ticket,
}
