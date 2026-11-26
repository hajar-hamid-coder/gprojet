namespace Gprojet.Backend.Contracts.Qualite;

public sealed record LigneCouvertureDto(Guid ExigenceId, int Numero, string Titre, int NombreCas, StatutDeCouvertureTest Statut)
{
    public string Code => $"EXG-{Numero:D3}";
}
