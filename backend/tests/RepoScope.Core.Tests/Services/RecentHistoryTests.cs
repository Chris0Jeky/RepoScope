using LibGit2Sharp;
using RepoScope.Core.Models;
using RepoScope.Core.Services;

namespace RepoScope.Core.Tests.Services;

public sealed class RecentHistoryTests
{
    [Fact]
    public void Limit_selects_latest_matching_commits_on_the_requested_branch()
    {
        using var history = new SyntheticHistory();
        for (int d = 1; d <= 5; d++)
        {
            history.Write($"day-{d}.txt", [(byte)(64 + d)]);
            var commit = history.Commit(d, $"day-{d}");
            if (d == 3) history.Repo.CreateBranch("short", commit);
        }
        var analyzer = new RepoAnalyzer();
        int[] Selected(RepoAnalysisOptions options) => analyzer.Analyze(history.DirectoryPath, options)
            .CommitsOverTime.Select(x => x.Day.Day).ToArray();

        Assert.Equal(new[] { 4, 5 }, Selected(new() { MaxCommits = 2 }));
        Assert.Equal(new[] { 3, 4 }, Selected(new() { MaxCommits = 2, Since = SyntheticHistory.Day(2), Until = SyntheticHistory.Day(4) }));
        Assert.Equal(new[] { 2, 3 }, Selected(new() { MaxCommits = 2, Branch = "short" }));
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, Selected(new()));
        Assert.Empty(Selected(new() { MaxCommits = 0 }));
    }

    [Fact]
    public void Equal_timestamps_keep_a_repeatable_tip_first_subset()
    {
        using var history = new SyntheticHistory();
        for (int i = 0; i < 4; i++)
        {
            history.Write($"file-{i}", [(byte)(64 + i)]);
            history.Commit(1, $"same-time-{i}");
        }
        var analyzer = new RepoAnalyzer();
        string[] Selected(RepoAnalysisOptions options) => analyzer.Analyze(history.DirectoryPath, options)
            .FileHotspots.Select(f => f.FilePath).ToArray();
        Assert.Equal(new[] { "file-2", "file-3" }, Selected(new() { MaxCommits = 2 }));
        Assert.Equal(Selected(new() { MaxCommits = 2 }), Selected(new() { MaxCommits = 2 }));
        Assert.Equal(Selected(new()).Order(), Selected(new() { MaxCommits = 10 }).Order());
    }
}
