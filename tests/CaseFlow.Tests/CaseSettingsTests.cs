using CaseFlow;
internal static class CaseSettingsTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var doc=new FlowDocument{revision=17};
  var view=CaseSettingsModel.Preview(doc,"first","ammo-box");
  Check(!view.enabled&&view.whitelist.enabled&&view.whitelist.generalization,"unconfigured case displays full default-off settings with matching defaults on");
  Check(doc.containers.Count==0&&doc.revision==17,"opening settings does not create rules or advance revision");
  view.enabled=true;view.whitelist.templateIds.Add("sample");
  Check(doc.containers.Count==0,"editing a preview cannot enable or import a case implicitly");
  var draft=CaseSettingsModel.Edit(doc,"first","ammo-box");draft.whitelist.generalization=false;
  Check(!draft.enabled&&!draft.whitelist.generalization,"editing conditions before enable persists a disabled case");
  draft.enabled=true;draft.whitelist.templateIds.Add("m855");
  Check(ReferenceEquals(draft,CaseSettingsModel.Edit(doc,"first","ammo-box")),"existing case retains its settings object and samples");
  var again=CaseSettingsModel.Preview(doc,"first","ammo-box");again.whitelist.templateIds.Clear();
  Check(draft.enabled&&draft.whitelist.templateIds.SequenceEqual(new[]{"m855"})&&!draft.whitelist.generalization,"render snapshot preserves existing disabled switches and cannot mutate saved seeds");
  var second=CaseSettingsModel.Edit(doc,"second","ammo-box");
  Check(!second.enabled&&second.whitelist.templateIds.Count==0,"another same-model case starts independently disabled");
  bool rejected=false;try{CaseSettingsModel.Edit(doc,"first","other-box");}catch(InvalidOperationException){rejected=true;}
  Check(rejected&&ReferenceEquals(draft,doc.containers["first"]),"template identity conflict never replaces an existing case rule");
  Check(doc.revision==17,"UI mutations never fabricate a save acknowledgement revision");
  Check(AutoSaveRetry.Delay(1)==2&&AutoSaveRetry.Delay(2)==4,"transient auto-save retries start with bounded exponential delay");
  Check(Enumerable.Range(1,100).All(i=>AutoSaveRetry.Delay(i)<=30)&&AutoSaveRetry.Delay(100)==30,"repeated save failures cap retry delay without overflow");
 }
}
