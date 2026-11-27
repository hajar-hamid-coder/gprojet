namespace Gprojet.Backend.Services.Planification.Importation;

/// <summary>Un enregistrement du fichier source, déjà nettoyé (texte borné, injection de formule neutralisée) : le titre peut encore être vide (rejeté au plan).</summary>
public sealed record ElementSource(
    int Ligne, string? Cle, string Titre, string? Description, string? Type, string? Statut, string? Priorite, string? ParentCle, decimal? EstimationH, DateOnly? Echeance);
