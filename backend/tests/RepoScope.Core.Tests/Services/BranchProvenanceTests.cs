using LibGit2Sharp;
using RepoScope.Core.Models;
using RepoScope.Core.Services;

namespace RepoScope.Core.Tests.Services;

public sealed class BranchProvenanceTests
{
    [Fact]
    public void Selected_tip_is_reported_for_local_remote_and_filtered_history()
    {
        using var history = new SyntheticHistory();
        history.Write("root.txt", "root"u8.ToArray());
        var root = history.Commit(1, "root");
        var checkout = history.Repo.Head;
        var feature = history.Repo.CreateBranch("side", root);
        Commands.Checkout(history.Repo, feature);
        history.Write("side.txt", "side"u8.ToArray());
        var tip = history.Commit(2, "side");
        history.Repo.Refs.Add("refs/remotes/origin/side", tip.Id);
        Commands.Checkout(history.Repo, checkout);
        history.Write("other.txt", "other"u8.ToArray());
        var other = history.Commit(3, "other");

        var analyzer = new RepoAnalyzer();
        foreach (var name in new[] { "side", "origin/side" })
        {
            var filtered = analyzer.Analyze(history.DirectoryPath, new() { Branch = name, Until = SyntheticHistory.Day(1) });
            Assert.Equal(1, filtered.TotalCommits);
            Assert.Equal(name, filtered.Branch);
            Assert.Equal(tip.Sha, filtered.HeadCommitId);
            var noMatches = analyzer.Analyze(history.DirectoryPath, new() { Branch = name, Since = SyntheticHistory.Day(8) });
            Assert.Equal(0, noMatches.TotalCommits);
            Assert.Equal(tip.Sha, noMatches.HeadCommitId);
        }
        Assert.Equal(other.Sha, analyzer.Analyze(history.DirectoryPath).HeadCommitId);
    }

    [Fact]
    public void Unborn_head_reports_an_actionable_error_not_a_null_reference()
    {
        using var history = new SyntheticHistory();
        var error = Assert.Throws<InvalidOperationException>(() => new RepoAnalyzer().Analyze(history.DirectoryPath));
        Assert.Contains("no commits", error.Message, StringComparison.OrdinalIgnoreCase);
    }
}
