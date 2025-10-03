using System;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace GitStorage.Storage
{
    using Hash;
    using Model;

    public class FileObjectStore
    {
        private readonly DirectoryInfo _objectsDir;
        private readonly IHashProvider _hashProvider;

        public FileObjectStore(string repoPath, IHashProvider? hashProvider = null)
        {
            if (repoPath == null) throw new ArgumentNullException(nameof(repoPath));
            _hashProvider = hashProvider ?? new Sha1HashProvider();
            var gitDir = Path.Combine(repoPath, ".git");
            _objectsDir = new DirectoryInfo(Path.Combine(gitDir, "objects"));
            if (!_objectsDir.Exists) _objectsDir.Create();
        }

        public ObjectId SaveObject(GitObject obj)
        {
            var body = obj.Serialize();
            var header = Encoding.ASCII.GetBytes($"{GetTypeName(obj.Type)} {body.Length}\0");
            var payload = new byte[header.Length + body.Length];
            Buffer.BlockCopy(header, 0, payload, 0, header.Length);
            Buffer.BlockCopy(body, 0, payload, header.Length, body.Length);

            var id = _hashProvider.ComputeHash(payload);

            var hex = id.ToHex();
            var dir = Path.Combine(_objectsDir.FullName, hex.Substring(0, 2));
            var file = hex.Substring(2);
            Directory.CreateDirectory(dir);
            var path = Path.Combine(dir, file);

            if (File.Exists(path)) return id; // already present

            // compress payload with zlib wrapper (RFC 1950) + deflate body so it's compatible with git
            var compressed = ZlibCompress(payload);
            var tmp = path + ".tmp" + Guid.NewGuid().ToString("N");
            File.WriteAllBytes(tmp, compressed);
            File.Move(tmp, path);

            return id;
        }

        private static byte[] ZlibCompress(byte[] data)
        {
            // zlib header: 0x78 0x9C is common for default compression
            using var ms = new MemoryStream();
            // write simple zlib header
            ms.WriteByte(0x78);
            ms.WriteByte(0x9C);
            using (var ds = new DeflateStream(ms, CompressionLevel.Optimal, true))
            {
                ds.Write(data, 0, data.Length);
            }
            // write adler32 checksum (4 bytes big-endian)
            var adler = Adler32(data);
            ms.WriteByte((byte)((adler >> 24) & 0xFF));
            ms.WriteByte((byte)((adler >> 16) & 0xFF));
            ms.WriteByte((byte)((adler >> 8) & 0xFF));
            ms.WriteByte((byte)(adler & 0xFF));
            return ms.ToArray();
        }

        private static uint Adler32(byte[] data)
        {
            const uint ModAdler = 65521;
            uint a = 1, b = 0;
            foreach (var t in data)
            {
                a = (a + t) % ModAdler;
                b = (b + a) % ModAdler;
            }
            return (b << 16) | a;
        }

        public Commit ReadCommit(ObjectId id)
        {
            var body = ReadRaw(id, out var type);
            if (type != ObjectType.Commit) throw new ObjectCorruptException("Object is not a commit");
            return Commit.Parse(body);
        }

        public Blob ReadBlob(ObjectId id)
        {
            var body = ReadRaw(id, out var type);
            if (type != ObjectType.Blob) throw new ObjectCorruptException("Object is not a blob");
            return new Blob(body);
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

        public byte[] ReadRaw(ObjectId id, out ObjectType type)
        {
            var hex = id.ToHex();
            var dir = Path.Combine(_objectsDir.FullName, hex.Substring(0, 2));
            var file = hex.Substring(2);
            var path = Path.Combine(dir, file);
            if (!File.Exists(path)) throw new ObjectNotFoundException($"Object {hex} not found");

            var compressed = File.ReadAllBytes(path);

            // detect zlib header (2 bytes) and adler32 footer (4 bytes)
            Stream deflateStreamSource;
            if (compressed.Length >= 6 && compressed[0] == 0x78)
            {
                // skip 2-byte header and ignore last 4-byte adler32
                int offset = 2;
                int count = compressed.Length - 6; // remove header(2) + adler(4)
                deflateStreamSource = new MemoryStream(compressed, offset, count, writable: false);
            }
            else
            {
                // assume raw deflate stream
                deflateStreamSource = new MemoryStream(compressed, writable: false);
            }

            using (deflateStreamSource)
            {
                using var ds = new DeflateStream(deflateStreamSource, CompressionMode.Decompress);
                using var outMs = new MemoryStream();
                ds.CopyTo(outMs);
                var payload = outMs.ToArray();

                // header: "{type} {size}\0"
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
        }
    }
}
