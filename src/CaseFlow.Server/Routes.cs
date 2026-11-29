using System.Collections.Concurrent;
using System.Text.Json;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Utils;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Modding;
using SPTarkov.Server.Core.Utils;
namespace CaseFlow.Server;

public sealed class SaveRequest:IRequestData
{
 public long baseRevision{get;set;}
 public FlowDocument? document{get;set;}
}
[Injectable(InjectionType.Singleton)]
public sealed class ConfigStore(ProfileDataService data,SaveServer saves)
{
 const string Key="com.caseflow.quickstack";
 readonly ConcurrentDictionary<string,SemaphoreSlim> locks=new();
 // Only disk-confirmed immutable snapshots enter this map. ProfileDataService updates its cache BEFORE IO.
 readonly ConcurrentDictionary<string,FlowDocument> durable=new();
 public object Ping()=>new{mod="CaseFlow",api=1,schemaVersion=1,version="0.1.0"};
 bool Authorized(MongoId session)=>session!=MongoId.Empty() && saves.ProfileExists(session);
 static FlowDocument Clone(FlowDocument document)=>JsonSerializer.Deserialize<FlowDocument>(JsonSerializer.Serialize(document))!;
 async Task<FlowDocument> Current(MongoId session,CancellationToken ct)
 {
  if(durable.TryGetValue(session,out var document))return document;
  document=await data.GetProfileDataAsync<FlowDocument>(session,Key,ct)??new FlowDocument();
  Validate(document);durable[session]=Clone(document);return durable[session];
 }
 public async Task<object> Load(MongoId session,CancellationToken ct)
 {
  if(!Authorized(session))return new{ok=false,error="invalid-session"};
  var gate=locks.GetOrAdd(session,_=>new SemaphoreSlim(1,1));await gate.WaitAsync(ct);
  try{return new{ok=true,document=Clone(await Current(session,ct))};}
  catch(Exception ex){Console.Error.WriteLine("[CaseFlow] Load failed: "+ex);return new{ok=false,error="storage-load-failed"};}
  finally{gate.Release();}
 }
 public async Task<object> Save(MongoId session,SaveRequest? request,CancellationToken ct)
 {
  if(!Authorized(session))return new{ok=false,error="invalid-session"};
  if(request?.document==null)return new{ok=false,error="missing-document"};
  try{Validate(request.document);}catch(InvalidDataException ex){return new{ok=false,error=ex.Message};}
  var gate=locks.GetOrAdd(session,_=>new SemaphoreSlim(1,1));await gate.WaitAsync(ct);
  try
  {
   var current=await Current(session,ct);
   if(request.baseRevision!=current.revision)return new{ok=false,error="revision-conflict",revision=current.revision};
   var next=Clone(request.document);next.revision=checked(current.revision+1);
   // FileUtil.WriteFileAsync uses flushed temporary + atomic rename; we rely on that native implementation.
   await data.SaveProfileDataAsync(session,Key,next,ct);
   durable[session]=next;
   return new{ok=true,revision=next.revision};
  }
  catch(Exception ex){Console.Error.WriteLine("[CaseFlow] Save failed; not acknowledged: "+ex);return new{ok=false,error="storage-save-failed"};}
  finally{gate.Release();}
 }
 public static void Validate(FlowDocument doc)
 {
  static bool Id(string? x)=>x is {Length:24}&&x.All(Uri.IsHexDigit);
  if(doc.schemaVersion!=1||doc.revision<0||doc.containers==null||doc.containers.Count>4096)throw new InvalidDataException("invalid-schema-or-container-count");
  foreach(var (id,rule) in doc.containers)
  {
   if(!Id(id)||rule==null||!Id(rule.templateId)||rule.whitelist?.templateIds==null||rule.whitelist.templateIds.Count>16384||rule.whitelist.templateIds.Any(x=>!Id(x)))throw new InvalidDataException("invalid-rule");
   rule.whitelist.templateIds=rule.whitelist.templateIds.Distinct(StringComparer.Ordinal).ToList();
  }
 }
}
[Injectable]
public sealed class CaseFlowRouter:StaticRouter
{
 public CaseFlowRouter(JsonUtil json,ConfigStore store):base(json,new RouteAction[]{
  new("/caseflow/ping",(url,body,session,output,ct)=>ValueTask.FromResult<object>(json.Serialize(store.Ping())!)),
  new("/caseflow/load",async(url,body,session,output,ct)=>json.Serialize(await store.Load(session,ct))!),
  new RouteAction<SaveRequest>("/caseflow/save",async(url,body,session,output,ct)=>json.Serialize(await store.Save(session,body,ct))!)
 }){}
}
