using Gprojet.Backend.Contracts.Qualite;

namespace Gprojet.Front.Models.Qualite;

/// <summary>Classes de badge de la charte pour les statuts du cahier de recette.</summary>
public static class ApparenceRecette
{
    public static string Classe(StatutDExecutionTest statut) => statut switch
    {
        StatutDExecutionTest.Passe => "success",
        StatutDExecutionTest.Echec => "urgent",
        StatutDExecutionTest.Bloque => "warning",
        _ => "info",
    };

    public static string Classe(StatutDeCouvertureTest statut) => statut switch
    {
        StatutDeCouvertureTest.Passee => "success",
        StatutDeCouvertureTest.EnEchec => "urgent",
        StatutDeCouvertureTest.NonExecutee => "warning",
        _ => "info",
    };
}
