using System;
using System.IO;
using System.Text;
using GitStorage.Model;
using GitStorage.Storage;
using GitStorage.Hash;
using Xunit;

namespace GitStorage.Tests
{
    public class BlobTests : IDisposable
    {
        private readonly string _tempDir;
        public BlobTests()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), "gitstorage-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }

        private class TestBlob : GitObject
        {
            public byte[] Content { get; }
            public TestBlob(byte[] content) { Content = content; }
            public override ObjectType Type => ObjectType.Blob;
            public override byte[] Serialize() => Content;
        }

        [Fact]
        public void SaveAndReadBlob_RoundTrip()
        {
            var store = new FileObjectStore(_tempDir, new Sha1HashProvider());
            var data = Encoding.UTF8.GetBytes("hello world\n");
            var blob = new TestBlob(data);

            var id = store.SaveObject(blob);

            // object file should exist
            var hex = id.ToHex();
            var dir = Path.Combine(_tempDir, ".git", "objects", hex.Substring(0, 2));
            var file = Path.Combine(dir, hex.Substring(2));
            Assert.True(File.Exists(file), "Object file should exist");

            // read raw
            var body = store.ReadRaw(id, out var type);
            Assert.Equal(ObjectType.Blob, type);
            Assert.Equal(data, body);
        }
    }
}
