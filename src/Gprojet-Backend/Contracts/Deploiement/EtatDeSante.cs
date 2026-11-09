namespace Gprojet.Backend.Contracts.Deploiement;

/// <summary>État de santé d'un environnement d'après la dernière sonde ; <see cref="Inconnu"/> tant qu'aucune sonde n'a eu lieu.</summary>
public enum EtatDeSante
{
    Inconnu = 0,
    Ok = 1,
    Ko = 2,
}
