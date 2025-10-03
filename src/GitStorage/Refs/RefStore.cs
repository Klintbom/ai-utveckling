using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GitStorage.Refs
{
    using Model;

    /// <summary>
    /// Simple refs storage supporting lightweight refs, symbolic HEAD, listing and reading packed-refs.
    /// </summary>
    public class RefStore
    {
        private readonly DirectoryInfo _gitDir;

        public RefStore(string repoPath)
        {
            if (repoPath == null) throw new ArgumentNullException(nameof(repoPath));
            var git = Path.Combine(repoPath, ".git");
            _gitDir = new DirectoryInfo(git);
            if (!_gitDir.Exists) _gitDir.Create();
        }

        public void WriteRef(string refName, ObjectId id)
        {
            var path = Path.Combine(_gitDir.FullName, refName.Replace('/', Path.DirectorySeparatorChar));
            var dir = Path.GetDirectoryName(path)!;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            var tmp = path + ".tmp" + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, id.ToHex() + "\n");
            File.Move(tmp, path);
        }

        public ObjectId ReadRef(string refName)
        {
            var path = Path.Combine(_gitDir.FullName, refName.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(path)) throw new FileNotFoundException($"Ref {refName} not found");
            var txt = File.ReadAllText(path).Trim();
            return ObjectId.FromHex(txt);
        }

        /// <summary>
        /// Write HEAD as a direct id (non-symbolic).
        /// </summary>
        public void WriteHead(ObjectId id)
        {
            var path = Path.Combine(_gitDir.FullName, "HEAD");
            var tmp = path + ".tmp" + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, id.ToHex() + "\n");
            File.Move(tmp, path);
        }

        /// <summary>
        /// Write HEAD as a symbolic ref (e.g. "refs/heads/main").
        /// </summary>
        public void WriteHeadRef(string refName)
        {
            var path = Path.Combine(_gitDir.FullName, "HEAD");
            var tmp = path + ".tmp" + Guid.NewGuid().ToString("N");
            File.WriteAllText(tmp, "ref: " + refName + "\n");
            File.Move(tmp, path);
        }

        /// <summary>
        /// Read HEAD, resolving symbolic refs if necessary.
        /// </summary>
        public ObjectId ReadHead()
        {
            var path = Path.Combine(_gitDir.FullName, "HEAD");
            if (!File.Exists(path)) throw new FileNotFoundException("HEAD not found");
            var txt = File.ReadAllText(path).Trim();
            if (txt.StartsWith("ref: "))
            {
                var refName = txt.Substring(5).Trim();
                return ReadRef(refName);
            }
            return ObjectId.FromHex(txt);
        }

        /// <summary>
        /// List refs under the `refs` directory and entries from packed-refs.
        /// Returns a map of refName->ObjectId.
        /// </summary>
        public IDictionary<string, ObjectId> ListRefs(string prefix = "refs")
        {
            var result = new Dictionary<string, ObjectId>(StringComparer.Ordinal);

            var refsDir = Path.Combine(_gitDir.FullName, prefix);
            if (Directory.Exists(refsDir))
            {
                foreach (var file in Directory.EnumerateFiles(refsDir, "*", SearchOption.AllDirectories))
                {
                    var rel = Path.GetRelativePath(_gitDir.FullName, file).Replace(Path.DirectorySeparatorChar, '/');
                    try
                    {
                        var id = ObjectId.FromHex(File.ReadAllText(file).Trim());
                        result[rel] = id;
                    }
                    catch { /* ignore malformed */ }
                }
            }

            // read packed-refs
            var packed = Path.Combine(_gitDir.FullName, "packed-refs");
            if (File.Exists(packed))
            {
                foreach (var line in File.ReadAllLines(packed))
                {
                    var l = line.Trim();
                    if (l.Length == 0) continue;
                    if (l.StartsWith("#")) continue;
                    if (l.StartsWith("^")) continue; // peeled entry; ignore
                    var sp = l.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                    if (sp.Length >= 2)
                    {
                        try
                        {
                            var id = ObjectId.FromHex(sp[0]);
                            var name = sp[1];
                            result[name] = id;
                        }
                        catch { }
                    }
                }
            }

            return result;
        }
    }
}
