namespace Gprojet.Backend.Services.Generation;

/// <summary>Archive produite (<see cref="Octets"/>) ou erreurs de génération (modèle incohérent, template en erreur) ; jamais les deux.</summary>
public sealed record ResultatZip(byte[]? Octets, int NbFichiers, IReadOnlyList<ErreurGeneration> Erreurs)
{
    public bool EstReussi => Octets is not null;
}
