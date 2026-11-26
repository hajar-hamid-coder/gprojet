using Gprojet.Backend.Entities.Securite;

namespace Gprojet.Backend.Services.Securite;

/// <summary>Analyse de risques simplifiée : score = probabilité x impact (1 à 25) ; Faible ≤ 4, Moyen ≤ 9, Élevé ≤ 16, Critique au-delà. Sans probabilité ou impact : pas de score.</summary>
public static class AnalyseRisque
{
    public static int? Score(short? probabilite, short? impact) => probabilite * impact;

    public static NiveauRisque? Niveau(short? probabilite, short? impact) => Score(probabilite, impact) switch
    {
        null => null,
        <= 4 => NiveauRisque.Faible,
        <= 9 => NiveauRisque.Moyen,
        <= 16 => NiveauRisque.Eleve,
        _ => NiveauRisque.Critique,
    };
}
