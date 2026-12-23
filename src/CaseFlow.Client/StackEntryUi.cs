using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CaseFlow;
public sealed partial class Plugin
{
 readonly HashSet<StackSortAnchor> stackSorts=new HashSet<StackSortAnchor>();
 readonly HashSet<StackBodyAnchor> stackBodies=new HashSet<StackBodyAnchor>();
 readonly List<StackSortAnchor> sortBuffer=new List<StackSortAnchor>();
 readonly List<StackBodyAnchor> bodyBuffer=new List<StackBodyAnchor>();
 bool stackEntryFailed;
 [HideFromIl2Cpp] void EnableStackEntries(){try{StackEntryPatches.Enable();}catch(Exception ex){StackEntryError(ex);}}
 [HideFromIl2Cpp] internal void StackEntryError(Exception error)
 {
  if(stackEntryFailed)return;stackEntryFailed=true;HideStackEntries();
  Logger.LogWarning("归集按钮已暂停，原版整理与仓库仍可使用："+error);
 }
 [HideFromIl2Cpp] internal void TrackStackSort(GridSortPanel panel,InventoryController controller,CompoundItem item)
 {
  var anchor=panel.GetComponent<StackSortAnchor>();
  if(stackEntryFailed||Il2CppCompat.TryCast<BackEndInventoryController>(controller)==null||!Il2CppCompat.Same(item,controller.Inventory.Stash)){if(anchor!=null)anchor.Release();return;}
  if(anchor==null)anchor=panel.gameObject.AddComponent<StackSortAnchor>();
  anchor.Bind(this,panel,controller,item);stackSorts.Add(anchor);
 }
 [HideFromIl2Cpp] internal void TrackStackBody(ContainersPanel panel,InventoryController controller,InventoryEquipment equipment)
 {
  var anchor=panel.GetComponent<StackBodyAnchor>();
  if(stackEntryFailed||Il2CppCompat.TryCast<BackEndInventoryController>(controller)==null){if(anchor!=null)anchor.Release();return;}
  if(anchor==null)anchor=panel.gameObject.AddComponent<StackBodyAnchor>();
  anchor.Bind(this,panel,controller,equipment);stackBodies.Add(anchor);
 }
 [HideFromIl2Cpp] internal void ForgetStackSort(StackSortAnchor anchor)=>stackSorts.Remove(anchor);
 [HideFromIl2Cpp] internal void ForgetStackBody(StackBodyAnchor anchor)=>stackBodies.Remove(anchor);
 [HideFromIl2Cpp] internal bool StackBindingCurrent(Component panel,InventoryController controller,CompoundItem stash)=>InStash&&Il2CppCompat.Same(Controller,controller)&&Il2CppCompat.Same(controller.Inventory.Stash,stash)&&Screen!=null&&panel!=null&&panel.transform.IsChildOf(Screen.transform);
 [HideFromIl2Cpp] internal bool StackBodyBindingCurrent(ContainersPanel panel,InventoryController controller,CompoundItem stash,InventoryEquipment equipment)=>InStash&&Il2CppCompat.Same(Controller,controller)&&Il2CppCompat.Same(controller.Inventory.Stash,stash)&&Il2CppCompat.Same(controller.Inventory.Equipment,equipment)&&panel!=null&&panel.gameObject.activeInHierarchy;
 [HideFromIl2Cpp] void RefreshStackEntries()
 {
  if(stackEntryFailed)return;
  try
  {
   Button? template=null;
   sortBuffer.Clear();sortBuffer.AddRange(stackSorts);
   foreach(var anchor in sortBuffer)
   {
    if(anchor==null){stackSorts.Remove(anchor!);continue;}
    if(anchor.Refresh()&&anchor.Native!=null)template=anchor.Native._button;
   }
   bodyBuffer.Clear();bodyBuffer.AddRange(stackBodies);
   foreach(var anchor in bodyBuffer)
   {if(anchor==null){stackBodies.Remove(anchor!);continue;}anchor.Refresh(template);}
  }
  catch(Exception ex){StackEntryError(ex);}
 }
 [HideFromIl2Cpp] void HideStackEntries()
 {
  foreach(var anchor in stackSorts.ToArray())if(anchor!=null)anchor.Hide();
  foreach(var anchor in stackBodies.ToArray())if(anchor!=null)anchor.Hide();
 }
 [HideFromIl2Cpp] void DisposeStackEntries()
 {
  foreach(var anchor in stackSorts.ToArray())if(anchor!=null)anchor.Release();
  foreach(var anchor in stackBodies.ToArray())if(anchor!=null)anchor.Release();
  stackSorts.Clear();stackBodies.Clear();
 }
 [HideFromIl2Cpp] internal NativeStackAction CreateStackAction(Button template,Transform parent,bool unload,Func<bool> current,TMP_Text? fontSource=null)
 {
  var staging=NativeUiKit.Rect("CaseFlow.ActionStaging",parent);staging.gameObject.SetActive(false);
  GameObject? clone=null;
  try
  {
   clone=Object.Instantiate(template.gameObject,staging,false);clone.SetActive(false);clone.name=unload?"CaseFlow.BodyUnload":"CaseFlow.QuickStack";
   // The real prefab has GridSortPanel on the Button GO. Remove ONLY cloned controllers before Awake/activation.
   foreach(var native in clone.GetComponentsInChildren<GridSortPanel>(true))Object.DestroyImmediate(native);
   foreach(var copied in clone.GetComponentsInChildren<StackSortAnchor>(true))Object.DestroyImmediate(copied);
   var button=clone.GetComponent<Button>();button.onClick=new Button.ButtonClickedEvent();
   clone.transform.SetParent(parent,false);var layout=clone.GetComponent<LayoutElement>();if(layout==null)layout=clone.AddComponent<LayoutElement>();layout.ignoreLayout=true;
   foreach(var group in clone.GetComponents<CanvasGroup>()){group.alpha=1;group.interactable=true;group.blocksRaycasts=true;}
   var icon=clone.transform.Find("SortIcon")?.GetComponent<Image>();
   if(icon==null)icon=clone.GetComponentsInChildren<Image>(true).FirstOrDefault(x=>!Il2CppCompat.Same(x.transform,clone.transform)&&x.sprite!=null);
   if(icon==null)throw new InvalidOperationException(Loc.T("原版整理图标未找到","The native sort icon was not found"));
   icon.color=new Color32(231,201,97,255); // owned Graphic vertex color; borrowed sprite/material are untouched.
   foreach(var text in clone.GetComponentsInChildren<TMP_Text>(true))text.text="";
   if(unload)
   {
    icon.enabled=false; // unload is a text button: arrow + label, visibly different from the stack icon.
    var existing=clone.GetComponentsInChildren<TMP_Text>(true).FirstOrDefault(x=>x.font!=null);
    var label=NativeUiKit.Rect("CaseFlow.UnloadLabel",clone.transform);label.anchorMin=Vector2.zero;label.anchorMax=Vector2.one;label.offsetMin=label.offsetMax=Vector2.zero;
    var tmp=label.gameObject.AddComponent<TextMeshProUGUI>();
    var font=fontSource!=null?fontSource.font:existing!=null?existing.font:null;
    if(Loc.Chinese&&uiKit!=null&&(font==null||!font.HasCharacter('卸',true,false)))font=uiKit.FontAsset;
    if(font!=null)tmp.font=font;
    tmp.text=Loc.T("→ 卸货","→ Unload");tmp.fontSize=12;tmp.alignment=TextAlignmentOptions.Center;tmp.color=new Color32(231,201,97,255);tmp.textWrappingMode=TextWrappingModes.NoWrap;tmp.raycastTarget=false;
   }
   var tooltips=clone.GetComponentsInChildren<HoverTooltipArea>(true);
   if(tooltips.Length==0)tooltips=new Il2CppReferenceArray<HoverTooltipArea>(new[]{clone.AddComponent<HoverTooltipArea>()});
   foreach(var tooltip in tooltips)
   {
    tooltip.enabled=true;tooltip.SetMessageText((Il2CppSystem.Func<string>)(()=>
    {
     var caption=StackEntryCaption(unload);var status=StackStatusText;
     return !Running&&status.Length>0?caption+"\n"+status:caption;
    }));
   }
   var action=clone.AddComponent<NativeStackAction>();action.Initialize(this,button,current,unload);
   if(unload)action.Label=clone.transform.Find("CaseFlow.UnloadLabel")?.GetComponent<TMP_Text>();
   button.onClick.AddListener((UnityAction)(()=>{if(current()&&!action.SuppressClick)StartStack(unload);}));
   clone.SetActive(true);return action;
  }
  catch{if(clone!=null)Object.Destroy(clone);throw;}
  finally{Object.Destroy(staging.gameObject);}
 }
}
public sealed class NativeStackAction:MonoBehaviour,UnityEngine.EventSystems.IBeginDragHandler,UnityEngine.EventSystems.IDragHandler,UnityEngine.EventSystems.IEndDragHandler
{
  internal Func<bool>? CanDrag;internal Action<UnityEngine.EventSystems.PointerEventData>? DragBegin,DragMove,DragEnd;internal Action? CancelDrag;internal TMP_Text? Label;
  bool dragActive;int lastDragFrame=-1;GameObject? forward;
  public NativeStackAction(IntPtr ptr):base(ptr){}
  internal bool SuppressClick=>dragActive||lastDragFrame==Time.frameCount;
  // Alt+left-drag moves the button; any other drag is handed to the nearest ancestor handler so the panel can still scroll.
  public void OnBeginDrag(UnityEngine.EventSystems.PointerEventData e)
  {
   dragActive=e.button==UnityEngine.EventSystems.PointerEventData.InputButton.Left&&CanDrag!=null&&CanDrag();forward=null;
   if(dragActive){DragBegin?.Invoke(e);return;}
   if(transform.parent!=null)forward=UnityEngine.EventSystems.ExecuteEvents.ExecuteHierarchy(transform.parent.gameObject,e,UnityEngine.EventSystems.ExecuteEvents.beginDragHandler);
  }
  public void OnDrag(UnityEngine.EventSystems.PointerEventData e)
  {
   if(dragActive)DragMove?.Invoke(e);
   else if(forward!=null)UnityEngine.EventSystems.ExecuteEvents.Execute(forward,e,UnityEngine.EventSystems.ExecuteEvents.dragHandler);
  }
  public void OnEndDrag(UnityEngine.EventSystems.PointerEventData e)
  {
   if(dragActive){lastDragFrame=Time.frameCount;DragEnd?.Invoke(e);}
   else if(forward!=null)UnityEngine.EventSystems.ExecuteEvents.Execute(forward,e,UnityEngine.EventSystems.ExecuteEvents.endDragHandler);
   dragActive=false;forward=null;
  }
  void OnDisable(){if(dragActive)CancelDrag?.Invoke();dragActive=false;forward=null;}
 Plugin? owner;Button button=null!;Func<bool> current=null!;
 [HideFromIl2Cpp] internal void Initialize(Plugin plugin,Button native,Func<bool> guard,bool unload){owner=plugin;button=native;current=guard;}
 [HideFromIl2Cpp] internal void Refresh()
 {
  bool valid=owner!=null&&current();gameObject.SetActive(valid);
  if(valid)button.interactable=owner!.Running||owner.CanStartStack;
 }
 [HideFromIl2Cpp] internal void Hide()=>gameObject.SetActive(false);
 [HideFromIl2Cpp] internal void Retire(){Hide();Object.Destroy(gameObject);}
}
public sealed class StackSortAnchor:MonoBehaviour
{
 Plugin? owner;internal GridSortPanel? Native;InventoryController controller=null!;CompoundItem stash=null!;NativeStackAction? action;
 readonly StackToolbarLayout toolbar=new StackToolbarLayout();
 public StackSortAnchor(IntPtr ptr):base(ptr){}
 [HideFromIl2Cpp] internal void Bind(Plugin plugin,GridSortPanel native,InventoryController inventory,CompoundItem item)
 {Release();owner=plugin;Native=native;controller=inventory;stash=item;}
 [HideFromIl2Cpp] bool Current()=>owner!=null&&Native!=null&&Native.gameObject.activeInHierarchy&&owner.StackBindingCurrent(Native,controller,stash);
 [HideFromIl2Cpp] internal bool Refresh()
 {
  if(!Current()){Hide();return false;}
  if(action==null)action=owner!.CreateStackAction(Native!._button,Native._button.transform.parent,false,Current);
  var original=Native!._button.transform.Cast<RectTransform>();var rect=action.transform.Cast<RectTransform>();
  if(!Il2CppCompat.Same(rect.parent,original.parent))rect.SetParent(original.parent,false);
  toolbar.Apply(original,ItemViewFactory.CellSize+ItemViewFactory.BorderSize);
  rect.anchorMin=original.anchorMin;rect.anchorMax=original.anchorMax;rect.pivot=original.pivot;rect.sizeDelta=original.sizeDelta;
  rect.anchoredPosition=original.anchoredPosition+Vector2.up*(original.rect.height+4f);
  action.Refresh();return true;
 }
 [HideFromIl2Cpp] internal void Hide(){toolbar.Restore();if(action!=null)action.Hide();}
 [HideFromIl2Cpp] internal void Release(){toolbar.Restore();if(action!=null)action.Retire();action=null;var previous=owner;owner=null;if(previous!=null)previous.ForgetStackSort(this);}
 void OnDestroy()=>Release();
 void OnDisable()=>Hide();
}
public sealed class StackBodyAnchor:MonoBehaviour
{
 Plugin? owner;ContainersPanel panel=null!;InventoryController controller=null!;InventoryEquipment equipment=null!;CompoundItem stash=null!;
 NativeStackAction? action;SlotView? pockets;TMP_Text? header;bool dragging;Vector2 grab;RectTransform? hostRect;
  static Vector2 UnloadSize=>Loc.Chinese?new Vector2(64,20):new Vector2(76,20);
  static bool AltHeld=>Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt);
  Vector2 reference;Rect bounds;
  // Reference = right edge of the pockets row, vertically centered on its title. The saved offset is relative to it,
  // so scrolling (row and button move together) and resolution/scale changes keep the button attached to the row.
   static readonly Il2CppStructArray<Vector3> corners=new Il2CppStructArray<Vector3>(4);
   GridView[]? grids;float nextScan;Vector2 lastLogged=new Vector2(float.NaN,float.NaN);
   public StackBodyAnchor(IntPtr ptr):base(ptr){}
   [HideFromIl2Cpp] static Rect HostRect(RectTransform host,RectTransform source)
   {
    source.GetWorldCorners(corners);var a=host.InverseTransformPoint(corners[0]);var b=host.InverseTransformPoint(corners[2]);
    return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
   }
   // The pocket grids never change while the panel is bound; rescan only when one is gone, or (throttled) while none was found.
   [HideFromIl2Cpp] GridView[] Grids()
   {
    if(grids!=null&&grids.Length>0&&Array.TrueForAll(grids,x=>x!=null))return grids;
    if(grids!=null&&Time.unscaledTime<nextScan)return grids;
    grids=pockets!.GetComponentsInChildren<GridView>(true).ToArray();nextScan=Time.unscaledTime+.5f;return grids;
   }
   [HideFromIl2Cpp] void Measure(RectTransform host)
   {
    var panelRect=HostRect(host,panel.transform.Cast<RectTransform>());
    // The pockets row = the pocket grids; use their rightmost edge, fall back to the slot rect, then keep inside the panel.
    float right=float.NaN;
    foreach(var grid in Grids())
    {
     if(grid==null||!grid.gameObject.activeInHierarchy)continue;
     var r=HostRect(host,grid.transform.Cast<RectTransform>());if(r.width>1&&r.height>1&&(float.IsNaN(right)||r.xMax>right))right=r.xMax;
    }
    if(float.IsNaN(right)||float.IsInfinity(right))right=HostRect(host,pockets!.transform.Cast<RectTransform>()).xMax;
    var clamped=Mathf.Clamp(right,panelRect.xMin+UnloadSize.x,panelRect.xMax);
    var mid=host.InverseTransformPoint(header!.rectTransform.TransformPoint(new Vector3(0,header.rectTransform.rect.center.y,0))).y;
    reference=new Vector2(clamped-UnloadSize.x,mid);
    bounds=Rect.MinMaxRect(panelRect.xMin,mid-300f,panelRect.xMax,mid+300f);
    if(!dragging&&owner!=null&&owner.DebugLog.Value&&!((reference-lastLogged).sqrMagnitude<.25f)){lastLogged=reference;owner.Trace("Unload button reference="+reference+" panel="+panelRect+" gridRight="+right);}
   }
  [HideFromIl2Cpp] Vector2 Clamp(Vector2 p)
  {
   float maxX=Mathf.Max(bounds.xMin,bounds.xMax-UnloadSize.x);
   return new Vector2(Mathf.Clamp(p.x,bounds.xMin,maxX),Mathf.Clamp(p.y,bounds.yMin,bounds.yMax));
  }
  [HideFromIl2Cpp] void WireDrag(NativeStackAction a)
  {
   a.CanDrag=()=>AltHeld&&hostRect!=null;
   a.CancelDrag=()=>dragging=false;
    a.DragBegin=e=>{dragging=true;var h=hostRect!;Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(h,e.position,e.pressEventCamera,out local);grab=(Vector2)a.transform.Cast<RectTransform>().localPosition-local;};
   a.DragMove=e=>{var h=hostRect;if(h==null)return;Measure(h);Vector2 local;RectTransformUtility.ScreenPointToLocalPointInRectangle(h,e.position,e.pressEventCamera,out local);a.transform.Cast<RectTransform>().localPosition=Clamp(local+grab);};
   a.DragEnd=e=>
   {
    dragging=false;var h=hostRect;if(h==null)return;Measure(h);var p=(Vector2)a.transform.Cast<RectTransform>().localPosition-reference;owner?.SaveUnloadOffset(p);
   };
  }
 [HideFromIl2Cpp] internal void Bind(Plugin plugin,ContainersPanel native,InventoryController inventory,InventoryEquipment gear)
 {Release();owner=plugin;panel=native;controller=inventory;equipment=gear;stash=inventory.Inventory.Stash;}
 [HideFromIl2Cpp] bool Current()=>owner!=null&&owner.StackBodyBindingCurrent(panel,controller,stash,equipment);
 [HideFromIl2Cpp] internal void Refresh(Button? template)
 {
  if(!Current()||template==null){Hide();return;}
  if(pockets==null){var targetSlot=equipment.GetSlot(EquipmentSlot.Pockets);pockets=panel.GetComponentsInChildren<SlotView>(true).FirstOrDefault(x=>Il2CppCompat.Same(x.Slot,targetSlot));}
  if(pockets==null){Hide();return;}
  if(header==null||!header.gameObject.activeInHierarchy)
  {
   if(action!=null)action.Retire();action=null;header=null;
   if(pockets._slotHeader!=null&&pockets._slotHeader.gameObject.activeInHierarchy)
    header=pockets._slotHeader.GetComponentsInChildren<TMP_Text>(false).FirstOrDefault(x=>x.GetComponentInParent<NativeStackAction>()==null);
   if(header==null&&pockets._headerText!=null&&pockets._headerText.gameObject.activeInHierarchy)header=pockets._headerText;
  }
  if(header==null){Hide();return;}
  // A pockets header is non-selectable; mount beside it, not under its disabled click/legacy-text branch.
  var host=Il2CppCompat.TryCast<RectTransform>(pockets._slotHeader!=null&&pockets._slotHeader.gameObject.activeInHierarchy?pockets._slotHeader.transform.parent:header.transform.parent);
  if(host==null){Hide();return;}
  if(action==null){action=owner!.CreateStackAction(template,host,true,Current,header);WireDrag(action);}
  hostRect=host;var rect=action.transform.Cast<RectTransform>();
  if(!Il2CppCompat.Same(rect.parent,host))rect.SetParent(host,false);
  rect.anchorMin=rect.anchorMax=Vector2.zero;rect.pivot=new Vector2(0,.5f);rect.sizeDelta=UnloadSize;
  if(dragging){action.Refresh();return;}
   var caption=Loc.T("→ 卸货","→ Unload");
   if(action.Label!=null)
   {
    if(Loc.Chinese&&owner!.UiFont!=null&&(action.Label.font==null||!action.Label.font.HasCharacter('卸',true,false)))action.Label.font=owner.UiFont;
    if(action.Label.text!=caption)action.Label.text=caption;
   }
  Measure(host);var pos=Clamp(reference+owner!.UnloadOffset);
  rect.anchoredPosition=new Vector2(pos.x-host.rect.xMin,pos.y-host.rect.yMin);action.Refresh();
 }
 [HideFromIl2Cpp] internal void Hide(){dragging=false;if(action!=null)action.Hide();}
 [HideFromIl2Cpp] internal void Release(){dragging=false;if(action!=null)action.Retire();action=null;pockets=null;header=null;grids=null;var previous=owner;owner=null;if(previous!=null)previous.ForgetStackBody(this);}
 void OnDestroy()=>Release();
 void OnDisable()=>Hide();
}
