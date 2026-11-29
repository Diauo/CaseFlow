using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using BepInEx;
using BepInEx.Configuration;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using Newtonsoft.Json;
using UnityEngine;

namespace CaseFlow;
[BepInPlugin(Guid,"CaseFlow - Quick Stack to Cases","1.0.0")]
[BepInDependency("com.SPT.core")]
public sealed partial class Plugin : BaseUnityPlugin
{
 public const string Guid="com.caseflow.quickstack";
 internal static Plugin? Instance;
 internal readonly OperationOrigins Origins=new OperationOrigins();
 internal InventoryController? Controller;
 internal InventoryScreen? Screen;
 internal FlowDocument Document=new FlowDocument();
 internal readonly Dictionary<string,ItemFacts> Index=new Dictionary<string,ItemFacts>(StringComparer.Ordinal);
 internal readonly Dictionary<string,ItemTemplate> Templates=new Dictionary<string,ItemTemplate>(StringComparer.Ordinal);
 internal bool Ready, Dirty;
 internal string Message=Loc.T("打开人物仓库后即可使用 CaseFlow。","Open your character stash to use CaseFlow.");
 internal ConfigEntry<bool> DebugLog=null!;
 internal ConfigEntry<KeyboardShortcut> StackKey=null!;
 Storage? storage;
 bool loading,saving;
 FlowDocument? recoverable;
 long? conflictRevision;
 long? reviewedRevision;
 long generation;
 float saveAt;
 int epoch;
 readonly Dictionary<string,ItemIcon> icons=new Dictionary<string,ItemIcon>();
 readonly Dictionary<string,Item> iconItems=new Dictionary<string,Item>();
 readonly System.Collections.Concurrent.ConcurrentQueue<Action> mainQueue=new System.Collections.Concurrent.ConcurrentQueue<Action>();
 internal void Queue(Action action)=>mainQueue.Enqueue(action);
 void Awake()
 {
  Instance=this;
  BindConfig();Message=Loc.T("打开人物仓库后即可使用 CaseFlow。","Open your character stash to use CaseFlow.");
  try { Patches.Enable();Logger.LogInfo("CaseFlow 1.0.0 initialized; native shell 1.0.0; inventory hooks enabled."); }
  catch(Exception ex) {Logger.LogError(ex);Message=Loc.T("CaseFlow 补丁加载失败，已停用。请查看客户端日志。","CaseFlow failed to load its patches and has been disabled. Check the client log.");Instance=null;enabled=false;}
  if(Instance==this){EnableBadgeUi();EnableStackEntries();}
 }
 void Update()
 {
  while(mainQueue.TryDequeue(out var action))try{action();}catch(Exception ex){Logger.LogError(ex);}
  if(Batch.ReapLate())Message=Loc.T("已收到延迟的物品操作确认，旧批次不会继续。请检查仓库后再开始快速堆叠。","A late item-operation confirmation was received; the old batch will not continue. Check your stash before starting Quick Stack again.");
  UpdateBadgeUi();
  try{UpdateNativeUi();}catch(Exception ex){PauseNativeUi(ex);}
  if(Ready&&Dirty&&recoverable==null&&!saving&&!loading&&Time.unscaledTime>=saveAt)StartCoroutine(Save());
  if(!InStash)return;
  if(StackKey.Value.IsDown())StartStack(false);
 }
 internal bool InStash=>Screen!=null&&Screen.gameObject.activeInHierarchy&&Controller is BackEndInventoryController&&Controller.Inventory?.Stash!=null;
 internal void Open(InventoryScreen screen,InventoryScreen.InventoryScreenController context)
 {
  if(!(context is InventoryScreen.LobbyInventoryScreenController) || !(context.InventoryController is BackEndInventoryController)){if(Screen==screen)Close(screen);return;}
  RefreshLanguage();Screen=screen;
  if(ReferenceEquals(Controller,context.InventoryController)){if(!Ready&&!loading)StartCoroutine(Load());return;}
  if(Running)Batch.Interrupt();
  CloseSettingsWindows();
  if(storage!=null && Controller?.Profile?.ProfileId==context.InventoryController.Profile.ProfileId)
  {Controller=context.InventoryController;if(!Ready&&!loading)StartCoroutine(Load());return;}
  if(Dirty)PreserveEdits();
  Controller=context.InventoryController;Ready=false;Index.Clear();Templates.Clear();icons.Clear();iconItems.Clear();
  epoch++;storage=null;Document=new FlowDocument();Dirty=false;generation=0;loading=false;saving=false;recoverable=null;conflictRevision=null;reviewedRevision=null;saveError=null;saveFailures=0;uiWarning=null;uiRevision++;
  StartCoroutine(Load());
 }
 internal void Close(InventoryScreen screen)
 {
  if(Screen!=screen)return;
  if(Dirty){PreserveEdits();if(Ready&&!saving&&!loading)StartCoroutine(Save());}
  Batch.Interrupt();CloseSettingsWindows();if(topRoot!=null)topRoot.gameObject.SetActive(false);Screen=null;HideBadgeUi();HideStackEntries();
  // Do not cancel an in-flight native transaction. The batch stops before its next submission.
 }
 IEnumerator Load(bool discardRecovery=false)
 {
  if(AutomaticBlocked){Message=Loc.T("物品操作尚未确认，暂不重新读取配置。原生仓库仍可操作；若一直无响应，请重启客户端。","An item operation is still unconfirmed, so the configuration will not be reloaded. The native stash still works; restart the client if it stays unresponsive.");yield break;}
  if(loading||Running||saving)yield break;loading=true;int session=epoch;long editsBefore=generation;
  Task<FlowDocument>? task=null;
  try
  {
   storage=storage??new Storage();
   if(storage.Profile!=Controller?.Profile?.ProfileId)throw new InvalidOperationException(Loc.T("当前会话与玩家档案不一致，未读取任何配置","The current session does not match the player profile; no configuration was loaded"));
   task=storage.Load();
  }catch(Exception ex){Fail(Loc.T("配置存储初始化失败","Failed to initialize configuration storage"),ex);}
  if(task!=null)
  {
   while(!task.IsCompleted)yield return null;
   if(session==epoch)
   {
    if(task.IsFaulted||task.IsCanceled)Fail(Loc.T("无法读取配置；当前编辑和存储模式未改变","Unable to load the configuration; current edits and storage mode are unchanged"),task.Exception);
    else if(Ready&&generation!=editsBefore)Fail(Loc.T("读取期间产生了新编辑，已停止重新读取并保留编辑","New edits were made while loading; reloading was stopped and the edits were kept"));
    else try
    {
     BuildIndex();
     Document=task.Result;Ready=true;Dirty=false;saveError=null;saveFailures=0;uiWarning=null;uiRevision++;Message=Loc.Known(storage!.Status);DetectRecovery(discardRecovery);
     Logger.LogInfo($"Loaded {Document.containers.Count} case rules, {Index.Count} templates; mode={storage.Mode}");
    }catch(Exception ex){Ready=false;Fail(Loc.T("配置、物品索引或恢复记录初始化失败，原文件已保留","Failed to initialize the configuration, item index or recovery record; the original file was kept"),ex);}
   }
  }
  if(session==epoch)loading=false;
 }
 void BuildIndex()
 {
  if(!Singleton<ItemFactory>.Instantiated||ItemUiContext.Instance?.Handbook?.Items==null)throw new InvalidOperationException(Loc.T("物品数据或手册尚未就绪，请重新打开仓库或点击重试。","Item data or the handbook is not ready; reopen the stash or click Retry."));
  Index.Clear();Templates.Clear();
  var handbook=ItemUiContext.Instance.Handbook.Items.ToDictionary(x=>x.Id,x=>x.ParentId);
  foreach(var pair in Singleton<ItemFactory>.Instance.ItemTemplates)
  {
   var template=pair.Value;string id=pair.Key.ToString();
   Templates[id]=template;
   // Strong runtime type, not caliber presence: AmmoBox and weapons are not AmmoTemplate.
   Index[id]=new ItemFacts{Id=id,IsAmmo=template is AmmoTemplate,Caliber=(template as AmmoTemplate)?.Caliber??"",Category=handbook.TryGetValue(id,out var category)?category??"":""};
  }
 }
 internal void Changed()
 {
  Dirty=true;generation++;uiRevision++;PreserveEdits();saveAt=conflictRevision.HasValue?float.PositiveInfinity:Time.unscaledTime+0.6f;
 }
 bool PreserveEdits()
 {
  if(storage==null)return false;
  try{storage.Preserve(Document);return true;}catch(Exception ex){Fail(Loc.T("尚未保存：写入恢复记录失败，请保持客户端开启并重试保存","Not saved: failed to write the recovery record. Keep the client open and retry saving"),ex);saveError=Message;return false;}
 }
 static bool SameRules(FlowDocument a,FlowDocument b)=>Newtonsoft.Json.Linq.JToken.DeepEquals(
  Newtonsoft.Json.Linq.JToken.FromObject(a.containers),Newtonsoft.Json.Linq.JToken.FromObject(b.containers));
 void DetectRecovery(bool discard)
 {
  recoverable=null;conflictRevision=null;reviewedRevision=null;
  if(storage==null)return;
  if(discard){storage.ClearRecovery();return;}
  var pending=storage.Recovery();
  if(pending==null)return;
  if(SameRules(pending,Document)){storage.ClearRecovery();return;}
  recoverable=pending;uiRevision++;
  Message=Loc.T("发现上次未保存的编辑，请选择恢复编辑或保留已保存规则；目前没有上传任何配置。","Unsaved edits from last time were found. Choose to restore them or keep the saved rules; nothing has been uploaded.");
 }
 IEnumerator ReviewConflict()
 {
  if(storage==null||loading||saving||Running)yield break;
  loading=true;int session=epoch;var task=storage.Load();
  while(!task.IsCompleted)yield return null;
  if(session!=epoch)yield break;
  if(task.IsFaulted||task.IsCanceled)Fail(Loc.T("无法读取服务端最新版本，当前编辑已保留","Unable to read the latest server version; current edits were kept"),task.Exception);
  else{reviewedRevision=task.Result.revision;Message=Loc.T($"服务端版本为 {reviewedRevision}，覆盖前需要点击下方确认按钮。",$"Server revision is {reviewedRevision}; click the confirm button below before overwriting.");}
  loading=false;
 }
 IEnumerator Save()
 {
  if(saving||storage==null||!Ready||recoverable!=null||loading)yield break;saving=true;long version=generation;int session=epoch;
  var sessionStorage=storage;Task<long>? task=null;
  try {var snapshot=DocumentIO.Parse(JsonConvert.SerializeObject(Document));task=sessionStorage.Save(snapshot);}catch(Exception ex){Fail(Loc.T("尚未保存，当前编辑已保留","Not saved; current edits were kept"),ex);saveError=Message;}
  if(task!=null)
  {
   while(!task.IsCompleted)yield return null;
   if(session==epoch)
   {
    if(task.IsFaulted||task.IsCanceled)
    {
     var error=task.Exception?.GetBaseException();
     if(error is SaveConflictException conflict){conflictRevision=conflict.ServerRevision;reviewedRevision=null;}
     Fail(Loc.T("尚未保存，当前编辑已保留。请重试或处理版本冲突。","Not saved; current edits were kept. Retry or resolve the version conflict."),task.Exception);saveError=Message;
    }
    else
    {
     Document.revision=task.Result;conflictRevision=null;reviewedRevision=null;Message=Loc.Known(sessionStorage.Status);
     if(uiWarning==saveError)uiWarning=null;saveError=null;saveFailures=0;
     if(generation==version){Dirty=false;try{sessionStorage.ClearRecovery();}catch(Exception ex){Fail(Loc.T("规则已保存，但旧恢复记录清理失败","Rules saved, but cleaning up the old recovery record failed"),ex);}}
     else PreserveEdits();
    }
   }
  }
  if(session!=epoch)yield break;
  saveAt=float.PositiveInfinity;saving=false;
  if(Dirty&&!conflictRevision.HasValue)
  {
   if(saveError!=null){saveFailures=Math.Min(saveFailures+1,6);saveAt=Time.unscaledTime+AutoSaveRetry.Delay(saveFailures);}
   else if(generation!=version)saveAt=Time.unscaledTime+0.6f;
  }
 }
 internal void Fail(string text,Exception? ex=null)
 {Message=text+(ex==null?"":": "+Loc.Known(ex.GetBaseException().Message));uiWarning=Message;Logger.LogWarning(Message);}
 internal void Trace(string text){if(DebugLog.Value)Logger.LogInfo(text);}
 internal IEnumerable<Item> Direct(CompoundItem box)=>box.Grids.SelectMany(g=>g.Items);
 internal IEnumerable<CompoundItem> Cases()
 {
  if(Controller?.Inventory?.Stash==null)yield break;
  var stack=new Stack<CompoundItem>();stack.Push(Controller.Inventory.Stash);var seen=new HashSet<string>();
  while(stack.Count>0)
  {
   var parent=stack.Pop();
   foreach(var item in Direct(parent).OfType<CompoundItem>())
   {
    if(item.Grids==null||item.Grids.Length==0||!seen.Add(item.Id))continue;
    yield return item;stack.Push(item);
   }
  }
 }
 internal bool ValidCase(CompoundItem box)=>InStash&&!box.QuestItem&&box.Grids?.Length>0&&Cases().Any(x=>x.Id==box.Id);
 internal void Edit(CompoundItem box,ItemContext itemContext)
 {OpenCaseSettings(box,itemContext);}
 internal CaseRule? Rule(CompoundItem box)=>Document.containers.TryGetValue(box.Id,out var rule)&&rule.templateId==box.StringTemplateId?rule:null;
 internal Action? PrepareLearning(IOperationResult op,ItemController controller)
 {
  if(!Ready||recoverable!=null||!InStash||!ReferenceEquals(Controller,controller)||!Origins.IsPlayer(op))return null;
  Item? source=(op as IItemOperationResult)?.Item;
  ItemAddress? from=null,to=null;
  if(op is MoveResult move){from=move.From;to=move.To;}
  else if(op is MergeResult merge){from=merge.From;to=merge.TargetItem.CurrentAddress;}
  else if(op is TransferResult transfer){from=transfer.From;to=transfer.TargetItem.CurrentAddress;}
  else if(op is SplitResult split){from=split.From;to=split.To;}
  if(source==null||from?.Container?.ParentItem==null||to?.Container is not Grid grid||from.Container.ParentItem.Id==grid.ParentItem.Id)return null;
  string tpl=source.StringTemplateId,target=grid.ParentItem.Id;int session=epoch;
  Trace($"Player submission op={op.GetType().Name} item={source.Id} tpl={tpl} to={target}");
  return ()=>{
   if(session!=epoch||!Ready||!Document.containers.TryGetValue(target,out var rule)||!rule.enabled||!rule.whitelist.enabled)return;
   if(rule.templateId!=grid.ParentItem.StringTemplateId||!Cases().Any(x=>x.Id==target))return;
   if(!rule.whitelist.templateIds.Contains(tpl)){rule.whitelist.templateIds.Add(tpl);Changed();Message=Loc.T("已学习：","Learned: ")+Name(tpl);Logger.LogInfo($"Learned player-confirmed tpl={tpl} case={target} op={op.GetType().Name}");}
  };
 }

