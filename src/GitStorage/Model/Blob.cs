using System;

namespace GitStorage.Model
{
    public sealed class Blob : GitObject
    {
        public override ObjectType Type => ObjectType.Blob;

        public byte[] Content { get; }

        public Blob(byte[] content)
        {
            Content = content ?? throw new ArgumentNullException(nameof(content));
        }

        public override byte[] Serialize() => (byte[])Content.Clone();
    }
}
