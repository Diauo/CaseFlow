using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.Settings.Game;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CaseFlow;
// Content and instance marker; the real cloned GridWindow owns chrome and input.
public sealed class CaseSettingsWindow : MonoBehaviour
{
 Plugin owner=null!;NativeUiKit kit=null!;GridWindow host=null!;
 GridWindowContext? context;bool shown;
 Il2CppSystem.Action? nativeClosedAction;
 internal GridWindowContext? WindowContext=>host!=null?host.WindowContext:null;
 internal CompoundItem Box { get; private set; }=null!;
 internal int BindingEpoch { get; private set; }
 RectTransform form=null!,exceptions=null!,seeds=null!,whitelistArea=null!;
 ScrollRect whitelistScroll=null!;DefaultUIButton foldButton=null!,clearButton=null!;
 FoldTextProbe foldProbe=null!;
 readonly WhitelistPanelState panel=new WhitelistPanelState();
 DialogWindowContext? clearDialog;Il2CppSystem.Action? clearDialogClosed;int whitelistCount;
 UpdatableToggle master=null!,white=null!,general=null!;
 TextMeshProUGUI footer=null!,caseTitle=null!;
 readonly List<(Image image,string template)> icons=new List<(Image,string)>();
 long lastVersion=-1;string seedKey="",exceptionKey="";bool retired;
 public CaseSettingsWindow(IntPtr ptr):base(ptr){}
 [HideFromIl2Cpp] internal void Initialize(Plugin plugin,CompoundItem box,NativeUiKit theme)
 {
  owner=plugin;Box=box;kit=theme;BindingEpoch=owner.UiEpoch;host=GetComponent<GridWindow>();
  if(host==null)throw new InvalidOperationException(Loc.T("原版箱子窗口模板无效。","The native case window template is invalid."));
 }
 [HideFromIl2Cpp] void BuildBody()
 {
  var box=Box;var grids=host._containedGrids;
  if(grids==null)throw new InvalidOperationException(Loc.T("原版窗口内容槽尚未就绪。","The native window content slot is not ready."));
  var slot=grids.transform.Cast<RectTransform>();var root=NativeUiKit.Rect("CaseFlow.SettingsBody",slot.parent);
  root.SetSiblingIndex(slot.GetSiblingIndex()+1);root.anchorMin=slot.anchorMin;root.anchorMax=slot.anchorMax;
  root.pivot=slot.pivot;root.anchoredPosition=slot.anchoredPosition;root.sizeDelta=new Vector2(600,630);
  var rootSize=root.gameObject.AddComponent<LayoutElement>();rootSize.minWidth=rootSize.preferredWidth=600;rootSize.minHeight=rootSize.preferredHeight=630;
  grids.gameObject.SetActive(false);kit.Image(root,Color.clear,null,true);
  var identity=NativeUiKit.Rect("Case",root);NativeUiKit.At(identity,16,8,568,54);
  var boxIcon=NativeUiKit.Rect("Icon",identity);NativeUiKit.At(boxIcon,0,0,48,48);AddIcon(boxIcon,box.StringTemplateId);
  caseTitle=kit.Text(identity,owner.Name(box.StringTemplateId),21);NativeUiKit.At(caseTitle.transform.Cast<RectTransform>(),62,10,492,32);
  var content=Stack(root,"Body");NativeUiKit.Fill(content,16,72,16,48);
  exceptions=Stack(content,"Exceptions");exceptions.gameObject.SetActive(false);
  form=Stack(content,"Settings");
  master=kit.Toggle(form,Loc.T("启用快速堆叠","Enable Quick Stack"),v=>owner.ChangeCase(Box,r=>r.enabled=v));
  white=kit.Toggle(form,Loc.T("启用白名单","Enable whitelist"),v=>owner.ChangeCase(Box,r=>r.whitelist.enabled=v));
  general=kit.Toggle(form,Loc.T("泛化匹配","Generalized matching"),v=>owner.ChangeCase(Box,r=>r.whitelist.generalization=v));
  kit.Note(form,Loc.T("启用后，拖入物品会学习白名单。\n泛化：弹药按口径，其他物品按手册分类匹配。","When enabled, items you drag in are learned into the whitelist.\nGeneralized: ammo matches by caliber, other items by handbook category."),42);
  var listHeader=kit.Row(form,38,"WhitelistHeader");
  foldButton=kit.Button(listHeader,Loc.T("白名单 (0) －","Whitelist (0) －"),()=>{panel.ToggleExpanded();UpdateWhitelistView();LayoutRebuilder.ForceRebuildLayoutImmediate(content);});
  NativeUiKit.At(foldButton.transform.Cast<RectTransform>(),0,1,254,34);
  foldProbe=foldButton.gameObject.AddComponent<FoldTextProbe>();foldProbe.Initialize(foldButton);
  var import=kit.Button(listHeader,Loc.T("导入箱内物品","Import case items"),()=>owner.ImportCase(Box));NativeUiKit.At(import.transform.Cast<RectTransform>(),260,1,164,34);
  clearButton=kit.Button(listHeader,Loc.T("清空白名单","Clear whitelist"),RequestClearWhitelist);NativeUiKit.At(clearButton.transform.Cast<RectTransform>(),430,1,130,34);
  whitelistArea=NativeUiKit.Rect("WhitelistViewport",form);
  // Body 510px: fixed form 231 + worst conflict 163 + gap 5 leaves 111px for two rows.
  var size=whitelistArea.gameObject.AddComponent<LayoutElement>();size.minHeight=0;size.preferredHeight=250;size.flexibleHeight=1;
  seeds=kit.Scroll(whitelistArea,out whitelistScroll);NativeUiKit.Fill(whitelistScroll.transform.Cast<RectTransform>());
  footer=kit.Text(root,Loc.T("自动保存","Autosave"),14,NativeUiKit.Muted);NativeUiKit.At(footer.transform.Cast<RectTransform>(),20,590,560,28);
 }
 [HideFromIl2Cpp] void UpdateWhitelistView()
 {
  string text=Loc.T($"白名单 ({whitelistCount}) ",$"Whitelist ({whitelistCount}) ")+(panel.Expanded?"－":"＋");
  if(foldButton.HeaderText!=text){foldButton.SetRawText(text,17);if(foldProbe!=null)foldProbe.CaptionChanged();}
  whitelistArea.gameObject.SetActive(panel.Expanded);
 }
 [HideFromIl2Cpp] void RequestClearWhitelist()
 {
  if(retired||WindowContext==null||!gameObject.activeInHierarchy||BindingEpoch!=owner.UiEpoch||!owner.CurrentUiCase(Box)||!owner.UiEditable||owner.CaseIdentityConflict(Box))return;
  var view=CaseSettingsModel.Preview(owner.Document,Box.Id,Box.StringTemplateId);
  if(view.whitelist.templateIds.Count==0)return;
  // The game's message-window helper would decline an unrelated active dialog.
  if(kit.Context.MessageWindowActive||kit.Context.ScrolledMessageWindowActive)
  {Notify(Loc.T("请先处理当前确认窗口，再清空白名单。","Close the current confirmation window before clearing the whitelist."));return;}
  var token=panel.BeginClear(view.whitelist.templateIds);
  try
  {
   var dialog=kit.Context.ShowMessageWindow(Loc.T($"清空此箱子的 {view.whitelist.templateIds.Count} 项白名单？\n清空白名单不会移除箱内物品。",$"Clear {view.whitelist.templateIds.Count} whitelist entries of this case?\nClearing the whitelist does not remove items from the case."),()=>
   {
    if(retired||WindowContext==null||!gameObject.activeInHierarchy||BindingEpoch!=owner.UiEpoch||!owner.CurrentUiCase(Box)||!owner.UiEditable||owner.CaseIdentityConflict(Box))
    {panel.CancelClear(token);Notify(Loc.T("名单或状态已变化，请重新确认。","The list or state changed; please confirm again."));return;}
    var current=CaseSettingsModel.Preview(owner.Document,Box.Id,Box.StringTemplateId);
    if(!panel.TryConfirmClear(token,current.whitelist.templateIds))
    {Notify(Loc.T("名单或状态已变化，请重新确认。","The list or state changed; please confirm again."));return;}
    owner.ChangeCase(Box,r=>r.whitelist.templateIds.Clear());
   },()=>panel.CancelClear(token),Loc.T("清空白名单","Clear whitelist"),forceShow:true);
   clearDialog=dialog;
   Il2CppSystem.Action? closed=null;
   closed=(Il2CppSystem.Action)(()=>
   {
    if(closed!=null)dialog.remove_OnClose(closed);
    panel.CancelClear(token);
    if(Il2CppCompat.Same(clearDialog,dialog)){clearDialog=null;clearDialogClosed=null;}
   });
   clearDialogClosed=closed;dialog.add_OnClose(closed);
  }
  catch(Exception ex){panel.CancelClear(token);owner.NativeUiCleanupWarning("clear confirmation",ex);Notify(Loc.T("确认窗口未能打开，白名单未改动。","The confirmation window failed to open; the whitelist is unchanged."));}
 }
 [HideFromIl2Cpp] void CloseClearConfirmation()
 {
  panel.CancelPendingClear();var dialog=clearDialog;clearDialog=null;
  if(dialog==null)return;
  if(clearDialogClosed!=null)dialog.remove_OnClose(clearDialogClosed);
  clearDialogClosed=null;TryCleanup(()=>dialog.Decline(),"clear confirmation");
 }
 [HideFromIl2Cpp] void Notify(string text)
 {
  try{EFT.Communications.NotificationManager.DisplaySingletonWarningNotification(text);}
  catch(Exception ex){owner.NativeUiCleanupWarning("settings notification",ex);}
 }
 [HideFromIl2Cpp] RectTransform Stack(Transform parent,string name)
 {
  var rect=NativeUiKit.Rect(name,parent);var layout=rect.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=5;
  layout.childControlWidth=layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;return rect;
 }
 [HideFromIl2Cpp] void AddIcon(RectTransform rect,string template)
 {
  var image=kit.Image(rect,Color.white);image.preserveAspect=true;icons.Add((image,template));
 }
 [HideFromIl2Cpp] internal void Present(ItemContext itemContext)
 {
  if(retired)return;
  if(WindowContext!=null&&gameObject.activeSelf){WindowContext.SetSelected();return;}
  if(!Il2CppCompat.Same(itemContext.Item,Box)||BindingEpoch!=owner.UiEpoch||!owner.CurrentUiCase(Box))
   throw new InvalidOperationException(Loc.T("箱子已变化，请重新打开设置。","The case changed; reopen the settings."));
  context=host.Show(Box,itemContext,owner.Controller!,kit.Context,GameSettingsGroup.EPriorityWindowMode.Disabled);
  shown=true;nativeClosedAction=(Il2CppSystem.Action)NativeClosed;context.add_OnClose(nativeClosedAction);kit.Context.RegisterWindow(host,context);
  if(host._sortPanel!=null)host._sortPanel.gameObject.SetActive(false);
  // SearchableView is attached to the GridWindow root in the actual prefab.
  // Hide its child widgets, never its GameObject (that would hide the whole host).
  var search=host._searchableView;
  if(search!=null)
  {
   if(search._searchButton!=null)search._searchButton.gameObject.SetActive(false);
   if(search._unsearchedPanel!=null)search._unsearchedPanel.gameObject.SetActive(false);
   if(search._searchTimer!=null)search._searchTimer.gameObject.SetActive(false);
   if(search._unsearchedButtonLoader!=null)search._unsearchedButtonLoader.SetActive(false);
  }
  if(host._priorityWindowToggle!=null)host._priorityWindowToggle.gameObject.SetActive(false);
  kit.ApplyOwnedCaptionFont(host.Caption);
  BuildBody();Refresh();LayoutRebuilder.ForceRebuildLayoutImmediate(host.WindowTransform);host.CorrectPosition();
  owner.Trace("Native shell shown; independent context; priority targeting disabled");
 }
 [HideFromIl2Cpp] internal void Refresh()
 {
  if(retired||WindowContext==null||!gameObject.activeSelf)return;
  if(BindingEpoch!=owner.UiEpoch||!owner.CurrentUiCase(Box)){Retire();return;}
  bool layoutDirty=false;
  if(lastVersion!=owner.UiVersion)
  {
   layoutDirty=true;
   lastVersion=owner.UiVersion;caseTitle.text=owner.Name(Box.StringTemplateId);host.Caption.text=caseTitle.text+Loc.T(" 快速堆叠设置"," – Quick Stack Settings");
   var view=CaseSettingsModel.Preview(owner.Document,Box.Id,Box.StringTemplateId);
   master.SetIsOnWithoutNotify(view.enabled);white.SetIsOnWithoutNotify(view.whitelist.enabled);general.SetIsOnWithoutNotify(view.whitelist.generalization);
   string key=string.Join("|",view.whitelist.templateIds);
   whitelistCount=view.whitelist.templateIds.Count;UpdateWhitelistView();
   if(seedKey!=key||seeds.childCount==0)
   {
    seedKey=key;icons.RemoveAll(x=>x.image==null||x.image.transform.IsChildOf(seeds));NativeUiKit.Clear(seeds);
    if(view.whitelist.templateIds.Count==0)kit.Note(seeds,Loc.T("暂无白名单，拖入物品即可学习。","The whitelist is empty; drag items in to learn them."),42);
    foreach(var template in view.whitelist.templateIds)
    {
     var tpl=template;var row=kit.Row(seeds,49,"WhitelistItem");kit.Image(row,new Color32(31,34,30,230));
     var iconRect=NativeUiKit.Rect("Icon",row);NativeUiKit.At(iconRect,6,3,42,42);AddIcon(iconRect,tpl);
     var name=kit.Text(row,owner.Name(tpl),16);NativeUiKit.At(name.transform.Cast<RectTransform>(),60,10,382,30);
     var remove=kit.Button(row,Loc.T("移除","Remove"),()=>owner.ChangeCase(Box,r=>r.whitelist.templateIds.Remove(tpl)));NativeUiKit.At(remove.transform.Cast<RectTransform>(),458,8,80,32);
    }
   }
  }
  bool editable=owner.UiEditable&&!owner.CaseIdentityConflict(Box);
  NativeUiKit.SetEditable(master,editable);NativeUiKit.SetEditable(white,editable);NativeUiKit.SetEditable(general,editable);
  foreach(var button in form.GetComponentsInChildren<DefaultUIButton>(true))button.Interactable=editable;
  foldButton.Interactable=true;clearButton.Interactable=editable&&whitelistCount>0&&clearDialog==null;
  string keyNow=owner.UiExceptionKey+"|"+owner.CaseIdentityConflict(Box);
  if(exceptionKey!=keyNow)
  {
   layoutDirty=true;
   exceptionKey=keyNow;exceptions.gameObject.SetActive(false);NativeUiKit.Clear(exceptions);
   if(owner.CaseIdentityConflict(Box))kit.Note(exceptions,Loc.T("箱子标识与已保存的物品类型不一致，已保留旧规则并禁止修改。","The case identity does not match the saved item type; the old rule was kept and editing is disabled."),70,NativeUiKit.Accent);
   else owner.FillUiExceptions(kit,exceptions);
   exceptions.gameObject.SetActive(exceptions.childCount>0);
  }
  form.gameObject.SetActive(owner.Ready);
  footer.text=owner.UiFooter;
  if(layoutDirty)LayoutRebuilder.ForceRebuildLayoutImmediate(form.parent.Cast<RectTransform>());
  foreach(var entry in icons)
  {
   if(entry.image==null)continue;var sprite=owner.Icon(entry.template)?.Sprite;
   entry.image.sprite=sprite;entry.image.color=sprite!=null?Color.white:Color.clear;
  }
 }
 [HideFromIl2Cpp] void NativeClosed()
 {
  if(retired)return;retired=true;shown=false;CloseClearConfirmation();
  if(context!=null&&nativeClosedAction!=null)context.remove_OnClose(nativeClosedAction);
  nativeClosedAction=null;context=null;owner.ForgetCaseWindow(this);Object.Destroy(gameObject);
 }
 [HideFromIl2Cpp] internal void Retire()
 {
  if(retired)return;retired=true;CloseClearConfirmation();
  CloseNative();owner.ForgetCaseWindow(this);Object.Destroy(gameObject);
 }
 [HideFromIl2Cpp] void CloseNative()
 {
  try
  {
   if(shown&&host!=null&&host.WindowContext!=null)host.Close();
   else CleanupPartialShow();
  }
  catch(Exception ex){owner.NativeUiCleanupWarning("close",ex);CleanupPartialShow();}
  finally
  {
   if(context!=null&&nativeClosedAction!=null)context.remove_OnClose(nativeClosedAction);
   nativeClosedAction=null;context=null;shown=false;
  }
 }
 [HideFromIl2Cpp] void CleanupPartialShow()
 {
  if(host==null)return;
  var partial=host.WindowContext??context;
  // Unhook recursive native Close before disposing an incompletely shown host.
  if(partial!=null)
  {
   if(nativeClosedAction!=null)partial.remove_OnClose(nativeClosedAction);
   partial.OnCloseField=null;
  }
  TryCleanup(()=>{var bound=host._itemOwner;if(bound!=null)bound.UnregisterView(host.TryCast<EFT.IItemRelatedView>());},"owner");
  TryCleanup(()=>host.UI?.Dispose(),"UI disposables");
  TryCleanup(()=>{if(host._searchableView!=null)host._searchableView.Close();},"search UI");
  TryCleanup(()=>partial?.Close(),"context");host.WindowContext=null;
  TryCleanup(()=>{var grids=host._containedGrids;if(grids!=null){grids.gameObject.SetActive(false);Object.Destroy(grids.gameObject);}host._containedGrids=null;},"generated grids");
  // Keep the owner reachable until all native UI/context disposables have finished.
  TryCleanup(()=>host._itemOwner=null,"owner reference");
 }
 [HideFromIl2Cpp] void TryCleanup(Action action,string phase)
 {
  try{action();}catch(Exception ex){owner.NativeUiCleanupWarning(phase,ex);}
 }
 void OnDestroy()
 {
  if(retired)return;retired=true;CloseClearConfirmation();
  CloseNative();if(owner!=null)owner.ForgetCaseWindow(this);
 }
}
