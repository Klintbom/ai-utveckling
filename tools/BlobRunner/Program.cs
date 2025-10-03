using System;
using System.Text;
using GitStorage.Model;
using GitStorage.Storage;
using GitStorage.Hash;

var tmp = args.Length > 0 ? args[0] : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "git-integration-" + Guid.NewGuid().ToString("N"));
System.IO.Directory.CreateDirectory(tmp);
var store = new FileObjectStore(tmp, new Sha1HashProvider());
var content = Encoding.UTF8.GetBytes("integration content\n");
var blob = new Blob(content);
var id = store.SaveObject(blob);
Console.WriteLine(id.ToHex());
Console.WriteLine("path: " + System.IO.Path.Combine(tmp, ".git", "objects", id.ToHex().Substring(0,2), id.ToHex().Substring(2)));

// print payload for external verification
var header = Encoding.ASCII.GetBytes($"blob {content.Length}\0");
var payload = new byte[header.Length + content.Length];
Buffer.BlockCopy(header, 0, payload, 0, header.Length);
Buffer.BlockCopy(content, 0, payload, header.Length, content.Length);
using var sha = System.Security.Cryptography.SHA1.Create();
var h = sha.ComputeHash(payload);
Console.WriteLine(BitConverter.ToString(h).Replace("-","").ToLowerInvariant());
