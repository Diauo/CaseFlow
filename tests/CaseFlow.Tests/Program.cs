using CaseFlow;
if(args.Contains("--badges-only")){CaseBadgeTests.Run();return;}
if(args.Contains("--stack-only")){QuickStackTextTests.Run();StackProofTests.Run();StackUiTests.Run();BatchGateTests.Run();return;}
var index = new Dictionary<string, ItemFacts> {
 ["m855"] = new() { Id="m855", IsAmmo=true, Caliber="556", Category="ammo" },
 ["a1"] = new() { Id="a1", IsAmmo=true, Caliber="556", Category="ammo" },
 ["bp"] = new() { Id="bp", IsAmmo=true, Caliber="762", Category="ammo" },
 ["box"] = new() { Id="box", Caliber="556", Category="boxes" },
 ["gun"] = new() { Id="gun", Caliber="556", Category="guns" }
};
void Check(bool value, string name) { if (!value) throw new Exception("FAIL: " + name); Console.WriteLine("PASS: " + name); }
Check(RuleMatcher.Rank("a1", new[]{"m855"},true,index)==2,"M855 generalizes to M855A1");
Check(new CaseRule().enabled && new CaseRule().whitelist.enabled && new CaseRule().whitelist.generalization,"new case defaults all enabled");
Check(RuleMatcher.Rank("bp",new[]{"m855"},true,index)==0,"different caliber excluded");
Check(RuleMatcher.Rank("box",new[]{"m855"},true,index)==0,"ammo boxes excluded");
Check(RuleMatcher.Rank("gun",new[]{"m855"},true,index)==0,"weapons excluded");
Check(RuleMatcher.Rank("a1",new[]{"m855"},false,index)==0,"generalization off");
Check(RuleMatcher.Rank("unknown",new[]{"unknown"},true,index)==1,"missing data retains exact match");
index["cms"]=new(){Category="trauma"}; index["ointment"]=new(){Category="trauma"};
Check(RuleMatcher.Rank("ointment",new[]{"cms"},true,index)==2,"Handbook direct category accepts ointments");
index["noData"]=new();index["noData2"]=new();
Check(RuleMatcher.Rank("noData2",new[]{"noData"},true,index)==0,"missing category not generalized");
var dir=Path.Combine(Path.GetTempPath(),"caseflow-tests-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);
try {
 var file=Path.Combine(dir,"config.json");
 var doc=new FlowDocument();doc.containers["box"]=new(){templateId="tpl",enabled=false,whitelist=new(){enabled=false,generalization=false,templateIds=new(){"m855"}}};
 DocumentIO.Save(file,doc);
 var loaded=DocumentIO.Load(file);
 Check(loaded.containers.ContainsKey("box") && !loaded.containers["box"].enabled && !loaded.containers["box"].whitelist.generalization,"round trip preserves disabled switches and seeds");
} finally {Directory.Delete(dir,true);}
var origins=new OperationOrigins();var manual=new object();var auto=new object();
origins.MarkPlayer(manual);origins.MarkAutomatic(auto);
Check(origins.IsPlayer(manual)&&!origins.IsPlayer(auto),"operation identity distinguishes player from automatic");
origins.MarkPlayer(auto);Check(!origins.IsPlayer(auto),"automatic identity always wins");
var derived=new object();origins.Propagate(manual,derived);Check(origins.IsPlayer(derived),"partial quantity operation preserves UI provenance");
CaseSettingsTests.Run();
WhitelistPanelTests.Run();
CaseBadgeTests.Run();
QuickStackTextTests.Run();StackProofTests.Run();StackUiTests.Run();
await RegressionTests.Run();
BatchGateTests.Run();
if(args.Length==2&&args[0]=="--live-data")LiveDataTests.Run(args[1]);
if(args.Length==3&&args[0]=="--real-server")await RealServerTests.Run(args[1],args[2]);

