namespace Gprojet.Backend.Contracts.Generation;

/// <summary>Surcharge d'un template par le projet (création ou, avec son jeton <see cref="Version"/>, modification).</summary>
public sealed record SaisieTemplateGenerationDto(string CheminSortie, string Contenu, uint Version = 0);
