using Gprojet.Backend.Contracts.Cadrage;

namespace Gprojet.Front.Models.Cadrage;

public enum SensDeplacement
{
    Gauche,
    Droite,
    Haut,
    Bas,
}

/// <summary>
/// État local d'un tableau blanc : session, post-its (rangés par colonne puis position) et fusion des événements temps réel.
/// Les champs propres à l'appelant (EstMien, AVote, droits) ne viennent jamais d'un événement diffusé : ils sont conservés.
/// Le minuteur se décompte sur l'heure du serveur (décalage mesuré à la réception), jamais sur l'horloge locale seule.
/// </summary>
public sealed class TableauBlancEtat(TimeProvider temps)
{
    private const decimal Pas = 10m;

    private readonly List<PostItDto> _postIts = [];
    private TimeSpan _decalage;

    public SessionAtelierDto? Session { get; private set; }

    public IReadOnlyList<PostItDto> PostIts => _postIts;

    public bool Anonyme => Session?.EstAnonyme == true;

    public void Charger(SessionAtelierDto session, IEnumerable<PostItDto> postIts)
    {
        MettreAJour(session);
        _postIts.Clear();
        _postIts.AddRange(postIts);
    }

    public void MettreAJour(SessionAtelierDto session)
    {
        Session = session;
        _decalage = (session.MaintenantServeur ?? temps.GetUtcNow()) - temps.GetUtcNow();
    }

    /// <summary>Insère ou remplace un post-it renvoyé par l'API à l'appelant.</summary>
    public void Remplacer(PostItDto postIt)
    {
        var i = _postIts.FindIndex(p => p.Id == postIt.Id);
        if (i < 0)
        {
            _postIts.Add(postIt);
        }
        else
        {
            _postIts[i] = postIt;
        }
    }

    public void Retirer(Guid postItId) => _postIts.RemoveAll(p => p.Id == postItId);

    /// <summary>Temps restant du minuteur sur l'heure du serveur, ou nul s'il n'y a pas de minuteur en cours.</summary>
    public TimeSpan? Restant() =>
        Session is { Statut: StatutDeSession.EnCours, MinuteurFinLe: { } fin } ? fin - (temps.GetUtcNow() + _decalage) : null;

    public AnnonceTableau? Appliquer(EvenementCadrageDto e)
    {
        if (Session is null || e.SessionId != Session.Id)
        {
            return null;
        }

        switch (e.Type)
        {
            case TypesEvenementCadrage.PostItAjoute when e.PostIt is { } ajoute:
                if (_postIts.All(p => p.Id != ajoute.Id))
                {
                    _postIts.Add(ajoute);
                }

                return new("TbAnnoncePostItAjoute", ajoute.Libelle);
            case TypesEvenementCadrage.PostItDeplace or TypesEvenementCadrage.PostItModifie when e.PostIt is { } nouveau:
                var ancien = _postIts.Find(p => p.Id == nouveau.Id);
                Remplacer(ancien is null ? nouveau : nouveau with { EstMien = ancien.EstMien, AVote = ancien.AVote });
                return new(e.Type == TypesEvenementCadrage.PostItDeplace ? "TbAnnoncePostItDeplace" : "TbAnnoncePostItModifie", nouveau.Libelle);
            case TypesEvenementCadrage.PostItSupprime when e.PostItId is { } id:
                Retirer(id);
                return new("TbAnnoncePostItSupprime");
            case TypesEvenementCadrage.VoteChange when e.PostItId is { } cible && e.NbVotes is { } n:
                var i = _postIts.FindIndex(p => p.Id == cible);
                if (i >= 0)
                {
                    _postIts[i] = _postIts[i] with { NbVotes = n };
                }

                return new("TbAnnonceVote", n.ToString(System.Globalization.CultureInfo.CurrentCulture));
            case TypesEvenementCadrage.SessionOuverte or TypesEvenementCadrage.SessionClose or TypesEvenementCadrage.MinuteurDemarre or TypesEvenementCadrage.MinuteurTermine
                when e.Session is { } s:
                // Droits de l'appelant conservés (l'événement les porte à faux) ; une session terminée est en lecture seule pour tous.
                var termine = s.Statut == StatutDeSession.Terminee;
                MettreAJour(s with { PeutEcrire = Session.PeutEcrire && !termine, PeutAnimer = Session.PeutAnimer && !termine });
                return new("TbAnnonce" + e.Type);
            default:
                return null;
        }
    }

