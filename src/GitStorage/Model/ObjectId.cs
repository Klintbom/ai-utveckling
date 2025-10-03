using System;
using System.Linq;

namespace GitStorage.Model
{
    public readonly struct ObjectId : IEquatable<ObjectId>
    {
        private readonly byte[] _bytes; // keep private copy

        public static int Length => 20; // SHA-1

        public ObjectId(byte[] bytes)
        {
            if (bytes == null) throw new ArgumentNullException(nameof(bytes));
            if (bytes.Length != Length) throw new ArgumentException($"ObjectId must be {Length} bytes");
            _bytes = (byte[])bytes.Clone();
        }

        public static ObjectId FromHex(string hex)
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length != Length * 2) throw new ArgumentException($"Hex length must be {Length*2}");
            var bytes = new byte[Length];
            for (int i = 0; i < Length; i++)
            {
                bytes[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
            }
            return new ObjectId(bytes);
        }

        public string ToHex()
        {
            return BitConverter.ToString(_bytes).Replace("-", "").ToLowerInvariant();
        }

        public byte[] ToByteArray() => (byte[])_bytes.Clone();

        public bool Equals(ObjectId other) => _bytes.SequenceEqual(other._bytes);

        public override bool Equals(object? obj) => obj is ObjectId o && Equals(o);

        public override int GetHashCode()
        {
            // Use first 4 bytes for hashcode
            return BitConverter.ToInt32(_bytes, 0);
        }

        public override string ToString() => ToHex();
    }
}
