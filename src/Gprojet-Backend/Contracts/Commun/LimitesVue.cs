namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Bornes du langage de requête des vues : une requête hors limites est refusée avant tout calcul.</summary>
public static class LimitesVue
{
    public const int NomMax = 100;

    public const int RequeteMax = 500;

    public const int ConditionsMax = 20;

    public const int ProfondeurMax = 6;

    public const int ValeursMax = 20;

    public const int ValeurTexteMax = 100;

    public const int ResultatsMax = 200;
}
