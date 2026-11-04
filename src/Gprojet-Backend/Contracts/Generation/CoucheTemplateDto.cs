using System.Text.Json.Serialization;

namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Couche du code produit par un template.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CoucheTemplateDto
{
    Entite,
    Dto,
    Mapping,
    Repository,
    Service,
    Orchestration,
    Controller,
    ApiClient,
    FrontService,
    FrontModel,
    Page,
    Sql,
    Docker,
    Ci,
}
