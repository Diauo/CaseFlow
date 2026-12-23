using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
namespace CaseFlow;
public static class DocumentIO
{
 static readonly JsonSerializerOptions ReadOptions=new JsonSerializerOptions{PropertyNameCaseInsensitive=false};
 static readonly JsonSerializerOptions WriteOptions=new JsonSerializerOptions{WriteIndented=true};
 public static FlowDocument Load(string path)
 {
  if (!File.Exists(path)) return new FlowDocument();
  try { return Parse(File.ReadAllText(path)); }
  catch (Exception first) when (first is IOException || first is JsonException || first is InvalidDataException)
  {
   if (!File.Exists(path+".bak")) throw;
   return Parse(File.ReadAllText(path+".bak"));
  }
 }
 public static FlowDocument Parse(string json)
 {
  var doc=JsonSerializer.Deserialize<FlowDocument>(json,ReadOptions) ?? throw new InvalidDataException("Empty CaseFlow document");
  Validate(doc); return doc;
 }
 public static string Serialize(FlowDocument doc,bool indented=false)=>JsonSerializer.Serialize(doc,indented?WriteOptions:ReadOptions);
 public static void Save(string path, FlowDocument doc)
 {
  Validate(doc);
  Directory.CreateDirectory(Path.GetDirectoryName(path)!);
  string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
  try
  {
   using (var stream=new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
   { var bytes=Encoding.UTF8.GetBytes(Serialize(doc,true));stream.Write(bytes,0,bytes.Length);stream.Flush(true); }
   if (File.Exists(path)) File.Replace(temp,path,path+".bak"); else File.Move(temp,path);
  }
  finally { if (File.Exists(temp)) File.Delete(temp); }
 }
 public static string ServerKey(string host)
 {
  var uri=new Uri(host,UriKind.Absolute);
  if (uri.Scheme!="http" && uri.Scheme!="https") throw new InvalidDataException("Unsupported backend URI");
  string normalized=uri.GetComponents(UriComponents.SchemeAndServer|UriComponents.Path,UriFormat.UriEscaped).TrimEnd('/');
  using (var sha=SHA256.Create()) return string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(normalized)).Take(16).Select(b=>b.ToString("x2")));
 }
 public static bool IsId(string value) => value!=null && value.Length==24 && value.All(c=>(c>='0'&&c<='9')||(c>='a'&&c<='f')||(c>='A'&&c<='F'));
 public static void Validate(FlowDocument doc)
 {
  if(doc.schemaVersion!=1)throw new NotSupportedException("Unsupported CaseFlow schema; original file retained");
  if (doc.revision<0 || doc.containers==null || doc.containers.Count>4096) throw new InvalidDataException("Invalid CaseFlow document");
  foreach (var kv in doc.containers)
  {
   var rule=kv.Value;
   if (string.IsNullOrWhiteSpace(kv.Key)||rule==null||string.IsNullOrWhiteSpace(rule.templateId)||rule.whitelist==null||rule.whitelist.templateIds==null||rule.whitelist.templateIds.Count>16384||rule.whitelist.templateIds.Any(string.IsNullOrWhiteSpace)) throw new InvalidDataException("Invalid CaseFlow rule");
   rule.whitelist.templateIds=rule.whitelist.templateIds.Distinct(StringComparer.Ordinal).ToList();
  }
 }
}
