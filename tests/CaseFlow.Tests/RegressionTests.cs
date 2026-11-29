using CaseFlow;
using Newtonsoft.Json;
internal static class RegressionTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static async Task Run()
 {
  var dir=Path.Combine(Path.GetTempPath(),"caseflow-regression-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
  try
  {
   // Controlled transport fault injection, not a claim of real game-network acceptance.
   var storage=new FlowStorage(dir,"https://example.invalid:16969","111111111111111111111111",_=>Task.FromException<string>(new Exception("Http response status code: 404")),(_,__)=>throw new Exception("Unexpected write"));
   await storage.Load();
   Check(storage.Mode==StorageMode.Local,"explicit unknown ping route chooses local authority");
   var nativeMissing=new FlowStorage(dir,"https://native.invalid","444444444444444444444444",_=>Task.FromException<string>(new Exception($"Http response status code: {System.Net.HttpStatusCode.NotFound}")),(_,__)=>throw new Exception("Unexpected write"));
   await nativeMissing.Load();
   Check(nativeMissing.Mode==StorageMode.Local,"native SPT NotFound status selects local authority on missing ping route");
   foreach(var error in new[]{"Http response status code: Unauthorized","Http response status code: InternalServerError","Http response status code: 4040","Arbitrary NotFound failure"})
   {
    var rejectedStatus=new FlowStorage(dir,"https://rejected.invalid","555555555555555555555555",_=>Task.FromException<string>(new Exception(error)),(_,__)=>throw new Exception("Unexpected write"));
    bool failed=false;try{await rejectedStatus.Load();}catch(Exception){failed=true;}
    Check(failed&&rejectedStatus.Mode==StorageMode.Unknown,"non-404 error never selects local authority: "+error);
   }
   var draft=new FlowDocument();draft.containers["box"]=new CaseRule{templateId="tpl"};
   storage.Preserve(draft);
   var restarted=new FlowStorage(dir,"https://example.invalid:16969","111111111111111111111111",_=>Task.FromException<string>(new Exception("Http response status code: 404")),(_,__)=>throw new Exception("Unexpected write"));
   await restarted.Load();
   Check(restarted.Recovery()?.containers.ContainsKey("box")==true,"last edit survives restart before debounced network save");
   Check(!File.Exists(storage.LocalPath),"pending edit journal is not authoritative configuration");
   long revision=await storage.Save(draft);
   Check(revision==1&&DocumentIO.Load(storage.LocalPath).containers.ContainsKey("box"),"local save confirms revision only after atomic disk persistence");
   Check(storage.Recovery()!=null,"saving a snapshot does not erase newer recovery implicitly");
   storage.ClearRecovery();Check(storage.Recovery()==null,"explicit acknowledged-generation cleanup removes recovery");
   const string ping="{\"mod\":\"CaseFlow\",\"api\":1,\"schemaVersion\":1}";
   int writes=0;bool failRead=false;bool conflict=true;bool failWrite=false;
   string load=JsonConvert.SerializeObject(new{ok=true,document=new FlowDocument{revision=7}});
   var server=new FlowStorage(dir,"https://example.invalid:16969","111111111111111111111111",p=>p.EndsWith("ping")?Task.FromResult(ping):failRead?Task.FromException<string>(new Exception("Http response status code: 404")):Task.FromResult(load),(_,json)=>{
    writes++;if(failWrite)return Task.FromException<string>(new IOException("offline"));
    return Task.FromResult(conflict?"{\"ok\":false,\"error\":\"revision-conflict\",\"revision\":9}":"{\"ok\":true,\"revision\":10}");
   });
   var remote=await server.Load();
   Check(server.Mode==StorageMode.Server&&remote.revision==7,"valid presence selects server authority");
   Check(server.Recovery()==null,"local and server pending journals never silently mix");
   failRead=true;bool readFailed=false;try{await server.Load();}catch(Exception){readFailed=true;}
   Check(readFailed&&server.Mode==StorageMode.Server,"404 on established server load does not select local authority");failRead=false;
   bool wasConflict=false;try{await server.Save(remote);}catch(SaveConflictException ex){wasConflict=ex.ServerRevision==9;}
   Check(wasConflict&&remote.revision==7,"conflict exposes remote revision without advancing acknowledged local revision");
   Check(writes==1,"conflict never triggers implicit overwrite");
   server.Preserve(remote);failWrite=true;
   try{await server.Save(remote);}catch(IOException){}
   Check(server.Mode==StorageMode.Server&&server.Recovery()?.revision==7,"server write failure retains journal and authority");
   Check(DocumentIO.Load(storage.LocalPath).revision==1,"server failure never overwrites authoritative local file");
   failWrite=false;conflict=false;remote.revision=9;
   Check(await server.Save(remote)==10&&remote.revision==9,"explicit fresh-base save needs exact acknowledgement and does not mutate caller snapshot");
   var pending=new TaskCompletionSource<string>();
   var slow=new FlowStorage(dir,"https://slow.invalid","222222222222222222222222",_=>pending.Task,(_,__)=>Task.FromResult(""),TimeSpan.FromMilliseconds(20));
   bool timedOut=false;try{await slow.Load();}catch(TimeoutException){timedOut=true;}
   Check(timedOut&&slow.Mode==StorageMode.Unknown,"timeout cannot prove missing component or choose local");
   pending.SetResult(ping);await Task.Delay(20);
   Check(slow.Mode==StorageMode.Unknown,"late ping cannot switch authority after timeout");
   var wrong=new FlowStorage(dir,"https://wrong.invalid","333333333333333333333333",_=>Task.FromResult("{\"mod\":\"Other\"}"),(_,__)=>Task.FromResult(""));
   bool rejected=false;try{await wrong.Load();}catch(InvalidDataException){rejected=true;}
   Check(rejected&&wrong.Mode==StorageMode.Unknown,"malformed or incompatible presence never writes local");
   bool badProfile=false;try{_ =new FlowStorage(dir,"https://example.invalid","../outside",_=>Task.FromResult(""),(_,__)=>Task.FromResult(""));}catch(InvalidDataException){badProfile=true;}
   Check(badProfile,"invalid profile cannot escape the local storage namespace");
   var oldJournal=new FlowDocument{revision=7};oldJournal.containers["journal"]=new CaseRule{templateId="tpl"};
   server.Preserve(oldJournal);server.Preserve(remote);
   var journal=server.LocalPath+".pending-server.json";File.Delete(journal);
   Check(server.Recovery()?.containers.ContainsKey("journal")==true,"valid journal backup recovers even when primary journal is absent");
  }
  finally{Directory.Delete(dir,true);}
 }
}
