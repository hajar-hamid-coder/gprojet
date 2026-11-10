namespace Gprojet.Backend.Contracts.Cadrage;

/// <summary>Types d'événements diffusés au groupe d'une session.</summary>
public static class TypesEvenementCadrage
{
    public const string PostItAjoute = "PostItAjoute";
    public const string PostItDeplace = "PostItDeplace";
    public const string PostItModifie = "PostItModifie";
    public const string PostItSupprime = "PostItSupprime";
    public const string VoteChange = "VoteChange";
    public const string MinuteurDemarre = "MinuteurDemarre";
    public const string MinuteurTermine = "MinuteurTermine";
    public const string SessionOuverte = "SessionOuverte";
    public const string SessionClose = "SessionClose";
}
