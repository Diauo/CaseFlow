using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Comfort.Common;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Attributes;
using SPTushonka.Reflection.Il2Cpp;
using UnityEngine;
namespace CaseFlow;
public sealed partial class Plugin
{
 internal readonly BatchGate Batch=new BatchGate();
 internal bool Running=>Batch.Active;
 internal bool AutomaticBlocked=>Batch.Pending!=null||Batch.ForeignPendingCount>0;
 [HideFromIl2Cpp] bool CanContinue(int session,InventoryController controller)=>!Batch.Interrupted&&InStash&&session==epoch&&Il2CppCompat.Same(controller,Controller);
 [HideFromIl2Cpp] IEnumerator QuickStack(bool unload=false)
 {
  if(!Ready||!InStash||Controller==null||loading||recoverable!=null)yield break;
  if(Controller.HasActiveEvents||!Batch.TryBegin())
  {Message=Loc.T("物品操作尚未确认，暂不能开始快速堆叠；原生仓库仍可操作。","An item operation is unconfirmed, so Quick Stack cannot start yet; the native stash still works.");yield break;}
  var controller=Controller;var stash=controller.Inventory.Stash;int session=epoch;bool completed=false;
  int units=0,unmatched=0,blocked=0,failed=0,uncertain=0;
  var moved=new HashSet<string>(StringComparer.Ordinal);string stopped="";
  Message=unload?Loc.T("正在卸货…","Unloading…"):Loc.T("正在快速堆叠…","Quick Stacking…");
  try
  {
   var sources=CaptureSources(controller,unload);
   var parents=sources.GroupBy(x=>x.Parent.Pointer).Select(x=>x.First()).ToArray();
   bool Continue()=>CanContinue(session,controller)&&Il2CppCompat.Same(controller.Inventory.Stash,stash)&&parents.All(x=>x.ParentCurrent(controller));
   foreach(var lease in sources)
   {
    var source=lease.Item;
    if(!Continue()){stopped=Loc.T("因手动操作、来源容器或仓库切换，批次已停止。","The batch stopped because of a manual action, a source container or a stash switch.");break;}
    if(!lease.Present())continue;
    var targets=Cases().Select(box=>new{Box=box,Rule=Rule(box)}).Where(x=>x.Rule?.enabled==true&&x.Rule.whitelist.enabled)
     .Select(x=>new{Box=x.Box,Rank=RuleMatcher.Rank(source.StringTemplateId,x.Rule!.whitelist.templateIds,x.Rule.whitelist.generalization,Index),Has=Direct(x.Box).Any(i=>i.StringTemplateId==source.StringTemplateId)})
     .Where(x=>x.Rank>0).OrderBy(x=>x.Rank).ThenByDescending(x=>x.Has).ThenBy(x=>x.Box.Id,StringComparer.Ordinal).Select(x=>x.Box).ToArray();
    if(targets.Length==0){unmatched++;continue;}
    bool sourceFailed=false;
    foreach(var target in targets)
    {
     while(Continue()&&lease.Present()&&source.StackObjectsCount>0)
     {
      if(Rule(target)?.enabled!=true||Rule(target)?.whitelist.enabled!=true||!Cases().Any(x=>Il2CppCompat.Same(x,target)))break;
      Task<IResult>? task=null;int before=source.StackObjectsCount,expected=0;string? reason=null;
      try
      {
       var order=ItemManipulator.EMoveItemOrder.TryTransfer|ItemManipulator.EMoveItemOrder.PrioritizeTargetsOrder|ItemManipulator.EMoveItemOrder.IgnoreItemParent;
       var simulation=ItemManipulator.QuickFindAppropriatePlace(source,controller,Il2CppConversions.AsIl2CppEnumerable(target),order,true);
       if(simulation==null||simulation.Failed)reason=simulation?.Error?.ToString()??"null simulation";
       else
       {
        var op=simulation.Value;var dest=Destination(op);expected=ExpectedUnits(op,before);
        var destGrid=Il2CppCompat.TryCast<Grid>(dest?.Container);
        if(Unsafe(op)||destGrid==null||destGrid.ParentItem.Id!=target.Id||expected<=0||!controller.CanExecute(op))
         reason="Unsafe operation/destination or native CanExecute rejected";
        else
        {
         MarkAutomaticOrigin(op);Trace($"Auto submission op={op.TryCast<Il2CppSystem.Object>()?.GetIl2CppType().Name??op.GetType().Name} item={source.Id} to={target.Id} expected={expected}");
         task=controller.TryRunNetworkTransaction(simulation,null).AsManaged();Batch.Track(task);
        }
       }
      }
      catch(Exception ex){reason=ex.Message;sourceFailed=true;Logger.LogWarning("Native preparation failed: "+ex);}
      if(task==null){Trace("Not moved: "+reason);break;}
      float started=Time.unscaledTime;
      while(!task.IsCompleted)
      {
       if(Time.unscaledTime-started>=30)
       {
        uncertain++;stopped=Loc.T("等待确认超时，已提交的操作并未取消。确认结果前不会继续堆叠；请检查仓库，若一直无响应则重启客户端。","Timed out waiting for confirmation; the submitted operation was not cancelled. Quick Stack will not continue until the result is confirmed; check your stash, and restart the client if it stays unresponsive.");
        yield break;
       }
       yield return null;
      }
      Batch.Complete(task);
      if(task.IsFaulted||task.IsCanceled||task.Result==null||!task.Result.Succeed)
      {sourceFailed=true;Trace("Native transaction rejected: "+(task.Exception?.GetBaseException().Message??(task.IsCanceled?"cancelled":task.Result?.ToString())));break;}
      if(!Continue())
      {
       uncertain++;stopped=Loc.T("手动操作或仓库切换打断了核验，本次操作未计入已确认移动数量，也不会自动重试。","A manual action or stash switch interrupted verification; this operation was not counted as a confirmed move and will not be retried automatically.");yield break;
      }
      bool present=lease.Present();
      int observed=StackProof.ObservedUnits(before,present?source.StackObjectsCount:0,present);
      if(observed!=expected)
      {uncertain++;stopped=Loc.T("确认结果与预计数量变化不一致，已停止批次，请检查仓库。","The confirmed result differs from the expected quantity change; the batch was stopped. Check your stash.");yield break;}
      units+=expected;moved.Add(source.Id);Trace($"Auto confirmed item={source.Id} units={expected} target={target.Id}");
      yield return null;
      if(!present)break;
     }
     if(!Continue()||!lease.Present())break;
    }
    if(!Continue()){stopped=Loc.T("因手动操作、来源容器或仓库切换，批次已停止。","The batch stopped because of a manual action, a source container or a stash switch.");break;}
    if(lease.Present()){if(sourceFailed)failed++;else blocked++;}
   }
   completed=true;
  }
  finally
  {
   Batch.End();
   PublishStackResult(session,controller,moved.Count,units,unmatched,blocked,failed,uncertain,stopped,completed,unload);
  }
 }
 [HideFromIl2Cpp] static int ExpectedUnits(IOperationResult op,int before)
 {
  var transfer=Il2CppCompat.TryCast<TransferResult>(op);
  if(transfer!=null)return transfer.Count>0&&transfer.Count<=before?transfer.Count:0;
  var merge=Il2CppCompat.TryCast<MergeResult>(op);
  if(merge!=null){int c=merge._transferResult?.Count??0;return c>0&&c<=before?c:0;}
  var split=Il2CppCompat.TryCast<SplitResult>(op);
  if(split!=null)return split.Count>0&&split.Count<=before?split.Count:0;
  return Il2CppCompat.TryCast<MoveResult>(op)!=null&&before>0?before:0;
 }
}
