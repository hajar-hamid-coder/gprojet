namespace Gprojet.Backend.Contracts.Exigences;

public sealed record RegleGestionDto(Guid Id, Guid ProjetId, int Numero, string Titre, string Description)
{
    /// <summary>Numéro lisible par projet : RG-001.</summary>
    public string Code => $"RG-{Numero:D3}";
}
