using Gprojet.Backend.Entities.Projets;

namespace Gprojet.Backend.Entities.Planification;

/// <summary>Table planif.regle_automatisation : « Quand <see cref="Declencheur"/>, si les conditions si_* (ET), alors les actions » sur les tickets du projet.</summary>
public class RegleAutomatisation : EntiteAuditable
{
    public Guid ProjetId { get; set; }

    public string Nom { get; set; } = null!;

    public bool EstActive { get; set; } = true;

    public DeclencheurAutomatisation Declencheur { get; set; }

    public Guid? SiStatutId { get; set; }

    public Priorite? SiPriorite { get; set; }

    public Guid? SiTypeTicketId { get; set; }

    public bool? SiBloquant { get; set; }

    public short? SiJoursInactif { get; set; }

    public Projet Projet { get; set; } = null!;

    public StatutWorkflow? SiStatut { get; set; }

    public TypeTicket? SiTypeTicket { get; set; }

    public ICollection<ActionAutomatisation> Actions { get; } = [];
}
