using System;
using System.Linq;
using System.Text;
using GitStorage.Model;
using GitStorage.Storage;
using GitStorage.Hash;
using Xunit;

namespace GitStorage.Tests
{
    public class CommitTests
    {
        [Fact]
        public void Commit_Serialize_Parse_Roundtrip_Simple()
        {
            var store = new InMemoryObjectStore(new Sha1HashProvider());

            var treeId = ObjectId.FromHex("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa");
            var author = "author Alice <alice@example.com> 1620000000 +0000";
            var committer = "committer Alice <alice@example.com> 1620000001 +0000";
            var message = "Initial commit\n\nAdd README";

            var commit = new Commit(treeId, null, author, committer, message);
            var id = store.SaveObject(commit);

            // read raw and parse
            var read = store.ReadCommit(id);
            Assert.Equal(commit.Tree.ToHex(), read.Tree.ToHex());
            Assert.Equal(0, read.Parents.Count);
            Assert.Equal(author, read.Author);
            Assert.Equal(committer, read.Committer);
            Assert.Equal(message, read.Message);

            // serialize again and ensure id stable
            var id2 = store.SaveObject(read);
            Assert.Equal(id.ToHex(), id2.ToHex());
        }

        [Fact]
        public void Commit_Serialize_Parse_Roundtrip_Merge()
        {
            var store = new InMemoryObjectStore(new Sha1HashProvider());

            var treeId = ObjectId.FromHex("bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb");
            var p1 = ObjectId.FromHex("1111111111111111111111111111111111111111");
            var p2 = ObjectId.FromHex("2222222222222222222222222222222222222222");
            var author = "author Bob <bob@example.com> 1620001000 +0000";
            var committer = "committer Bob <bob@example.com> 1620001001 +0000";
            var message = "Merge branch 'feature'";

            var commit = new Commit(treeId, new[] { p1, p2 }, author, committer, message);
            var id = store.SaveObject(commit);

            var read = store.ReadCommit(id);
            Assert.Equal(commit.Tree.ToHex(), read.Tree.ToHex());
            Assert.Equal(2, read.Parents.Count);
            Assert.Equal(p1.ToHex(), read.Parents[0].ToHex());
            Assert.Equal(p2.ToHex(), read.Parents[1].ToHex());
            Assert.Equal(author, read.Author);
            Assert.Equal(committer, read.Committer);
            Assert.Equal(message, read.Message);

            var id2 = store.SaveObject(read);
            Assert.Equal(id.ToHex(), id2.ToHex());
        }
    }
}
