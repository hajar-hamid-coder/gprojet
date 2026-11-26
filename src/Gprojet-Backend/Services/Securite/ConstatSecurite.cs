using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>Constat normalisé d'un rapport de scanner GitLab ; <paramref name="Empreinte"/> = SHA-256 stable (source, identifiant, emplacement).</summary>
public sealed record ConstatSecurite(
    string Titre,
    string? Description,
    CriticiteVulnerabilite Criticite,
    string? Cve,
    string? Cwe,
    string? Actif,
    string? Emplacement,
    string? Outil,
    string? CvssVecteur,
    string Empreinte);
