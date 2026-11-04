namespace Gprojet.Backend.Common;

/// <summary>Dossiers cibles de l'espace de travail configuré (<see cref="GenerationOptions"/>) : un par projet et par modèle.</summary>
public interface IEspacesGeneration
{
    IDossierCible Dossier(Guid projetId, Guid modeleId);
}
