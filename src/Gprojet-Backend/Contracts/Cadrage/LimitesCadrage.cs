namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Bornes anti-abus du brainstorming (partagées avec le front pour le compteur de saisie).</summary>
public static class LimitesCadrage
{
    public const int LibelleMax = 500;
    public const int GroupeMax = 100;
    public const int PostItsParSession = 200;
    public const int VotesParAgentEtSession = 5;
    public const int MinuteurMaxMinutes = 180;
    public const decimal PositionMax = 9999m;
}