    /// <summary>Noms des colonnes : « sans groupe » (chaîne vide) en tête, puis les groupes des post-its et les colonnes ajoutées localement.</summary>
    public IReadOnlyList<string> Colonnes(IEnumerable<string> locales) =>
        [.. _postIts.Select(p => p.Groupe).Concat(locales).Where(g => !string.IsNullOrWhiteSpace(g)).Select(g => g!).Prepend("").Distinct(StringComparer.Ordinal)];

    public IReadOnlyList<PostItDto> DeLaColonne(string colonne) =>
        [.. _postIts.Where(p => (p.Groupe ?? "") == colonne).OrderBy(p => p.PositionY).ThenBy(p => p.Id)];

    /// <summary>Position en bas de la colonne cible (dépôt à la souris, ou changement de colonne au clavier).</summary>
    public (decimal X, decimal Y, string? Groupe) FinDeColonne(PostItDto postIt, string colonne)
    {
        var y = _postIts.Where(p => (p.Groupe ?? "") == colonne && p.Id != postIt.Id).Select(p => p.PositionY).DefaultIfEmpty(0).Max() + Pas;
        return (postIt.PositionX, Math.Min(y, LimitesCadrage.PositionMax), colonne.Length == 0 ? null : colonne);
    }

    /// <summary>
    /// Cible d'un déplacement au clavier, ou nulle s'il n'y en a pas (bord du tableau). Gauche / droite : colonne voisine, en bas ; haut / bas : échange
    /// avec le voisin par une position intermédiaire.
    /// </summary>
    /// <remarks>shortcut: la position intermédiaire se divise par deux à chaque insertion en tête, à reprendre par un renumérotage au-delà d'une dizaine de remontées.</remarks>
    public (decimal X, decimal Y, string? Groupe)? CibleClavier(PostItDto postIt, SensDeplacement sens, IReadOnlyList<string> colonnes)
    {
        var colonne = postIt.Groupe ?? "";
        var rang = colonnes.ToList().IndexOf(colonne);
        if (sens is SensDeplacement.Gauche or SensDeplacement.Droite)
        {
            var voisin = rang + (sens == SensDeplacement.Gauche ? -1 : 1);
            return voisin < 0 || voisin >= colonnes.Count ? null : FinDeColonne(postIt, colonnes[voisin]);
        }

        var liste = DeLaColonne(colonne);
        var pos = liste.ToList().FindIndex(p => p.Id == postIt.Id);
        decimal y;
        if (sens == SensDeplacement.Haut)
        {
            if (pos <= 0)
            {
                return null;
            }

            y = pos == 1 ? liste[0].PositionY / 2 : (liste[pos - 1].PositionY + liste[pos - 2].PositionY) / 2;
            if (y >= liste[pos - 1].PositionY)
            {
                return null; // plus de place avant le premier : voir shortcut
            }
        }
        else
        {
            if (pos < 0 || pos >= liste.Count - 1)
            {
                return null;
            }

            y = pos == liste.Count - 2 ? liste[pos + 1].PositionY + Pas : (liste[pos + 1].PositionY + liste[pos + 2].PositionY) / 2;
            y = Math.Min(y, LimitesCadrage.PositionMax);
        }

        return (postIt.PositionX, Math.Round(y, 2), postIt.Groupe);
    }
}
