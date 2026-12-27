"""Compare complete CLI JSON on synthetic Git files; requires git, dotnet and two release builds."""
import argparse
import os
import statistics
import subprocess
import tempfile
import time
from pathlib import Path


def compare(root, builds, repetitions):
    expected = None
    times = [[], []]
    for index in range(repetitions):
        # Alternate order so neither build always benefits from a warm filesystem.
        for build in ((0, 1) if index % 2 == 0 else (1, 0)):
            start = time.perf_counter()
            cmd = ["dotnet", str(builds[build]), "analyze", str(root)]
            output = subprocess.run(cmd, capture_output=True, check=True).stdout
            times[build].append(1000 * (time.perf_counter() - start))
            if expected is None:
                expected = output
            elif expected != output:
                raise AssertionError("Complete serialized CLI reports differed")
    return tuple(round(statistics.median(samples), 1) for samples in times)


def git(root, *args):
    env = dict(os.environ, GIT_AUTHOR_DATE="2024-01-01T12:00:00Z",
               GIT_COMMITTER_DATE="2024-01-01T12:00:00Z", GIT_CONFIG_NOSYSTEM="1",
               GIT_CONFIG_GLOBAL=os.devnull)
    subprocess.run(["git", "-C", str(root), "-c", "user.name=Fixture",
                    "-c", "user.email=fixture@example.invalid", "-c", "commit.gpgSign=false",
                    *args], env=env, check=True, capture_output=True)


def main():
    p = argparse.ArgumentParser(description=__doc__)
    p.add_argument("before", type=Path, help="baseline reposcope.dll")
    p.add_argument("after", type=Path, help="candidate reposcope.dll")
    p.add_argument("--sizes", type=int, nargs="+", default=[64, 128, 256])
    p.add_argument("--trials", type=int, default=3)
    args = p.parse_args()
    if args.trials < 1 or min(args.sizes) < 2:
        p.error("Use at least one trial and two files")
    builds = [args.before.resolve(strict=True), args.after.resolve(strict=True)]
    with tempfile.TemporaryDirectory(prefix="reposcope-bench-") as tmp:
        for size in args.sizes:
            root = Path(tmp) / str(size)
            root.mkdir()
            git(root, "init", "-b", "main")
            for i in range(size):
                (root / f"file-{i}.txt").write_bytes(f"{i}\nsecond\n".encode("ascii"))
            git(root, "add", ".")
            git(root, "commit", "-m", "root")
            baseline, candidate = compare(root, builds, args.trials)
            print(f"root: {size} files | {baseline} -> {candidate} ms | identical JSON", flush=True)
            git(root, "checkout", "-b", "side")
            (root / "binary").write_bytes(b"\x00\x03\xff")
            git(root, "add", ".")
            git(root, "commit", "-m", "side")
            git(root, "checkout", "main")
            git(root, "mv", "file-0.txt", "renamed.txt")
            git(root, "rm", "file-1.txt")
            (root / "renamed.txt").write_bytes(b"0\nsecond\nextra\n")
            git(root, "add", ".")
            git(root, "commit", "-m", "rename and delete")
            git(root, "merge", "--no-ff", "side", "-m", "merge side")
            git(root, "commit", "--allow-empty", "-m", "empty")
            compare(root, builds, 1)
            print("  mixed history (rename, delete, binary, merge, empty): identical JSON", flush=True)


if __name__ == "__main__":
    main()
