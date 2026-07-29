using System;
using System.IO;
using UnityEngine;
using Debug = UnityEngine.Debug;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace GitWorktreeLabel
{
    internal readonly struct GitInfo
    {
        public readonly string RootPath;
        public readonly string Branch;
        public readonly bool IsResolved;

        public GitInfo(string rootPath, string branch, bool isResolved)
        {
            RootPath = rootPath;
            Branch = branch;
            IsResolved = isResolved;
        }

        public static readonly GitInfo Unknown = new GitInfo(null, "unknown", false);

        public string FolderName => string.IsNullOrEmpty(RootPath) ? "unknown" : new DirectoryInfo(RootPath).Name;
    }

    internal static class GitInfoResolver
    {
        public static GitInfo Resolve()
        {
            var startDir = Path.GetDirectoryName(Application.dataPath) ?? Application.dataPath;

            if (TryResolveViaCli(startDir, out var cliInfo))
            {
                return cliInfo;
            }

            if (TryResolveViaFileSystem(startDir, out var fsInfo))
            {
                return fsInfo;
            }

            return GitInfo.Unknown;
        }

        private static bool TryResolveViaCli(string workingDir, out GitInfo info)
        {
            info = GitInfo.Unknown;
            try
            {
                if (!TryRunGit(workingDir, "rev-parse --show-toplevel", out var root))
                {
                    return false;
                }

                root = root.Trim().Replace('/', Path.DirectorySeparatorChar);

                string branch = "unknown";
                if (TryRunGit(workingDir, "rev-parse --abbrev-ref HEAD", out var branchOut))
                {
                    branch = branchOut.Trim();
                    if (branch == "HEAD")
                    {
                        if (TryRunGit(workingDir, "rev-parse --short HEAD", out var shortSha))
                        {
                            branch = shortSha.Trim();
                        }
                    }
                }

                info = new GitInfo(root, branch, true);
                return true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[GitWorktreeLabel] git CLI resolve failed: {e.Message}");
                return false;
            }
        }

        private static bool TryRunGit(string workingDir, string arguments, out string output)
        {
            output = null;
            var psi = new ProcessStartInfo("git", arguments)
            {
                WorkingDirectory = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = Process.Start(psi);
            if (process == null)
            {
                return false;
            }

            output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(3000);

            return process.ExitCode == 0 && !string.IsNullOrWhiteSpace(output);
        }

        private static bool TryResolveViaFileSystem(string startDir, out GitInfo info)
        {
            info = GitInfo.Unknown;
            var dir = new DirectoryInfo(startDir);

            while (dir != null)
            {
                var gitPath = Path.Combine(dir.FullName, ".git");
                if (Directory.Exists(gitPath))
                {
                    var branch = ReadBranchFromHeadFile(Path.Combine(gitPath, "HEAD"));
                    info = new GitInfo(dir.FullName, branch, true);
                    return true;
                }

                if (File.Exists(gitPath))
                {
                    // Worktree layout: ".git" is a file containing "gitdir: <path-to-worktree-metadata>"
                    var contents = File.ReadAllText(gitPath).Trim();
                    const string prefix = "gitdir:";
                    if (contents.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        var worktreeGitDir = contents.Substring(prefix.Length).Trim();
                        if (!Path.IsPathRooted(worktreeGitDir))
                        {
                            worktreeGitDir = Path.GetFullPath(Path.Combine(dir.FullName, worktreeGitDir));
                        }

                        var branch = ReadBranchFromHeadFile(Path.Combine(worktreeGitDir, "HEAD"));
                        info = new GitInfo(dir.FullName, branch, true);
                        return true;
                    }
                }

                dir = dir.Parent;
            }

            return false;
        }

        private static string ReadBranchFromHeadFile(string headFilePath)
        {
            if (!File.Exists(headFilePath))
            {
                return "unknown";
            }

            var content = File.ReadAllText(headFilePath).Trim();
            const string refPrefix = "ref: refs/heads/";
            if (content.StartsWith(refPrefix, StringComparison.Ordinal))
            {
                return content.Substring(refPrefix.Length);
            }

            // Detached HEAD: file contains the commit sha directly.
            return content.Length >= 7 ? content.Substring(0, 7) : content;
        }
    }
}
