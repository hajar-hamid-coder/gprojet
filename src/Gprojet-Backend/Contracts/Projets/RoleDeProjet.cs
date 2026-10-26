using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Projets;

/// <summary>Rôle d'un membre dans l'équipe projet (mêmes noms que l'énumération de l'entité).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum RoleDeProjet
{
    ChefProjet,
    Membre,
    Observateur,
}
