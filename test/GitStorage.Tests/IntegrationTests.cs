using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using GitStorage.Model;
using GitStorage.Storage;
using GitStorage.Hash;
using Xunit;

namespace GitStorage.Tests
{
    public class IntegrationTests
    {
        private static bool GitAvailable()
        {
            try
            {
                var psi = new ProcessStartInfo("git", "--version") { RedirectStandardOutput = true, UseShellExecute = false };
                using var p = Process.Start(psi);
                if (p is null) return false;
                p.WaitForExit(2000);
                return p.ExitCode == 0;
            }
            catch { return false; }
        }

        private static string RunGit(string workingDir, string args, string? input = null)
        {
            var psi = new ProcessStartInfo("git", args)
            {
                RedirectStandardOutput = true,
                RedirectStandardInput = input != null,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
                WorkingDirectory = workingDir
            };
            using var p = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start git process");
            if (input != null)
            {
                // write input and close stdin to signal EOF
                p.StandardInput.Write(input);
                p.StandardInput.Close();
            }
            var outStr = p.StandardOutput.ReadToEnd();
            var err = p.StandardError.ReadToEnd();
            p.WaitForExit();
            if (p.ExitCode != 0) throw new InvalidOperationException($"git failed: {err}");
            return outStr.Trim();
        }

        [Fact]
        public void BlobTreeCommit_Flow_MatchesGitPlumbing()
        {
            if (!GitAvailable())
            {
                // Skip gracefully if git is not available in environment
                Console.WriteLine("git not available; skipping integration test");
                return;
            }

            var tmp = Path.Combine(Path.GetTempPath(), "git-integration-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tmp);
            try
            {
                // initialize git repo
                RunGit(tmp, "init -q");

                var store = new FileObjectStore(tmp, new Sha1HashProvider());

                // blob
                var content = Encoding.UTF8.GetBytes("integration content\n");
                var blob = new Blob(content);
                var blobId = store.SaveObject(blob);

                // compute git blob hash via plumbing
                var gitBlobHash = RunGit(tmp, "hash-object -t blob --stdin", Encoding.UTF8.GetString(content));
                Console.WriteLine($"store blobId = {blobId.ToHex()}");
                Console.WriteLine($"git   blobId = {gitBlobHash}");
                Assert.Equal(blobId.ToHex(), gitBlobHash);

                // tree (single entry)
                var tree = new Tree(new[] { new Tree.Entry("100644", "file.txt", blobId) });
                var treeId = store.SaveObject(tree);

                // build mktree input
                var mktreeInput = $"100644 blob {blobId.ToHex()}\tfile.txt\n";
                var gitTreeHash = RunGit(tmp, "mktree", mktreeInput);
                Console.WriteLine($"store treeId = {treeId.ToHex()}");
                Console.WriteLine($"git   treeId = {gitTreeHash}");
                Assert.Equal(treeId.ToHex(), gitTreeHash);

                // commit
                var author = "author Test <test@example.com> 1620000000 +0000";
                var committer = "committer Test <test@example.com> 1620000001 +0000";
                var message = "Integration commit\n";
                var commit = new Commit(treeId, null, author, committer, message);
                var commitId = store.SaveObject(commit);

                // compute git commit hash by hashing the exact commit body via git
                var commitBody = Encoding.UTF8.GetString(commit.Serialize());
                var gitCommitHash = RunGit(tmp, "hash-object -t commit --stdin", commitBody);
                Console.WriteLine($"store commitId = {commitId.ToHex()}");
                Console.WriteLine($"git   commitId = {gitCommitHash}");
                Assert.Equal(commitId.ToHex(), gitCommitHash);
            }
            finally
            {
                try { Directory.Delete(tmp, true); } catch { }
            }
        }
    }
}
