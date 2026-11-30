namespace Gprojet.Backend.Services.Commun.Vues;

/// <summary>Requête de filtre refusée par l'analyseur ; <paramref name="position"/> : rang du caractère fautif, à partir de 1.</summary>
public sealed class ErreurRequeteException(string message, int position) : Exception($"{message} (position {position}).")
{
    public int Position { get; } = position;

    public string MessageSansPosition { get; } = message;
}
