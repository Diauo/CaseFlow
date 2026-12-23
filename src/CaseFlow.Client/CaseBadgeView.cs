using System;
using System.Collections.Generic;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CaseFlow;
// One reusable binding per pooled native view; all visuals are owned children only.
[DisallowMultipleComponent]
public sealed class CaseBadgeView : MonoBehaviour
{
 Plugin? owner;GridItemView view=null!;CompoundItem? box;ItemController? controller;
 RectTransform? root,corner,sample;Image? sampleImage;
 readonly List<Graphic> native=new List<Graphic>();
 readonly List<BadgeRect> blocked=new List<BadgeRect>();
 readonly Il2CppStructArray<Vector3> points=new Il2CppStructArray<Vector3>(4);
 public CaseBadgeView(IntPtr ptr):base(ptr){}
 [HideFromIl2Cpp] internal void Bind(Plugin plugin,GridItemView current,ItemController nativeController)
 {
  Detach();owner=plugin;view=current;box=Il2CppCompat.TryCast<CompoundItem>(current.Item);controller=nativeController;
  if(box==null||view._infoPanel==null){Detach();return;}
  AddNative(view._infoPanel.GetComponentsInChildren<Graphic>(true));
  AddNative(view._secureIcon);AddNative(view._lockedIcon);AddNative(view._togglableIcon);AddNative(view._tagColor);
  AddNative(view.Caption);AddNative(view.TagName);AddNative(view.ItemValue);AddNative(view.ItemInscription);
  if(view._lockIcon!=null)AddNative(view._lockIcon.GetComponentsInChildren<Graphic>(true));
  if(view._wishlistView!=null)AddNative(view._wishlistView.GetComponentsInChildren<Graphic>(true));
  owner.RegisterBadge(this);
 }
 [HideFromIl2Cpp] void AddNative(Graphic? graphic){if(graphic!=null&&!native.Contains(graphic))native.Add(graphic);}
 [HideFromIl2Cpp] void AddNative(Il2CppArrayBase<Graphic> graphics){foreach(var graphic in graphics)AddNative(graphic);}
 [HideFromIl2Cpp] internal void RefreshBadge()
 {
  if(owner==null||view==null||box==null||!Il2CppCompat.Same(view.Item,box)||!Il2CppCompat.Same(controller,owner.Controller)||!owner.InStash||!owner.Ready||view._infoPanel==null||!view._infoPanel.gameObject.activeInHierarchy)
  {Hide();return;}
  var state=CaseBadgeModel.Resolve(owner.Document,box.Id,box.StringTemplateId,owner.Ready);
  if(!state.Enabled){Hide();return;}
  var panel=view._infoPanel;var rect=panel.rect;
  if(!Obstacles(panel,rect)||!CaseBadgeLayout.TryCorner(rect.width,rect.height,blocked,out var placement)){Hide();return;}
  EnsureVisual();root!.gameObject.SetActive(true);Place(corner!,placement);blocked.Add(placement);
  var footprint=box.CalculateCellSize();
  var sprite=footprint.X>=2&&footprint.Y>=2&&state.Seed!=null?owner.Icon(state.Seed)?.Sprite:null;
  float cellSize=ItemViewFactory.GetCellPixelSize(new(1,1)).X;
  BadgeRect iconPlacement=default;
  bool showSample=sprite!=null&&CaseBadgeLayout.TrySample(rect.width,rect.height,footprint.X,footprint.Y,cellSize,blocked,out iconPlacement);
  sample!.gameObject.SetActive(showSample);
  if(showSample)
  {Place(sample,iconPlacement);sampleImage!.sprite=sprite;}
 }
 [HideFromIl2Cpp] bool Obstacles(RectTransform panel,Rect panelRect)
 {
  blocked.Clear();if(panelRect.width<=0||panelRect.height<=0)return false;
  foreach(var graphic in native)
  {
   if(graphic==null||!graphic.isActiveAndEnabled||graphic.color.a<=.01f)continue;
   var transform=graphic.rectTransform;
   var text=Il2CppCompat.TryCast<TMP_Text>(graphic);
   if(text!=null)
   {
    if(string.IsNullOrEmpty(text.text))continue;
    var bounds=text.textBounds;if(bounds.size.x<=0||bounds.size.y<=0)return false;
    points[0]=transform.TransformPoint(new Vector3(bounds.min.x,bounds.min.y,0));
    points[1]=transform.TransformPoint(new Vector3(bounds.min.x,bounds.max.y,0));
    points[2]=transform.TransformPoint(new Vector3(bounds.max.x,bounds.max.y,0));
    points[3]=transform.TransformPoint(new Vector3(bounds.max.x,bounds.min.y,0));
   }
   else transform.GetWorldCorners(points);
   float left=float.PositiveInfinity,bottom=float.PositiveInfinity,right=float.NegativeInfinity,top=float.NegativeInfinity;
   for(int i=0;i<points.Length;i++)
   {
    var local=panel.InverseTransformPoint(points[i]);left=Mathf.Min(left,local.x);bottom=Mathf.Min(bottom,local.y);right=Mathf.Max(right,local.x);top=Mathf.Max(top,local.y);
   }
   float width=right-left,height=top-bottom;
   // Broad background/border graphics are not corner metadata and remain untouched.
   if(text==null&&width*height>panelRect.width*panelRect.height*.55f)continue;
   if(width>0&&height>0)blocked.Add(new BadgeRect(left-panelRect.xMin-1,bottom-panelRect.yMin-1,width+2,height+2));
  }
  return true;
 }
 [HideFromIl2Cpp] void EnsureVisual()
 {
  if(root!=null)return;
  root=NativeUiKit.Rect("CaseFlow.Badges",view._infoPanel);NativeUiKit.Fill(root);
  root.gameObject.AddComponent<LayoutElement>().ignoreLayout=true;
  var group=root.gameObject.AddComponent<CanvasGroup>();group.blocksRaycasts=false;group.interactable=false;
  corner=NativeUiKit.Rect("Enabled",root);Paint(corner,new Color32(32,48,38,240));
  for(int i=0;i<3;i++)
  {
   var stripe=NativeUiKit.Rect("Stack",corner);stripe.anchorMin=stripe.anchorMax=stripe.pivot=Vector2.zero;
   stripe.anchoredPosition=new Vector2(3,3+i*3);stripe.sizeDelta=new Vector2(8,2);Paint(stripe,NativeUiKit.Accent);
  }
  sample=NativeUiKit.Rect("FirstWhitelistSeed",root);Paint(sample,new Color32(20,22,21,230));
  var icon=NativeUiKit.Rect("Icon",sample);NativeUiKit.Fill(icon);sampleImage=Paint(icon,Color.white);sampleImage.preserveAspect=true;
 }
 [HideFromIl2Cpp] static Image Paint(RectTransform rect,Color color)
 {
  var image=rect.gameObject.AddComponent<Image>();image.color=color;image.raycastTarget=false;return image;
 }
 [HideFromIl2Cpp] static void Place(RectTransform rect,BadgeRect position)
 {
  rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero;
  rect.anchoredPosition=new Vector2(position.X,position.Y);rect.sizeDelta=new Vector2(position.Width,position.Height);
 }
 [HideFromIl2Cpp] internal void Hide(){if(root!=null)root.gameObject.SetActive(false);}
 [HideFromIl2Cpp] internal void Detach()
 {
  var previous=owner;owner=null;if(previous!=null)previous.UnregisterBadge(this);
  box=null;controller=null;native.Clear();blocked.Clear();
  if(root!=null){root.gameObject.SetActive(false);Object.Destroy(root.gameObject);}
  root=corner=sample=null;sampleImage=null;
 }
 void OnDisable()=>Hide();
 void OnDestroy()=>Detach();
}
