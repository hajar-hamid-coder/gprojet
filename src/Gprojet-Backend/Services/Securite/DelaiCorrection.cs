using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>SLA de correction par criticité (hypothèse : critique 7 j, élevée 30 j, moyenne 90 j, faible 180 j ; aucune : pas d'échéance).</summary>
public static class DelaiCorrection
{
    public static int? Jours(CriticiteVulnerabilite criticite) => criticite switch
    {
        CriticiteVulnerabilite.Critique => 7,
        CriticiteVulnerabilite.Elevee => 30,
        CriticiteVulnerabilite.Moyenne => 90,
        CriticiteVulnerabilite.Faible => 180,
        _ => null,
    };

    public static DateOnly? Echeance(CriticiteVulnerabilite criticite, DateOnly detectee) =>
        Jours(criticite) is { } j ? detectee.AddDays(j) : null;
}
