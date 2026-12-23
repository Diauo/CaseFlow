using System;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
namespace CaseFlow;
public sealed partial class Plugin
{
 string recentStackResult="";float recentStackUntil;int recentStackEpoch;
 internal bool CanStartStack=>Ready&&InStash&&Controller!=null&&!loading&&recoverable==null&&!Running&&!AutomaticBlocked&&!Controller.HasActiveEvents;
 [HideFromIl2Cpp] internal string StackEntryCaption(bool unload)
 {
  if(Running)return Loc.T("完成当前操作后停止","Stops after the current operation finishes");
  if(Batch.Pending!=null)return Loc.T("上一笔物品操作仍待确认，请检查仓库","The previous item operation is still pending confirmation; check your stash");
  if(Batch.ForeignPendingCount>0||Controller?.HasActiveEvents==true)return Loc.T("手动物品操作尚未确认","A manual item operation is not yet confirmed");
  if(!Ready||loading)return Loc.T("配置尚未就绪","Configuration is not ready yet");
  if(recoverable!=null)return Loc.T("请先处理未保存的编辑","Handle the unsaved edits first");
  return unload?Loc.T("一键卸货：背包、胸挂、口袋直属物品","Unload: items directly in backpack, rig and pockets"):Loc.T("快速堆叠","Quick Stack");
 }
 [HideFromIl2Cpp] internal void StartStack(bool unload)
 {
  if(Running){Batch.Interrupt();Message=Loc.T("将在当前操作确认后停止","Will stop once the current operation is confirmed");return;}
  if(!CanStartStack){Message=StackEntryCaption(unload);return;}
  recentStackResult="";this.StartCoroutine(QuickStack(unload));
 }
 internal string StackStatusText=>Running?Message:AutomaticBlocked?StackEntryCaption(false):recentStackEpoch==epoch&&Time.unscaledTime<recentStackUntil?recentStackResult:"";
 [HideFromIl2Cpp] void PublishStackResult(int session,InventoryController controller,int confirmed,int units,int unmatched,int blocked,int failed,int uncertain,string stopped,bool completed,bool unload)
 {
  Logger.LogInfo($"{(unload?"Unload":"QuickStack")}: confirmedEntries={confirmed}; units={units}; unmatched={unmatched}; blocked={blocked}; failed={failed}; uncertain={uncertain}; {stopped}");
  if(session!=epoch||!Il2CppCompat.Same(controller,Controller)||!InStash)return;
  try
  {
   var targets=QuickStackText.Targets(Cases().Select(Rule));
   Message=QuickStackText.Result(targets,confirmed,unmatched,blocked,failed,uncertain,Batch.Interrupted||stopped.Length>0,completed,unload);
   recentStackResult=Message;recentStackEpoch=session;recentStackUntil=Time.unscaledTime+8f;
   try
   {
    if(QuickStackText.Warn(failed,uncertain,completed,Batch.Interrupted||stopped.Length>0))EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(Message);
    else EFT.Communications.NotificationManager.DisplaySingletonNotification(Message);
   }
   catch(Exception ex){Trace("Notification unavailable: "+ex.Message);}
  }
  catch(Exception ex){Logger.LogWarning("归集结果提示不可用，明细已留日志："+ex);}
 }
}