 internal static ItemAddress? Destination(IOperationResult op)=>op is IToEmptyAddressResult move?move.To:op is ITransferOrMergeResult transfer?transfer.TargetItem.CurrentAddress:null;
 internal static bool Unsafe(IOperationResult op)
 {
  if(op is IPossibleDestroyResult possible&&possible.ItemsDestroyRequired)return true;
  if(op is IDestroyResult)return true; // No explicit destructive operation is ever accepted.
  if(op is TransferResult transfer&&transfer._destroyResult?.ItemsDestroyRequired==true)return true;
  if(op is MergeResult merge&&merge._transferResult?._destroyResult?.ItemsDestroyRequired==true)return true;
  if(op is SplitResult split&&split._destroyResult?.ItemsDestroyRequired==true)return true;
  return !(op is MoveResult||op is TransferResult||op is MergeResult||op is SplitResult);
 }
 internal string Name(string tpl)
 {
  try{return Templates.TryGetValue(tpl,out var t)?t.NameLocalizationKey.Localized():tpl;}catch{return tpl;}
 }
 void OnApplicationQuit(){if(Dirty)PreserveEdits();}
 void OnDestroy(){if(Dirty)PreserveEdits();DisposeLocaleListener();DisposeStackEntries();DisposeBadgeUi();DisposeNativeUi();Instance=null;}
}
