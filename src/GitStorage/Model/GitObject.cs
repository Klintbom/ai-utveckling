using System;

namespace GitStorage.Model
{
    public abstract class GitObject
    {
        public abstract ObjectType Type { get; }

        // Body bytes only (without header "{type} {size}\0")
        public abstract byte[] Serialize();
    }
}
