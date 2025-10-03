using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace GitStorage.Storage
{
    using Hash;
    using Model;

    /// <summary>
    /// A simple in-memory object store useful for fast unit tests.
    /// Stores the full payload (header + body) uncompressed.
    /// </summary>
    public class InMemoryObjectStore
    {
        private readonly ConcurrentDictionary<string, byte[]> _store = new();
        private readonly IHashProvider _hashProvider;

        public InMemoryObjectStore(IHashProvider? hashProvider = null)
        {
            _hashProvider = hashProvider ?? new Hash.Sha1HashProvider();
        }

        public ObjectId SaveObject(GitObject obj)
        {
            var body = obj.Serialize();
            var header = Encoding.ASCII.GetBytes($"{GetTypeName(obj.Type)} {body.Length}\0");
            var payload = new byte[header.Length + body.Length];
            Buffer.BlockCopy(header, 0, payload, 0, header.Length);
            Buffer.BlockCopy(body, 0, payload, header.Length, body.Length);

            var id = _hashProvider.ComputeHash(payload);
            _store.TryAdd(id.ToHex(), payload);
            return id;
        }

        public bool Exists(ObjectId id) => _store.ContainsKey(id.ToHex());

        public byte[] ReadRaw(ObjectId id, out ObjectType type)
        {
            if (!_store.TryGetValue(id.ToHex(), out var payload)) throw new ObjectNotFoundException($"Object {id} not found");

            int nul = Array.IndexOf(payload, (byte)0);
            if (nul <= 0) throw new ObjectCorruptException("Invalid object header");
            var header = Encoding.ASCII.GetString(payload, 0, nul);
            var parts = header.Split(' ');
            if (parts.Length != 2) throw new ObjectCorruptException("Invalid header parts");
            var typeName = parts[0];
            type = typeName switch
            {
                "blob" => ObjectType.Blob,
                "tree" => ObjectType.Tree,
                "commit" => ObjectType.Commit,
                "tag" => ObjectType.Tag,
                _ => throw new ObjectCorruptException("Unknown object type")
            };

            int size = int.Parse(parts[1]);
            var body = new byte[size];
            Buffer.BlockCopy(payload, nul + 1, body, 0, size);
            return body;
        }

        public Blob ReadBlob(ObjectId id)
        {
            var body = ReadRaw(id, out var type);
            if (type != ObjectType.Blob) throw new ObjectCorruptException("Object is not a blob");
            return new Blob(body);
        }

        public Commit ReadCommit(ObjectId id)
        {
            var body = ReadRaw(id, out var type);
            if (type != ObjectType.Commit) throw new ObjectCorruptException("Object is not a commit");
            return Commit.Parse(body);
        }

        public Tree ReadTree(ObjectId id)
        {
            var body = ReadRaw(id, out var type);
            if (type != ObjectType.Tree) throw new ObjectCorruptException("Object is not a tree");
            return Tree.Parse(body);
        }

        private static string GetTypeName(ObjectType t) => t switch
        {
            ObjectType.Blob => "blob",
            ObjectType.Tree => "tree",
            ObjectType.Commit => "commit",
            ObjectType.Tag => "tag",
            _ => throw new ArgumentOutOfRangeException(nameof(t))
        };
    }
}
