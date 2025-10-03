using System;
using GitStorage.Refs;
using GitStorage.Model;

var tmp = args.Length > 0 ? args[0] : System.IO.Path.Combine(System.IO.Path.GetTempPath(), "ref-runner-" + Guid.NewGuid().ToString("N"));
System.IO.Directory.CreateDirectory(tmp);
var rs = new RefStore(tmp);
var id = ObjectId.FromHex("0123456789abcdef0123456789abcdef01234567");
rs.WriteRef("refs/heads/main", id);
rs.WriteHeadRef("refs/heads/main");
Console.WriteLine("wrote refs/heads/main -> " + id.ToHex());
var head = rs.ReadHead();
Console.WriteLine("HEAD resolved -> " + head.ToHex());
