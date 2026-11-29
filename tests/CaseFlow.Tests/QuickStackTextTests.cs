using CaseFlow;
internal static class QuickStackTextTests
{
 static void Check(bool value,string name){if(!value)throw new Exception("FAIL: "+name);Console.WriteLine("PASS: "+name);}
 public static void Run()
 {
  Check(QuickStackText.Targets(Array.Empty<CaseRule>())==StackTargetState.NoneEnabled,"no configured cases produces no-enabled reason");
  var rule=new CaseRule{enabled=true};rule.whitelist.enabled=false;rule.whitelist.templateIds.Add("seed");
  Check(QuickStackText.Targets(new[]{rule})==StackTargetState.WhitelistDisabled,"disabled whitelist is not reported as empty or unmatched");
  rule.whitelist.enabled=true;rule.whitelist.templateIds.Clear();Check(QuickStackText.Targets(new[]{rule})==StackTargetState.Empty,"enabled empty whitelist has its own reason");
  rule.whitelist.templateIds.Add("seed");Check(QuickStackText.Targets(new[]{rule})==StackTargetState.Ready,"nonempty enabled whitelist is a usable target");
  Check(QuickStackText.Result(StackTargetState.Ready,2,40,0,0,0,false)=="已堆叠 2 件物品到容器中","result counts confirmed source entries, not transactions, unmatched items or ammunition units");
  Check(QuickStackText.Result(StackTargetState.Ready,2,0,0,0,1,false).StartsWith("操作尚未确认"),"pending result overrides a successful-looking confirmed prefix");
  Check(QuickStackText.Result(StackTargetState.Ready,2,0,0,0,0,true).Contains("已停止"),"manual interruption does not claim a complete batch");
  Check(QuickStackText.Result(StackTargetState.Ready,0,0,0,0,0,false,completed:false).Contains("异常中止"),"unexpected coroutine termination cannot masquerade as no matches");
  Check(QuickStackText.Result(StackTargetState.NoneEnabled,0,3,0,0,0,false)=="没有启用快速堆叠的容器"&&QuickStackText.Result(StackTargetState.Empty,0,3,0,0,0,false)=="容器白名单为空","no targets and empty whitelist remain distinct from no matching items");
  Check(QuickStackText.Result(StackTargetState.Ready,0,3,0,0,0,false)=="没有物品匹配到容器"&&QuickStackText.Result(StackTargetState.Ready,0,0,2,0,0,false)=="容器已满或无法接收物品","known match rejection is not misreported as no match");
  Check(QuickStackText.Result(StackTargetState.Ready,2,0,1,0,0,false).Contains("部分物品未能归集")&&QuickStackText.Result(StackTargetState.Ready,0,0,0,1,0,false).Contains("操作失败"),"partial and explicitly failed operations remain visible");
  Check(QuickStackText.Result(StackTargetState.Ready,1,0,0,0,0,false,unload:true).StartsWith("已卸货 1 件"),"body unload gets a truthful separate action caption");
 }
}
