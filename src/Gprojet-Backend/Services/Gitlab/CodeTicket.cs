using Gprojet.Backend.Common.Gitlab;

namespace Gprojet.Backend.Services.Gitlab;

public sealed record CodeTicket(
    EtatCode Etat,
    string BrancheSuggeree,
    bool PeutCreerBranche,
    IReadOnlyList<BrancheTicket> Branches,
    IReadOnlyList<GitlabCommit> Commits,
    IReadOnlyList<GitlabMergeRequestResume> MergeRequests);
