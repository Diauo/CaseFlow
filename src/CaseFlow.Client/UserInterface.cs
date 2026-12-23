using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Unity.IL2CPP.Utils;
using Comfort.Common;
using EFT;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
using Object=UnityEngine.Object;
namespace CaseFlow;
public sealed partial class Plugin
{
 readonly Dictionary<string,CaseSettingsWindow> caseWindows=new Dictionary<string,CaseSettingsWindow>(StringComparer.Ordinal);
 NativeUiKit? uiKit;RectTransform? topRoot;
 InventoryScreen? uiScreen;bool uiAttempted;float nextUiRefresh;
 long uiRevision;int saveFailures;string? saveError,uiWarning;
 internal int UiEpoch=>epoch;
 internal long UiVersion=>uiRevision;
 internal bool UiEditable=>Ready&&!Running&&!loading&&recoverable==null;
 internal bool HasPendingException=>!Ready||recoverable!=null||conflictRevision.HasValue;
 internal string UiFooter=>recoverable!=null?Loc.T("等待选择编辑恢复方式","Waiting for you to choose how to restore edits"):conflictRevision.HasValue?Loc.T("保存版本冲突 · 当前编辑已保留","Save version conflict · current edits kept"):saveError!=null?Loc.T("尚未保存 · 编辑已保留，将自动重试","Not saved · edits kept, will retry automatically"):saving?Loc.T("正在后台保存…","Saving in the background…"):Dirty?Loc.T("修改已生效 · 等待自动保存","Changes applied · waiting for autosave"):Loc.T("修改即时生效 · 自动保存","Changes apply instantly · autosaved");
 internal string UiExceptionKey=>$"{Ready}|{loading}|{saving}|{Running}|{AutomaticBlocked}|{recoverable!=null}|{conflictRevision}|{reviewedRevision}|{saveError}|{uiWarning}|{(!Ready?Message:"")}";
 [HideFromIl2Cpp] internal bool CurrentUiCase(CompoundItem box)=>ValidCase(box)&&Cases().Any(current=>Il2CppCompat.Same(current,box));
 [HideFromIl2Cpp] internal bool CaseIdentityConflict(CompoundItem box)=>Document.containers.TryGetValue(box.Id,out var rule)&&rule.templateId!=box.StringTemplateId;
 [HideFromIl2Cpp] bool EnsureNativeUi(bool explicitRetry=false)
 {
  var context=ItemUiContext.Instance;
  if(!InStash||context==null||context._infoWindowsContainer==null)return false;
  if(uiKit!=null&&topRoot!=null&&Il2CppCompat.Same(uiScreen,Screen)&&Il2CppCompat.Same(uiKit.Context,context))return true;
  if(uiAttempted&&!explicitRetry)return false;
  DisposeNativeUi();uiAttempted=true;uiScreen=Screen;
  try
  {
   uiKit=new NativeUiKit(context);
   // Inactive lifetime owner only: no floating panel or duplicate action buttons.
   topRoot=NativeUiKit.Rect("CaseFlow.UiLifetime",Screen!.transform);topRoot.gameObject.SetActive(false);return true;
  }
  catch(Exception ex)
  {
   DisposeNativeUi();uiAttempted=true;uiScreen=Screen;Fail(Loc.T("原生界面初始化失败，请稍后右键箱子重试","Failed to initialize the native UI; right-click the case again later"),ex);
   try{EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(Message);}catch(Exception log){Trace(log.Message);}
   return false;
  }
 }
 [HideFromIl2Cpp] void UpdateNativeUi()
 {
  if(!InStash){HideStackEntries();return;}
  if(!Il2CppCompat.Same(uiScreen,Screen)){DisposeNativeUi();uiAttempted=false;}
  if(!EnsureNativeUi())return;
  if(Time.unscaledTime<nextUiRefresh)return;nextUiRefresh=Time.unscaledTime+.15f;
  RefreshStackEntries();
  foreach(var window in caseWindows.Values.ToArray())if(window!=null)window.Refresh();
 }
 [HideFromIl2Cpp] void OpenCaseSettings(CompoundItem box,ItemContext itemContext)
 {
  if(!ValidCase(box)||!Il2CppCompat.Same(itemContext.Item,box)||!EnsureNativeUi(true))return;
  if(caseWindows.TryGetValue(box.Id,out var existing)&&existing!=null&&existing.BindingEpoch==epoch&&Il2CppCompat.Same(existing.Box,box))
  {existing.Present(itemContext);return;}
  if(existing!=null){existing.Retire();caseWindows.Remove(box.Id);}
  var staging=NativeUiKit.Rect("CaseFlow.NativeHostStaging",uiKit!.Context._infoWindowsContainer);staging.gameObject.SetActive(false);
  GridWindow? native=null;CaseSettingsWindow? window=null;
  try
  {
   native=Object.Instantiate(uiKit.Context._gridWindowTemplate,staging,false);
   var root=native.transform.Cast<RectTransform>();root.gameObject.SetActive(false);
   root.SetParent(uiKit.Context._infoWindowsContainer,false);root.gameObject.name="CaseFlow.Settings."+box.Id;
   // Only normalize owned cloned listeners/components; native Awake will bind its own once.
   if(native._captionPanel!=null)foreach(var drag in native._captionPanel.GetComponents<UIDragComponent>())Object.DestroyImmediate(drag);
   if(native.CloseButton!=null)native.CloseButton.onClick=new UnityEngine.UI.Button.ButtonClickedEvent();
   window=root.gameObject.AddComponent<CaseSettingsWindow>();
   window.Initialize(this,box,uiKit);caseWindows[box.Id]=window;window.Present(itemContext);
  }
  catch(Exception ex)
  {
   caseWindows.Remove(box.Id);if(window!=null)window.Retire();else if(native!=null)Object.Destroy(native.gameObject);
   Fail(Loc.T("箱子设置窗口创建失败，原规则未改动","Failed to create the case settings window; the original rules are unchanged"),ex);
   try{EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(Message);}catch(Exception log){Trace(log.Message);}
  }
  finally{Object.Destroy(staging.gameObject);}
 }
 [HideFromIl2Cpp] internal void NativeUiCleanupWarning(string phase,Exception error)=>Logger.LogWarning("Native shell cleanup "+phase+": "+error);
 [HideFromIl2Cpp] internal void ForgetCaseWindow(CaseSettingsWindow window)
 {
  if(window.Box!=null&&caseWindows.TryGetValue(window.Box.Id,out var existing)&&Il2CppCompat.Same(existing,window))caseWindows.Remove(window.Box.Id);
 }
 [HideFromIl2Cpp] void CloseSettingsWindows()
 {
  foreach(var window in caseWindows.Values.ToArray())if(window!=null)window.Retire();caseWindows.Clear();
 }
 [HideFromIl2Cpp] void DisposeNativeUi()
 {
  CloseSettingsWindows();if(topRoot!=null)Object.Destroy(topRoot.gameObject);
  topRoot=null;uiKit?.Dispose();uiKit=null;uiScreen=null;uiAttempted=false;
 }
 [HideFromIl2Cpp] internal void ChangeCase(CompoundItem box,Action<CaseRule> edit)
 {
  if(!UiEditable||!CurrentUiCase(box)){uiRevision++;return;}
  try{var rule=CaseSettingsModel.Edit(Document,box.Id,box.StringTemplateId);edit(rule);Changed();}
  catch(Exception ex){uiRevision++;Fail(Loc.T("箱子设置未修改，原规则已保留","Case settings were not changed; the original rules were kept"),ex);}
 }
 [HideFromIl2Cpp] internal void QuickToggleCase(CompoundItem box,bool? forceEnable=null)
 {
  if(!CurrentUiCase(box))return;
  if(CaseIdentityConflict(box))
  {
   try{EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(Loc.T("箱子标识与已保存的物品类型不一致，已保留旧规则。","The case identity does not match the saved item type; the original rule was kept."));}catch{}
   return;
  }
  if(!UiEditable)
  {
   try{EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(StackEntryCaption(false));}catch{}
   return;
  }
  bool next=forceEnable??(Rule(box)?.enabled!=true);
  ChangeCase(box,r=>r.enabled=next);
  if(Rule(box)?.enabled!=next)return;
  nextBadgeRefresh=0f;
  var name=Name(box.StringTemplateId);
  Message=next?Loc.T($"已启用快速堆叠：{name}",$"Quick Stack enabled: {name}"):Loc.T($"已停用快速堆叠：{name}",$"Quick Stack disabled: {name}");
  Trace($"QuickToggle case={box.Id} tpl={box.StringTemplateId} enabled={next}");
  try{EFT.Communications.NotificationManager.DisplaySingletonNotification(Message);}catch(Exception ex){Trace("Notification unavailable: "+ex.Message);}
 }
 [HideFromIl2Cpp] internal void ImportCase(CompoundItem box)
 {
  ChangeCase(box,rule=>{
   int added=0;foreach(var item in Direct(box))if(!rule.whitelist.templateIds.Contains(item.StringTemplateId)){rule.whitelist.templateIds.Add(item.StringTemplateId);added++;}
   Message=Loc.T($"已导入 {added} 种物品，不包含嵌套箱内物品。",$"Imported {added} item types, excluding items inside nested cases.");
  });
 }
 [HideFromIl2Cpp] internal ItemIcon? Icon(string template)
 {
  if(icons.TryGetValue(template,out var icon))return icon;
  if(!Templates.ContainsKey(template)||!Singleton<ItemFactory>.Instantiated)return null;
  try
  {
   var item=Singleton<ItemFactory>.Instance.CreateItem(System.Guid.NewGuid().ToString("N").Substring(0,24),template,null);
   iconItems[template]=item;icon=ItemViewFactory.LoadItemIcon(item);icons[template]=icon;return icon;
  }
  catch(Exception ex){Trace("Icon unavailable: "+ex.Message);icons[template]=null!;return null;}
 }
 [HideFromIl2Cpp] internal void FillUiExceptions(NativeUiKit kit,RectTransform parent)
 {
  if(!Ready)
  {
   kit.Note(parent,loading?Loc.T("正在读取配置与物品数据…","Loading configuration and item data…"):Message,90,NativeUiKit.Accent);
   if(!loading&&!saving&&!Running&&!AutomaticBlocked)kit.ActionRow(parent,Loc.T("重试初始化","Retry initialization"),()=>this.StartCoroutine(Load()));
   return;
  }
  if(recoverable!=null)
  {
   kit.Note(parent,Loc.T("检测到未保存的快速堆叠编辑。可恢复编辑，或保留已保存规则。\n恢复不会自动覆盖服务端。","Unsaved Quick Stack edits were detected. Restore them, or keep the saved rules.\nRestoring does not automatically overwrite the server."),56,NativeUiKit.Accent);
   kit.ActionRow(parent,Loc.T("恢复未保存的编辑","Restore unsaved edits"),()=>{
    if(!UiExceptionActionAllowed()||recoverable==null)return;Document=recoverable;recoverable=null;Changed();Message=Loc.T("已恢复编辑，将自动保存并检查版本。","Edits restored; they will be autosaved and the version checked.");
   });
   kit.ActionRow(parent,Loc.T("保留已保存规则，放弃未保存编辑","Keep saved rules, discard unsaved edits"),()=>{
    if(!UiExceptionActionAllowed())return;
    try{storage!.ClearRecovery();recoverable=null;uiRevision++;}catch(Exception ex){Fail(Loc.T("无法清除恢复记录，已保留原文件","Unable to clear the recovery record; the original file was kept"),ex);}
   });
  }
  else if(conflictRevision.HasValue)
  {
   kit.Note(parent,Loc.T($"服务端规则已更新（版本 {conflictRevision}），当前编辑已保留。\n以下操作影响本角色全部规则。",$"Server rules were updated (revision {conflictRevision}); current edits were kept.\nThe actions below affect all rules of this character."),40,NativeUiKit.Accent);
   if(!loading)kit.ActionRow(parent,Loc.T("读取最新版本号（保留当前编辑）","Read latest revision (keep current edits)"),()=>{if(UiExceptionActionAllowed())this.StartCoroutine(ReviewConflict());});
   if(reviewedRevision.HasValue)kit.ActionRow(parent,Loc.T("确认用当前编辑替换服务端全部规则","Confirm: replace all server rules with current edits"),()=>{
    if(!UiExceptionActionAllowed()||!reviewedRevision.HasValue)return;Document.revision=reviewedRevision.Value;reviewedRevision=null;conflictRevision=null;saveError=null;uiWarning=null;Changed();
   });
   if(!loading)kit.ActionRow(parent,Loc.T("确认放弃当前编辑，使用服务端规则","Confirm: discard current edits and use server rules"),()=>{if(UiExceptionActionAllowed())this.StartCoroutine(Load(true));});
  }
  else if(saveError!=null)
  {
   kit.Note(parent,saveError+Loc.T("\n编辑仍然有效，后台将自动重试；请勿删除配置。","\nYour edits are still valid and will be retried in the background; do not delete the configuration."),110,NativeUiKit.Accent);
   if(!saving)kit.ActionRow(parent,Loc.T("立即重试这次失败的保存","Retry the failed save now"),()=>{if(UiExceptionActionAllowed()){saveAt=Time.unscaledTime;this.StartCoroutine(Save());}});
  }
  else if(uiWarning!=null)
  {
   kit.Note(parent,uiWarning,100,NativeUiKit.Accent);kit.ActionRow(parent,Loc.T("知道了","Got it"),()=>uiWarning=null);
  }
  foreach(var button in parent.GetComponentsInChildren<DefaultUIButton>(true))button.Interactable=UiExceptionActionAllowed();
 }
 [HideFromIl2Cpp] void PauseNativeUi(Exception error)
 {
  try{DisposeNativeUi();}catch(Exception cleanup){Logger.LogWarning(cleanup);}
  uiAttempted=true;uiScreen=Screen;Fail(Loc.T("原生界面已暂停，请右键箱子重试；原生仓库不受影响","The native UI is paused; right-click the case to retry. The native stash is unaffected."),error);
 }
 [HideFromIl2Cpp] bool UiExceptionActionAllowed()=>!loading&&!saving&&!Running&&!AutomaticBlocked;
}
