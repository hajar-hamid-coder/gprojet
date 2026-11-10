namespace Gprojet.Backend.Contracts.Exigences;

/// <summary>Bornes anti-abus des exigences (partagées avec le front pour les compteurs de saisie).</summary>
public static class LimitesExigences
{
    public const int TitreMax = 250;
    public const int TexteMax = 4000;
    public const int SourceMax = 200;
    public const int EnTantQueMax = 200;
    public const int CritereMax = 500;
    public const int TermeMax = 150;
    public const int SynonymesMax = 500;
    public const decimal ImpactMaxJh = 9999m;
}
