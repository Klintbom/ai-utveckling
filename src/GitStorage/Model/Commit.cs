using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace GitStorage.Model
{
    public sealed class Commit : GitObject
    {
        public override ObjectType Type => ObjectType.Commit;

        public ObjectId Tree { get; init; }
        public IReadOnlyList<ObjectId> Parents { get; init; }
        public string Author { get; init; } = string.Empty; // raw author line
        public string Committer { get; init; } = string.Empty; // raw committer line
        public string Message { get; init; } = string.Empty;

        public Commit(ObjectId tree, IEnumerable<ObjectId>? parents = null, string? author = null, string? committer = null, string? message = null)
        {
            Tree = tree;
            Parents = parents?.ToList() ?? new List<ObjectId>();
            if (author is not null) Author = author;
            if (committer is not null) Committer = committer;
            if (message is not null) Message = message;
        }

        public override byte[] Serialize()
        {
            var sb = new StringBuilder();
            sb.Append("tree ").Append(Tree.ToHex()).Append('\n');
            foreach (var p in Parents)
            {
                sb.Append("parent ").Append(p.ToHex()).Append('\n');
            }
            if (!string.IsNullOrEmpty(Author)) sb.Append(Author).Append('\n');
            if (!string.IsNullOrEmpty(Committer)) sb.Append(Committer).Append('\n');
            sb.Append('\n');
            if (!string.IsNullOrEmpty(Message)) sb.Append(Message);

            return Encoding.UTF8.GetBytes(sb.ToString());
        }

        public static Commit Parse(byte[] body)
        {
            var s = Encoding.UTF8.GetString(body);
            var lines = s.Split(new[] { '\n' }, StringSplitOptions.None);
            int idx = 0;
            if (!lines[idx].StartsWith("tree ")) throw new ObjectCorruptException("Commit does not start with tree header");
            var treeHex = lines[idx].Substring(5).Trim();
            var tree = ObjectId.FromHex(treeHex);
            idx++;

            var parents = new List<ObjectId>();
            while (idx < lines.Length && lines[idx].StartsWith("parent "))
            {
                var phex = lines[idx].Substring(7).Trim();
                parents.Add(ObjectId.FromHex(phex));
                idx++;
            }

            string? author = null;
            string? committer = null;

            if (idx < lines.Length && lines[idx].StartsWith("author "))
            {
                author = lines[idx].Trim();
                idx++;
            }

            if (idx < lines.Length && lines[idx].StartsWith("committer "))
            {
                committer = lines[idx].Trim();
                idx++;
            }

            // skip one blank line
            if (idx < lines.Length && lines[idx] == string.Empty) idx++;

            // remainder is commit message
            var message = string.Join('\n', lines.Skip(idx));

            return new Commit(tree, parents, author, committer, message);
        }
    }
}
