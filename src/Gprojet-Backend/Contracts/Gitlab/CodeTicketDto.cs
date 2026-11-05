namespace Gprojet.Backend.Contracts.Gitlab;

/// <summary>Onglet « Code » d'un ticket. Hors état <see cref="EtatDuCode.Disponible"/>, les listes sont vides.</summary>
public sealed record CodeTicketDto(
    EtatDuCode Etat,
    string BrancheSuggeree,
    bool PeutCreerBranche,
    IReadOnlyList<BrancheGitlabDto> Branches,
    IReadOnlyList<CommitGitlabDto> Commits,
    IReadOnlyList<MergeRequestGitlabDto> MergeRequests);
