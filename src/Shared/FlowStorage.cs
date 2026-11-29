using System;
using System.IO;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
namespace CaseFlow;
public enum StorageMode { Unknown, Local, Server }
public sealed class SaveConflictException : IOException
{
 public long ServerRevision { get; }
 public SaveConflictException(long revision):base("配置保存版本冲突") {ServerRevision=revision;}
}
public class FlowStorage
{
 public StorageMode Mode { get; protected set; }
 public string Status { get; protected set; }="正在检测配置存储…";
 public string Profile { get; }
 public string LocalPath { get; }
 protected readonly Func<string,Task<string>> Get;
 protected readonly Func<string,string,Task<string>> Post;
 protected readonly TimeSpan Timeout;
 public FlowStorage(string configRoot,string host,string profile,Func<string,Task<string>> get,Func<string,string,Task<string>> post,TimeSpan? timeout=null)
 {
  if(!DocumentIO.IsId(profile))throw new InvalidDataException("当前玩家档案标识缺失或无效");
  Profile=profile;LocalPath=Path.Combine(configRoot,"com.caseflow.quickstack",DocumentIO.ServerKey(host),profile+".json");Get=get;Post=post;Timeout=timeout??TimeSpan.FromSeconds(8);
 }
 async Task<T> Timed<T>(Task<T> task)
 {
  if(await Task.WhenAny(task,Task.Delay(Timeout)).ConfigureAwait(false)!=task)
  { _=task.ContinueWith(t=>{var observed=t.Exception;},TaskContinuationOptions.OnlyOnFaulted);throw new TimeoutException("CaseFlow 请求超时，未改变配置存储模式"); }
  return await task.ConfigureAwait(false);
 }
 public virtual async Task<FlowDocument> Load()
 {
  if(Mode==StorageMode.Unknown)
  {
   string ping;
   try{ping=await Timed(Get("/caseflow/ping")).ConfigureAwait(false);}
   // SPT 4.1 formats HttpStatusCode as its enum name (NotFound), not numeric 404.
   // Only an exact missing ping status proves absence; other errors retain authority.
   catch(Exception ex) when(string.Equals(ex.Message,"Http response status code: NotFound",StringComparison.OrdinalIgnoreCase)||string.Equals(ex.Message,"Http response status code: 404",StringComparison.OrdinalIgnoreCase))
   {Mode=StorageMode.Local;Status="本地配置";return DocumentIO.Load(LocalPath);}
   var obj=JObject.Parse(ping);
   if((string?)obj["mod"]!="CaseFlow"||(int?)obj["api"]!=1||(int?)obj["schemaVersion"]!=1)throw new InvalidDataException("CaseFlow 服务端接口版本不兼容");
   Mode=StorageMode.Server;
  }
  if(Mode==StorageMode.Local)return DocumentIO.Load(LocalPath);
  var response=JObject.Parse(await Timed(Get("/caseflow/load")).ConfigureAwait(false));
  if((bool?)response["ok"]!=true)throw new IOException((string?)response["error"]??"服务端配置读取失败");
  var doc=DocumentIO.Parse(response["document"]?.ToString()??throw new InvalidDataException("服务端未返回配置文档"));
  Status="服务端配置（尚未确认可写入）";return doc;
 }
 public virtual async Task<long> Save(FlowDocument snapshot)
 {
  DocumentIO.Validate(snapshot);
  if(Mode==StorageMode.Local)
  {
   var next=DocumentIO.Parse(JsonConvert.SerializeObject(snapshot));next.revision=checked(snapshot.revision+1);
   DocumentIO.Save(LocalPath,next);Status="本地配置 · 已保存";return next.revision;
  }
  if(Mode!=StorageMode.Server)throw new IOException("尚未确定配置存储模式，当前编辑已保留在内存中");
  var response=JObject.Parse(await Timed(Post("/caseflow/save",JsonConvert.SerializeObject(new{baseRevision=snapshot.revision,document=snapshot}))).ConfigureAwait(false));
  if((bool?)response["ok"]!=true)
  {
   if((string?)response["error"]=="revision-conflict"&&(long?)response["revision"] is long current&&current>=0)throw new SaveConflictException(current);
   throw new IOException((string?)response["error"]??"服务端拒绝保存，当前编辑已保留");
  }
  long revision=(long?)response["revision"]??throw new InvalidDataException("保存结果缺少确认版本号");
  if(revision!=snapshot.revision+1)throw new InvalidDataException("保存确认的版本号与预期不一致");
  Status="服务端配置 · 已保存";return revision;
 }
 string RecoveryPath=>LocalPath+".pending-"+Mode.ToString().ToLowerInvariant()+".json";
 public void Preserve(FlowDocument snapshot)
 {
  if(Mode==StorageMode.Unknown)throw new InvalidOperationException("尚未确定配置存储模式，无法写入编辑恢复记录");
  DocumentIO.Save(RecoveryPath,snapshot);
 }
 public FlowDocument? Recovery()
 {
  if(Mode==StorageMode.Unknown)return null;
  if(File.Exists(RecoveryPath))return DocumentIO.Load(RecoveryPath);
  return File.Exists(RecoveryPath+".bak")?DocumentIO.Parse(File.ReadAllText(RecoveryPath+".bak")):null;
 }
 public void ClearRecovery()
 {
  if(Mode==StorageMode.Unknown)return;
  if(File.Exists(RecoveryPath))File.Delete(RecoveryPath);
  if(File.Exists(RecoveryPath+".bak"))File.Delete(RecoveryPath+".bak");
 }
}
