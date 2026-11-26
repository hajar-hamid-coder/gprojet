namespace Gprojet.Backend.Contracts.Wiki;

/// <summary>Bornes anti-abus du wiki de projet.</summary>
public static class LimitesWiki
{
    public const int TitreMax = 200;

    public const int ContenuMax = 200_000;

    public const int CommentaireMax = 300;
}
