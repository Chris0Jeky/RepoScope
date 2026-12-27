using LibGit2Sharp;
using RepoScope.Core.Services;

namespace RepoScope.Core.Tests.Services;

public sealed class CommitPatchTests
{
    [Fact]
    public void Root_edits_deletions_and_binary_entries_keep_their_churn()
    {
        using var history = new SyntheticHistory();
        for (int i = 0; i < 48; i++) history.Write($"part-{i:D2}.txt", "a\nb\n"u8.ToArray());
        history.Write("image.bin", [0, 0, 255, 0, 17]);
        history.Commit(1, "root");

        history.Write("part-00.txt", "a\nz\nq\n"u8.ToArray());
        Commands.Remove(history.Repo, "part-01.txt");
        history.Write("image.bin", [0, 0, 0, 12]);
        history.Commit(2, "edit");
        history.Commit(3, "empty", allowEmpty: true);

        var metrics = new RepoAnalyzer().Analyze(history.DirectoryPath);
        Assert.Equal(3, metrics.TotalCommits);
        Assert.Equal(49, metrics.FileHotspots.Count);
        var files = metrics.FileHotspots.ToDictionary(h => h.FilePath);
        Assert.Equal((2, 4, 1), (files["part-00.txt"].CommitCount, files["part-00.txt"].LinesAdded, files["part-00.txt"].LinesDeleted));
        Assert.Equal((2, 2, 2), (files["part-01.txt"].CommitCount, files["part-01.txt"].LinesAdded, files["part-01.txt"].LinesDeleted));
        Assert.Equal((2, 0, 0), (files["image.bin"].CommitCount, files["image.bin"].LinesAdded, files["image.bin"].LinesDeleted));
        Assert.Equal(new[] { (96, 0), (2, 3), (0, 0) },
            metrics.CodeChurnOverTime.Select(d => (d.LinesAdded, d.LinesDeleted)));
    }
}
