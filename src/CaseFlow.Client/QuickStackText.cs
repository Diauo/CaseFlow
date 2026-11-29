using System.Collections.Generic;
namespace CaseFlow;
internal enum StackTargetState{NoneEnabled,WhitelistDisabled,Empty,Ready}
internal static class QuickStackText
{
 internal static bool Warn(int failed,int uncertain,bool completed,bool interrupted)=>failed>0||uncertain>0||!completed&&!interrupted;
  internal static string Result(StackTargetState targets,int confirmed,int unmatched,int blocked,int failed,int uncertain,bool interrupted,bool completed=true,bool unload=false)
  {
   string action=unload?Loc.T("卸货","unloaded"):Loc.T("堆叠","stacked");
   string done=unload?"Unloaded":"Stacked";
   if(uncertain>0)return Loc.T("操作尚未确认，已暂停，请检查仓库","Operation unconfirmed and paused; check your stash")+(confirmed>0?Loc.T($"（已确认 {confirmed} 件）",$" ({confirmed} confirmed)"):"");
   if(!completed&&!interrupted)return Loc.T("操作异常中止，请检查仓库和日志","Operation aborted abnormally; check your stash and the log");
   if(interrupted)return Loc.T($"已停止，已确认{action} {confirmed} 件",$"Stopped; {confirmed} item(s) confirmed {action}");
   if(failed>0)return confirmed>0?Loc.T($"已{action} {confirmed} 件，部分操作失败",$"{done} {confirmed} item(s); some operations failed"):Loc.T("操作失败，请检查仓库和日志","Operation failed; check your stash and the log");
   if(confirmed>0)return blocked>0?Loc.T($"已{action} {confirmed} 件，部分物品未能归集",$"{done} {confirmed} item(s); some items could not be stored"):Loc.T($"已{action} {confirmed} 件物品到容器中",$"{done} {confirmed} item(s) into containers");
   if(targets==StackTargetState.NoneEnabled)return Loc.T("没有启用快速堆叠的容器","No containers have Quick Stack enabled");
   if(targets==StackTargetState.WhitelistDisabled)return Loc.T("目标容器的白名单已关闭","The target container's whitelist is off");
   if(targets==StackTargetState.Empty)return Loc.T("容器白名单为空","The container whitelist is empty");
   if(blocked>0)return Loc.T("容器已满或无法接收物品","The container is full or cannot accept items");
   return unmatched>0?Loc.T("没有物品匹配到容器","No items matched a container"):unload?Loc.T("没有可卸货的物品","No items to unload"):Loc.T("没有可归集的物品","No items to stack");
  }
 internal static StackTargetState Targets(IEnumerable<CaseRule?> rules)
 {
  bool enabled=false,whitelist=false;
  foreach(var rule in rules)
  {
   if(rule==null||!rule.enabled)continue;
   enabled=true;if(!rule.whitelist.enabled)continue;
   whitelist=true;if(rule.whitelist.templateIds.Count>0)return StackTargetState.Ready;
  }
  return !enabled?StackTargetState.NoneEnabled:!whitelist?StackTargetState.WhitelistDisabled:StackTargetState.Empty;
 }
}
