using CaseFlow;
internal static class WhitelistPanelTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  var state=new WhitelistPanelState();
  var seeds=new List<string>{"m855","a1"};var token=state.BeginClear(seeds);
  Check(state.TryConfirmClear(token,seeds)&&!state.TryConfirmClear(token,seeds),"clear confirmation consumes exactly one matching snapshot and cannot replay");
  token=state.BeginClear(seeds);state.CancelClear(token);
  Check(!state.TryConfirmClear(token,seeds),"cancelled confirmation cannot clear a whitelist");
  var old=state.BeginClear(seeds);token=state.BeginClear(seeds);state.CancelClear(old);
  Check(!state.TryConfirmClear(old,seeds)&&state.TryConfirmClear(token,seeds),"old confirmation close cannot cancel or accept a newer confirmation");
  token=state.BeginClear(seeds);state.CancelPendingClear();
  Check(!state.TryConfirmClear(token,seeds),"retiring the bound window invalidates its pending confirmation");
  token=state.BeginClear(seeds);seeds.Add("new-sample");
  Check(!state.TryConfirmClear(token,seeds),"new samples added after the prompt are protected by a copied snapshot");
  token=state.BeginClear(new List<string>());
  Check(!state.TryConfirmClear(token,new List<string>()),"empty whitelist cannot produce a clear mutation");
  Check(state.Expanded,"whitelist initially expands without changing any rules");
  state.ToggleExpanded();var second=new WhitelistPanelState();
  Check(!state.Expanded&&second.Expanded,"fold state is per window and independent of another same-template case");
  state.ToggleExpanded();Check(state.Expanded,"folding can be toggled without a document or save");
  token=state.BeginClear(new[]{"first","second"});
  Check(!state.TryConfirmClear(token,new[]{"second","first"}),"reordered seed snapshots require a new confirmation instead of guessing intent");
  token=state.BeginClear(new[]{"first","second"});
  Check(!state.TryConfirmClear(token,new[]{"first","replacement"}),"same-count replacement cannot bypass whitelist snapshot validation");
  var doc=new FlowDocument{revision=29};
  var a=CaseSettingsModel.Edit(doc,"case-a","same-template");a.enabled=true;a.whitelist.enabled=false;a.whitelist.generalization=false;a.whitelist.templateIds.AddRange(new[]{"one","two"});
  var b=CaseSettingsModel.Edit(doc,"case-b","same-template");b.whitelist.templateIds.Add("other");
  token=state.BeginClear(CaseSettingsModel.Preview(doc,"case-a","same-template").whitelist.templateIds);
  if(state.TryConfirmClear(token,CaseSettingsModel.Preview(doc,"case-a","same-template").whitelist.templateIds))a.whitelist.templateIds.Clear();
  Check(a.whitelist.templateIds.Count==0&&a.enabled&&!a.whitelist.enabled&&!a.whitelist.generalization,"confirmed rule edit clears only seeds and retains all case switches");
  Check(b.whitelist.templateIds.SequenceEqual(new[]{"other"})&&doc.revision==29,"clearing one case leaves another same-template case and acknowledged revision unchanged");
  token=state.BeginClear(b.whitelist.templateIds);state.CancelClear(token);
  if(state.TryConfirmClear(token,b.whitelist.templateIds))b.whitelist.templateIds.Clear();
  Check(b.whitelist.templateIds.SequenceEqual(new[]{"other"}),"cancelled confirmation leaves the actual case rule unchanged");
 }
}
