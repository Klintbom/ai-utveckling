using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using GitStorage.Hash;
using GitStorage.Model;
using GitStorage.Storage;
using Xunit;

namespace GitStorage.Tests
{
    public class TreeTests
    {
        private class TestTree : GitObject
        {
            public record Entry(string Mode, string Name, ObjectId Id);

            private readonly List<Entry> _entries;

            public TestTree(IEnumerable<Entry> entries)
            {
                _entries = entries.ToList();
            }

            public override ObjectType Type => ObjectType.Tree;

            public override byte[] Serialize()
            {
                // Serialize in canonical (sorted by filename bytes) order
                var sorted = _entries.OrderBy(e => Encoding.UTF8.GetBytes(e.Name), new ByteArrayComparer()).ToList();
                using var ms = new System.IO.MemoryStream();
                foreach (var e in sorted)
                {
                    var header = Encoding.ASCII.GetBytes($"{e.Mode} {e.Name}\0");
                    ms.Write(header, 0, header.Length);
                    var idBytes = e.Id.ToByteArray();
                    ms.Write(idBytes, 0, idBytes.Length);
                }
                return ms.ToArray();
            }
        }

        private static byte[] BuildCanonicalTreeBody(IEnumerable<TestTree.Entry> entries)
        {
            // Git canonical ordering is by the raw bytes of the filename. We'll sort by name bytes.
            var sorted = entries.OrderBy(e => Encoding.UTF8.GetBytes(e.Name), new ByteArrayComparer()).ToList();
            using var ms = new System.IO.MemoryStream();
            foreach (var e in sorted)
            {
                var header = Encoding.ASCII.GetBytes($"{e.Mode} {e.Name}\0");
                ms.Write(header, 0, header.Length);
                var idBytes = e.Id.ToByteArray();
                ms.Write(idBytes, 0, idBytes.Length);
            }
            return ms.ToArray();
        }

        private class ByteArrayComparer : IComparer<byte[]>
        {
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

        [Fact]
        public void Tree_Serialize_Save_Read_RoundTrip()
        {
            var store = new InMemoryObjectStore(new Sha1HashProvider());

            // create two blobs and save
            var b1 = new Blob(Encoding.UTF8.GetBytes("first\n"));
            var b2 = new Blob(Encoding.UTF8.GetBytes("second\n"));
            var id1 = store.SaveObject(b1);
            var id2 = store.SaveObject(b2);

            // entries in insertion order (unsorted)
            var entries = new List<TestTree.Entry>
            {
                new TestTree.Entry("100644", "z.txt", id2),
                new TestTree.Entry("100644", "a.txt", id1),
            };

            var tree = new TestTree(entries);

            // compute expected canonical body and id
            var expectedBody = BuildCanonicalTreeBody(entries);
            var hp = new Sha1HashProvider();
            var header = Encoding.ASCII.GetBytes($"tree {expectedBody.Length}\0");
            var payload = new byte[header.Length + expectedBody.Length];
            Buffer.BlockCopy(header, 0, payload, 0, header.Length);
            Buffer.BlockCopy(expectedBody, 0, payload, header.Length, expectedBody.Length);
            var expectedId = hp.ComputeHash(payload);

            // save the tree via the store (which will compute id over tree.Serialize())
            var savedId = store.SaveObject(tree);

            // ids should match the canonical expected id
            Assert.Equal(expectedId.ToHex(), savedId.ToHex());

            // read raw and verify body matches canonical body
            var readBody = store.ReadRaw(savedId, out var type);
            Assert.Equal(ObjectType.Tree, type);
            Assert.Equal(expectedBody, readBody);
        }
    }
}
