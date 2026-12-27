using LibGit2Sharp;

namespace RepoScope.Core.Tests.Services;

/// <summary>A local repository with fixed identities, dates and no network dependency.</summary>
internal sealed class SyntheticHistory : IDisposable
{
    public string DirectoryPath { get; } = Directory.CreateTempSubdirectory("reposcope-tests-").FullName;
    public Repository Repo { get; }
    public static DateTimeOffset Day(int day) => new(2024, 1, day, 12, 0, 0, TimeSpan.Zero);

    public SyntheticHistory()
    {
        Repository.Init(DirectoryPath);
        Repo = new Repository(DirectoryPath);
    }

    public void Write(string name, byte[] contents)
    {
        File.WriteAllBytes(Path.Combine(DirectoryPath, name), contents);
        Commands.Stage(Repo, name);
    }

    public Commit Commit(int day, string label, bool allowEmpty = false)
    {
        var author = new Signature("Fixture", "fixture@example.invalid", Day(day));
        return Repo.Commit(label, author, author, new CommitOptions { AllowEmptyCommit = allowEmpty });
    }

    public void Dispose()
    {
        Repo.Dispose();
        if (OperatingSystem.IsWindows())
            foreach (var file in Directory.EnumerateFiles(DirectoryPath, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
        Directory.Delete(DirectoryPath, recursive: true);
    }
}
