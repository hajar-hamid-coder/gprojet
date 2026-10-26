namespace Gprojet.Backend.Common.Evenements;

/// <summary>Publie un événement à tous les <see cref="IGestionnaireEvenement"/> ; à appeler une fois la transaction validée, jamais avant.</summary>
public interface IPublicateurEvenements
{
    Task PublierAsync(IEvenementDomaine evenement, CancellationToken ct = default);
}
