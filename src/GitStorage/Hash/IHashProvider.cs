using System;

namespace GitStorage.Hash
{
    using Model;

    public interface IHashProvider
    {
        ObjectId ComputeHash(byte[] data);
        string Name { get; }
    }
}
