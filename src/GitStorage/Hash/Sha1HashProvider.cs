using System.Security.Cryptography;

namespace GitStorage.Hash
{
    using Model;

    public class Sha1HashProvider : IHashProvider
    {
        public string Name => "SHA-1";

        public ObjectId ComputeHash(byte[] data)
        {
            using var sha1 = SHA1.Create();
            var hash = sha1.ComputeHash(data);
            return new ObjectId(hash);
        }
    }
}
