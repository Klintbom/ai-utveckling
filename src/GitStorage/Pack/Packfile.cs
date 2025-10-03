using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace GitStorage.Pack
{
    using Model;
    using Hash;

    // Very small packfile format (not compatible with Git packs):
    // [u32 count] { [u32 len] [payload bytes] }
    // payload bytes are the raw git payload (header+body) as used for hashing.
    public static class Packfile
    {
        public static void Create(string path, IEnumerable<byte[]> payloads)
        {
            using var fs = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None);
            var bw = new BinaryWriter(fs);
            var list = payloads.ToList();
            bw.Write((uint)list.Count);
            foreach (var p in list)
            {
                bw.Write((uint)p.Length);
                bw.Write(p);
            }
        }

        public static IReadOnlyDictionary<ObjectId, byte[]> ReadAll(string path, IHashProvider hashProvider)
        {
            using var fs = File.OpenRead(path);
            var br = new BinaryReader(fs);
            var count = br.ReadUInt32();
            var dict = new Dictionary<ObjectId, byte[]>();
            for (uint i = 0; i < count; i++)
            {
                var len = br.ReadUInt32();
                var data = br.ReadBytes((int)len);
                var id = hashProvider.ComputeHash(data);
                dict[id] = data;
            }
            return dict;
        }
    }
}
