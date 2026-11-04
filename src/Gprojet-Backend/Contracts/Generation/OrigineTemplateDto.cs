using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Provenance d'un template effectif : EMBARQUE (par défaut), GLOBAL (toute la plateforme) ou PROJET (surcharge du projet).</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrigineTemplateDto
{
    Embarque,
    Global,
    Projet,
}
