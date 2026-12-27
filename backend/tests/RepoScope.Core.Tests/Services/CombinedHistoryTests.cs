using LibGit2Sharp;
using RepoScope.Core.Services;

namespace RepoScope.Core.Tests.Services;

public sealed class CombinedHistoryTests
{
    [Fact]
    public void Bounded_window_retains_file_churn_and_the_unchecked_branch_tip()
    {
        using var history = new SyntheticHistory();
        history.Write("root.txt", "root\n"u8.ToArray());
        var root = history.Commit(1, "root");
        var checkout = history.Repo.Head;
        Commands.Checkout(history.Repo, history.Repo.CreateBranch("feature", root));
        history.Write("older.txt", "older\n"u8.ToArray());
        history.Commit(2, "older");

        for (var i = 0; i < 40; i++) history.Write($"part-{i:D2}.txt", "a\nb\n"u8.ToArray());
        history.Write("binary", [0, 255]);
        history.Commit(3, "add");
        for (var i = 0; i < 39; i++) history.Write($"part-{i:D2}.txt", "a\nc\nd\n"u8.ToArray());
        Commands.Remove(history.Repo, "part-39.txt");
        history.Write("binary", [0, 123]);
        history.Commit(4, "edit");
        history.Write("tip.txt", "excluded tip\n"u8.ToArray());
        var tip = history.Commit(5, "tip");

        Commands.Checkout(history.Repo, checkout);
        history.Write("main-only.txt", "outside feature\n"u8.ToArray());
        var main = history.Commit(6, "main");

        var metrics = new RepoAnalyzer().Analyze(history.DirectoryPath, new()
        {
            Branch = "feature", MaxCommits = 2,
            Since = SyntheticHistory.Day(2), Until = SyntheticHistory.Day(4)
        });
        Assert.Equal(tip.Sha, metrics.HeadCommitId);
        Assert.NotEqual(main.Sha, metrics.HeadCommitId);
        Assert.Equal(2, metrics.TotalCommits);
        Assert.Equal(41, metrics.FileHotspots.Count);
        Assert.All(metrics.FileHotspots, file => Assert.Equal(2, file.CommitCount));
        Assert.DoesNotContain(metrics.FileHotspots, f => f.FilePath is "older.txt" or "tip.txt" or "main-only.txt");
        Assert.Equal(new[] { (3, 80, 0), (4, 78, 41) },
            metrics.CodeChurnOverTime.Select(day => (day.Day.Day, day.LinesAdded, day.LinesDeleted)));
    }
}
