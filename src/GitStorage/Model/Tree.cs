using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace GitStorage.Model
{
    public sealed class Tree : GitObject
    {
        public override ObjectType Type => ObjectType.Tree;

        public sealed record Entry(string Mode, string Name, ObjectId Id);

        public IReadOnlyList<Entry> Entries { get; }

        public Tree(IEnumerable<Entry> entries)
        {
            Entries = entries?.ToList() ?? throw new ArgumentNullException(nameof(entries));
        }

        public override byte[] Serialize()
        {
            // canonical ordering: sort by filename bytes
            var sorted = Entries.OrderBy(e => Encoding.UTF8.GetBytes(e.Name), ByteArrayComparer.Instance).ToList();
            using var ms = new MemoryStream();
            foreach (var e in sorted)
            {
                var header = Encoding.ASCII.GetBytes($"{e.Mode} {e.Name}\0");
                ms.Write(header, 0, header.Length);
                var idBytes = e.Id.ToByteArray();
                ms.Write(idBytes, 0, idBytes.Length);
            }
            return ms.ToArray();
        }

        public static Tree Parse(byte[] body)
        {
            var entries = new List<Entry>();
            int i = 0;
            while (i < body.Length)
            {
                // read mode until space
                int sp = Array.IndexOf(body, (byte)' ', i);
                if (sp == -1) throw new ObjectCorruptException("Invalid tree entry: no space");
                var mode = Encoding.ASCII.GetString(body, i, sp - i);
                i = sp + 1;
                // read name until null
                int nul = Array.IndexOf(body, (byte)0, i);
                if (nul == -1) throw new ObjectCorruptException("Invalid tree entry: no null");
                var name = Encoding.UTF8.GetString(body, i, nul - i);
                i = nul + 1;
                // next 20 bytes are object id
                if (i + ObjectId.Length > body.Length) throw new ObjectCorruptException("Invalid tree entry: truncated id");
                var idBytes = new byte[ObjectId.Length];
                Buffer.BlockCopy(body, i, idBytes, 0, ObjectId.Length);
                var id = new ObjectId(idBytes);
                i += ObjectId.Length;
                entries.Add(new Entry(mode, name, id));
            }
            return new Tree(entries);
        }

        private class ByteArrayComparer : IComparer<byte[]>
        {
            public static readonly ByteArrayComparer Instance = new ByteArrayComparer();
            public int Compare(byte[]? x, byte[]? y)
            {
                if (ReferenceEquals(x, y)) return 0;
                if (x is null) return -1;
                if (y is null) return 1;
                int n = Math.Min(x.Length, y.Length);
                for (int i = 0; i < n; i++)
                {
                    int cmp = x[i].CompareTo(y[i]);
                    if (cmp != 0) return cmp;
                }
                return x.Length.CompareTo(y.Length);
            }
        }
    }
}
