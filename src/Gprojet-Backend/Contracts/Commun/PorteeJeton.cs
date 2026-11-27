namespace Gprojet.Backend.Contracts.Commun;

/// <summary>Ce qu'un jeton d'accès personnel peut faire, au plus ce que peut faire son propriétaire : lecture seule ou lecture et écriture.</summary>
public enum PorteeJeton
{
    Lecture,
    Ecriture,
}
