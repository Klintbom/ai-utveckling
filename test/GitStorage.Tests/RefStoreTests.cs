using System;
using System.IO;
using GitStorage.Refs;
using GitStorage.Model;
using Xunit;

namespace GitStorage.Tests
{
    public class RefStoreTests : IDisposable
    {
        private readonly string _tmp;

        public RefStoreTests()
        {
            _tmp = Path.Combine(Path.GetTempPath(), "refstore-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tmp);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tmp, true); } catch { }
        }

        [Fact]
        public void WriteRead_Ref_And_HEAD()
        {
            var rs = new RefStore(_tmp);
            var id = ObjectId.FromHex("0123456789abcdef0123456789abcdef01234567");

            rs.WriteRef("refs/heads/main", id);
            var read = rs.ReadRef("refs/heads/main");
            Assert.Equal(id.ToHex(), read.ToHex());

            rs.WriteHead(id);
            var head = rs.ReadHead();
            Assert.Equal(id.ToHex(), head.ToHex());
        }

        [Fact]
        public void ReadMissingRef_Throws()
        {
            var rs = new RefStore(_tmp);
            Assert.Throws<FileNotFoundException>(() => rs.ReadRef("refs/heads/nope"));
            Assert.Throws<FileNotFoundException>(() => rs.ReadHead());
        }
    }
}
