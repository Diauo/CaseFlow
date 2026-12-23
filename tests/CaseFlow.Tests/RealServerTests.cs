using System.IO.Compression;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Nodes;
using CaseFlow;
internal static class RealServerTests
{
 public static async Task Run(string url,string profile)
 {
  var uri=new Uri(url);if(!uri.IsLoopback)throw new InvalidOperationException("Verification targets isolated loopback server only");
  using var client=new HttpClient(new HttpClientHandler{ServerCertificateCustomValidationCallback=HttpClientHandler.DangerousAcceptAnyServerCertificateValidator}){BaseAddress=uri};
  client.DefaultRequestHeaders.Add("Cookie","PHPSESSID="+profile);client.DefaultRequestHeaders.Add("responsecompressed","0");
  async Task<string> Request(string path,string? body)
  {
   using var message=new HttpRequestMessage(body==null?HttpMethod.Get:HttpMethod.Post,path);
   if(body!=null)
   {
    using var compressed=new MemoryStream();using(var stream=new ZLibStream(compressed,CompressionLevel.Optimal,true)){var bytes=System.Text.Encoding.UTF8.GetBytes(body);stream.Write(bytes);}
    message.Content=new ByteArrayContent(compressed.ToArray());
   }
   using var response=await client.SendAsync(message);if(!response.IsSuccessStatusCode)throw new IOException($"Http response status code: {(int)response.StatusCode}");
   var result=await response.Content.ReadAsByteArrayAsync();
   if(result.Length>2&&result[0]==0x78){using var source=new MemoryStream(result);using var z=new ZLibStream(source,CompressionMode.Decompress);using var output=new MemoryStream();z.CopyTo(output);result=output.ToArray();}
   return System.Text.Encoding.UTF8.GetString(result);
  }
  var root=Path.Combine(Path.GetTempPath(),"caseflow-real-http-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(root);
  try
  {
   var storage=new FlowStorage(root,url,profile,p=>Request(p,null),(p,b)=>Request(p,b));
   var doc=await storage.Load();long before=doc.revision;long ack=await storage.Save(doc);
   if(ack!=before+1||doc.revision!=before||storage.Mode!=StorageMode.Server)throw new Exception("Real native storage save contract failed");
   var loaded=await storage.Load();if(loaded.revision!=ack||!JsonNode.DeepEquals(JsonNode.Parse(JsonSerializer.Serialize(loaded.containers)),JsonNode.Parse(JsonSerializer.Serialize(doc.containers))))throw new Exception("Real native storage readback differs");
   if(File.Exists(storage.LocalPath))throw new Exception("Server-authoritative save wrote a local authority file");
   Console.WriteLine("PASS: production FlowStorage selects actual isolated SPT server and saves with exact native acknowledgement");
   Console.WriteLine("PASS: production FlowStorage actual HTTP readback equals saved rules with no local authority writes");
  }
  finally{Directory.Delete(root,true);}
 }
}
