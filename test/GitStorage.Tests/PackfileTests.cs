using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using GitStorage.Pack;
using GitStorage.Hash;
using Xunit;

namespace GitStorage.Tests
{
    public class PackfileTests : IDisposable
    {
        private readonly string _tmp;

        public PackfileTests()
        {
            _tmp = Path.Combine(Path.GetTempPath(), "pack-test-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tmp);
        }

        public void Dispose()
        {
            try { Directory.Delete(_tmp, true); } catch { }
        }

        [Fact]
        public void CreateAndRead_Packfile()
        {
            var hp = new Sha1HashProvider();
            var payloads = new List<byte[]>
            {
                Encoding.UTF8.GetBytes("blob 4\0test"),
                Encoding.UTF8.GetBytes("blob 6\0hello!"),
            };

            var path = Path.Combine(_tmp, "pack.bin");
            Packfile.Create(path, payloads);

            var all = Packfile.ReadAll(path, hp);
            Assert.Equal(2, all.Count);
            foreach (var p in payloads)
            {
                var id = hp.ComputeHash(p);
                Assert.True(all.ContainsKey(id));
            }
        }
    }
}
