using System;
using System.Linq;
using EFT.UI;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using Object=UnityEngine.Object;
namespace CaseFlow;
// Only owned objects are changed; native sprites/fonts/templates remain shared and untouched.
internal sealed class NativeUiKit : IDisposable
{
 internal readonly ItemUiContext Context;
 internal readonly TMP_FontAsset FontAsset;
 internal readonly DefaultUIButton ButtonTemplate;
 internal readonly Sprite? BackgroundSprite,HeaderSprite;
 internal static readonly Color Ink=new Color32(214,211,197,255);
 internal static readonly Color Muted=new Color32(153,151,139,255);
 internal static readonly Color Accent=new Color32(189,180,147,255);
 internal static readonly Color Dark=new Color32(20,22,21,250);
 internal static readonly Color Line=new Color32(74,77,72,255);
 TMP_FontAsset? ownedFont;Font? osFont;
 internal NativeUiKit(ItemUiContext context)
 {
  Context=context;
  var template=context._gridWindowTemplate;
  if(template==null||template.Caption==null||template.Caption.font==null)throw new InvalidOperationException(Loc.T("原生窗口字体尚未就绪，请稍后右键重试。","The native window font is not ready; right-click again later."));
  ButtonTemplate=context._messageWindow.GetComponentsInChildren<DefaultUIButton>(true).FirstOrDefault()
   ??throw new InvalidOperationException(Loc.T("原生按钮模板尚未就绪，请稍后右键重试。","The native button template is not ready; right-click again later."));
  FontAsset=template.Caption.font;
  BackgroundSprite=template.WindowTransform.GetComponent<Image>()?.sprite;
  HeaderSprite=template._headerBackground?.sprite;
  if(Loc.Chinese&&!FontAsset.HasCharacter('中',true,false))
  {
   try
   {
    osFont=Font.CreateDynamicFontFromOSFont(new Il2CppStringArray(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimSun"}),20);
    if(osFont==null||!osFont.dynamic)throw new InvalidOperationException(Loc.T("系统中文字体不可用。","No system CJK font is available."));
    ownedFont=TMP_FontAsset.CreateFontAsset(osFont);
    if(ownedFont==null)throw new InvalidOperationException(Loc.T("中文字体图集创建失败。","Failed to create the CJK font atlas."));
    var fallbacks=new Il2CppSystem.Collections.Generic.List<TMP_FontAsset>();fallbacks.Add(FontAsset);
    ownedFont.fallbackFontAssetTable=fallbacks;FontAsset=ownedFont;
   }
   catch{Dispose();throw;}
  }
 }
 internal void ApplyOwnedCaptionFont(TextMeshProUGUI caption)
 {
  if(Loc.Chinese&&(caption.font==null||!caption.font.HasCharacter('中',true,false)))
  {caption.font=FontAsset;caption.fontSharedMaterial=FontAsset.material;}
  caption.richText=false;caption.overflowMode=TextOverflowModes.Ellipsis;
 }
 internal static RectTransform Rect(string name,Transform parent)
 {
  var go=new GameObject(name);go.layer=parent.gameObject.layer;
  var rect=go.AddComponent<RectTransform>();rect.SetParent(parent,false);return rect;
 }
 internal static void Fill(RectTransform rect,float left=0,float top=0,float right=0,float bottom=0)
 {
  rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.pivot=new Vector2(.5f,.5f);
  rect.offsetMin=new Vector2(left,bottom);rect.offsetMax=new Vector2(-right,-top);
 }
 internal static void At(RectTransform rect,float x,float y,float width,float height)
 {
  rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);
  rect.anchoredPosition=new Vector2(x,-y);rect.sizeDelta=new Vector2(width,height);
 }
 internal Image Image(RectTransform rect,Color color,Sprite? sprite=null,bool blocks=false)
 {
  var image=rect.gameObject.AddComponent<Image>();image.sprite=sprite;image.color=color;
  image.type=sprite!=null?UnityEngine.UI.Image.Type.Sliced:UnityEngine.UI.Image.Type.Simple;image.raycastTarget=blocks;return image;
 }
 internal TextMeshProUGUI Text(Transform parent,string text,float size=16,Color? color=null)
 {
  var rect=Rect("Text",parent);var label=rect.gameObject.AddComponent<TextMeshProUGUI>();
  label.font=FontAsset;label.fontSize=size;label.color=color??Ink;label.text=text;label.richText=false;
  label.textWrappingMode=TextWrappingModes.Normal;label.overflowMode=TextOverflowModes.Ellipsis;label.raycastTarget=false;
  return label;
 }
 internal RectTransform Row(Transform parent,float height,string name="Row")
 {
  var rect=Rect(name,parent);var element=rect.gameObject.AddComponent<LayoutElement>();
  element.minHeight=element.preferredHeight=height;element.flexibleHeight=0;return rect;
 }
 internal TextMeshProUGUI Note(Transform parent,string text,float height=48,Color? color=null)
 {
  var row=Row(parent,height,"Note");var label=Text(row,text,15,color??Muted);Fill(label.transform.Cast<RectTransform>(),2,2,2,2);return label;
 }
 internal DefaultUIButton Button(Transform parent,string text,Action action)
 {
  // The caller builds under an inactive owned root: clear actions before native Awake/activation.
  var staging=Rect("ButtonStaging",parent);staging.gameObject.SetActive(false);
  var button=Object.Instantiate(ButtonTemplate,staging,false);button.gameObject.SetActive(false);button.gameObject.name="CaseFlow.Button";
  button.OnClick.RemoveAllListeners();button._minWidth=-1;button.SetRawText(text,17);button.SetTooltips("","");
  foreach(var label in button.GetComponentsInChildren<TextMeshProUGUI>(true))
  {label.font=FontAsset;label.richText=false;}
  var fitter=button.GetComponent<ContentSizeFitter>();if(fitter!=null)fitter.enabled=false;
  button.OnClick.AddListener((UnityAction)(()=>{if(button.Interactable)action();}));
  button.transform.SetParent(parent,false);Object.Destroy(staging.gameObject);button.gameObject.SetActive(true);button.Interactable=true;return button;
 }
 internal DefaultUIButton ActionRow(Transform parent,string text,Action action)
 {
  var row=Row(parent,36,"Action");var button=Button(row,text,action);Fill(button.transform.Cast<RectTransform>(),0,1,0,1);return button;
 }
 internal UpdatableToggle Toggle(Transform parent,string text,Action<bool> action)
 {
  var row=Row(parent,42,"Toggle");row.gameObject.AddComponent<CanvasGroup>();var background=Rect("Checkbox",row);At(background,2,12,19,19);
  var image=Image(background,new Color32(36,39,35,255),HeaderSprite,true);
  var markRect=Rect("Checked",background);Fill(markRect,4,4,4,4);var mark=Image(markRect,Accent);
  var toggle=row.gameObject.AddComponent<UpdatableToggle>();toggle.targetGraphic=image;toggle.graphic=mark;
  toggle.transition=Selectable.Transition.ColorTint;toggle.SetIsOnWithoutNotify(false);toggle.Bind((Il2CppSystem.Action<bool>)action);
  var label=Text(row,text,17);Fill(label.transform.Cast<RectTransform>(),34,8,4,4);
  // The whole row is clickable, not just the small square.
  Image(row,Color.clear,null,true);
  return toggle;
 }
 internal static void SetEditable(UpdatableToggle toggle,bool value)
 {
  toggle.interactable=value;var group=toggle.GetComponent<CanvasGroup>();if(group!=null)group.alpha=value?1f:.45f;
 }
 internal RectTransform Scroll(Transform parent,out ScrollRect scroll)
 {
  var area=Rect("Scroll",parent);scroll=area.gameObject.AddComponent<ScrollRect>();
  scroll.horizontal=false;scroll.vertical=true;scroll.movementType=ScrollRect.MovementType.Clamped;scroll.scrollSensitivity=28;
  var viewport=Rect("Viewport",area);Fill(viewport,0,0,10,0);Image(viewport,new Color(0,0,0,.001f),null,true);
  viewport.gameObject.AddComponent<RectMask2D>();
  var content=Rect("Content",viewport);content.anchorMin=new Vector2(0,1);content.anchorMax=Vector2.one;content.pivot=new Vector2(.5f,1);content.sizeDelta=Vector2.zero;
  var layout=content.gameObject.AddComponent<VerticalLayoutGroup>();layout.spacing=4;layout.padding=new RectOffset(4,4,4,4);
  layout.childControlWidth=true;layout.childControlHeight=true;layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
  content.gameObject.AddComponent<ContentSizeFitter>().verticalFit=ContentSizeFitter.FitMode.PreferredSize;
  scroll.viewport=viewport;scroll.content=content;
  var rail=Rect("Scrollbar",area);rail.anchorMin=new Vector2(1,0);rail.anchorMax=Vector2.one;rail.pivot=new Vector2(1,.5f);rail.offsetMin=new Vector2(-6,0);rail.offsetMax=Vector2.zero;
  var railImage=Image(rail,new Color32(39,42,38,255),null,true);var bar=rail.gameObject.AddComponent<Scrollbar>();bar.direction=Scrollbar.Direction.BottomToTop;bar.targetGraphic=railImage;
  var handle=Rect("Handle",rail);Fill(handle);var handleImage=Image(handle,new Color32(117,116,100,255),null,true);bar.handleRect=handle;bar.targetGraphic=handleImage;
  scroll.verticalScrollbar=bar;scroll.verticalScrollbarVisibility=ScrollRect.ScrollbarVisibility.AutoHide;
  return content;
 }
 internal static void Clear(Transform root)
 {
  for(int i=root.childCount-1;i>=0;i--){var child=root.GetChild(i);child.gameObject.SetActive(false);child.SetParent(null,false);Object.Destroy(child.gameObject);}
 }
 public void Dispose()
 {
  if(ownedFont!=null)
  {
   var textures=ownedFont.atlasTextures;if(textures!=null)foreach(var texture in textures)if(texture!=null)Object.Destroy(texture);
   if(ownedFont.material!=null)Object.Destroy(ownedFont.material);
   Object.Destroy(ownedFont);ownedFont=null;
  }
  if(osFont!=null){Object.Destroy(osFont);osFont=null;}
 }
}
