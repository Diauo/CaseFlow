using System;
using System.Collections;
using System.Text;
using BepInEx.Unity.IL2CPP.Utils;
using EFT.UI;
using Il2CppInterop.Runtime.Attributes;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
namespace CaseFlow;
// Temporary passive observer: no mesh refresh, font edits, inventory IDs or scene scans.
public sealed class FoldTextProbe : MonoBehaviour
{
 DefaultUIButton button=null!;
 UnityAction? hoverAction;
 int budget=12;
 public FoldTextProbe(IntPtr ptr):base(ptr){}
 [HideFromIl2Cpp] internal void Initialize(DefaultUIButton ownedButton)
 {
  button=ownedButton;hoverAction=(UnityAction)Hover;button.OnMouseOver.AddListener(hoverAction);Capture("initial");
 }
 [HideFromIl2Cpp] internal void CaptionChanged()=>Capture("caption");
 [HideFromIl2Cpp] void Hover()=>Capture("hover");
 [HideFromIl2Cpp] void Capture(string phase)
 {
  if(budget<=0||button==null||!isActiveAndEnabled)return;
  --budget;this.StartCoroutine(Observe(phase));
 }
 [HideFromIl2Cpp] IEnumerator Observe(string phase)
 {
  yield return null;
  Dump(phase+"/next-frame");
  yield return new WaitForEndOfFrame();
  Dump(phase+"/rendered");
  if(phase=="hover")
  {
   yield return new WaitForSecondsRealtime(.45f);Dump("hover/settled");
  }
 }
 [HideFromIl2Cpp] void Dump(string phase)
 {
  if(button==null||!isActiveAndEnabled)return;
  try{Label(phase,"header",button._headerLabel);Label(phase,"measure",button._sizeLabel);}
  catch(Exception ex){Debug.LogWarning("[CaseFlow.TextProbe] observer error: "+ex.GetType().Name+": "+ex.Message);}
 }
 [HideFromIl2Cpp] void Label(string phase,string role,TextMeshProUGUI label)
 {
  if(label==null)return;
  var info=label.textInfo;var font=label.font;
  var b=new StringBuilder("[CaseFlow.TextProbe] ").Append(phase).Append(" frame=").Append(Time.frameCount).Append(" budgetRemaining=").Append(budget).Append(" role=").Append(role)
   .Append(" text=").Append(label.text).Append(" rect=").Append(label.rectTransform.rect)
   .Append(" color=").Append(label.color).Append(" rendererAlpha=").Append(label.canvasRenderer.GetAlpha())
   .Append(" inheritedAlpha=").Append(label.canvasRenderer.GetInheritedAlpha()).Append(" culled=").Append(label.canvasRenderer.cull)
   .Append(" characters=").Append(info.characterCount).Append(" materials=").Append(info.materialCount)
   .Append(" atlasCount=").Append(font!=null?font.atlasTextureCount:0);
  for(int i=0;i<info.characterCount&&i<32;i++)
  {
   var ch=info.characterInfo[i];if(ch.character!='白'&&ch.character!='名'&&ch.character!='单')continue;
   b.Append(" | char=").Append(ch.character).Append(" visible=").Append(ch.isVisible)
    .Append(" material=").Append(ch.materialReferenceIndex).Append(" vertex=").Append(ch.vertexIndex)
    .Append(" x=").Append(ch.origin).Append("..").Append(ch.xAdvance);
   var glyph=ch.textElement?.glyph;
   if(glyph!=null)b.Append(" glyph=").Append(glyph.index).Append(" atlas=").Append(glyph.atlasIndex)
    .Append(" glyphRect=").Append(glyph.glyphRect.x).Append(',').Append(glyph.glyphRect.y).Append(',').Append(glyph.glyphRect.width).Append(',').Append(glyph.glyphRect.height);
   if(glyph!=null&&ch.fontAsset!=null)
   {
    var atlases=ch.fontAsset.atlasTextures;
    if(atlases!=null&&glyph.atlasIndex>=0&&glyph.atlasIndex<atlases.Length)
     b.Append(" expectedTexture=").Append(atlases[glyph.atlasIndex]!=null?atlases[glyph.atlasIndex].GetInstanceID():0);
   }
   if(ch.materialReferenceIndex<0||ch.materialReferenceIndex>=info.meshInfo.Length)continue;
   var mesh=info.meshInfo[ch.materialReferenceIndex];
   if(mesh.colors32!=null&&ch.vertexIndex>=0&&ch.vertexIndex+3<mesh.colors32.Length)
    b.Append(" alpha=").Append(mesh.colors32[ch.vertexIndex].a).Append(',').Append(mesh.colors32[ch.vertexIndex+1].a).Append(',').Append(mesh.colors32[ch.vertexIndex+2].a).Append(',').Append(mesh.colors32[ch.vertexIndex+3].a);
   if(mesh.vertices!=null&&ch.vertexIndex>=0&&ch.vertexIndex+3<mesh.vertices.Length)
    b.Append(" quad=").Append(mesh.vertices[ch.vertexIndex]).Append("..").Append(mesh.vertices[ch.vertexIndex+2]);
   if(mesh.uvs0!=null&&ch.vertexIndex>=0&&ch.vertexIndex+3<mesh.uvs0.Length)
    b.Append(" uv=").Append(mesh.uvs0[ch.vertexIndex]).Append("..").Append(mesh.uvs0[ch.vertexIndex+2]);
   var texture=mesh.material!=null?mesh.material.mainTexture:null;
   b.Append(" texture=").Append(texture!=null?texture.GetInstanceID():0);
  }
  foreach(var sub in label.GetComponentsInChildren<TMP_SubMeshUI>(true))
  {
   var texture=sub.sharedMaterial!=null?sub.sharedMaterial.mainTexture:null;
   b.Append(" | submesh active=").Append(sub.gameObject.activeInHierarchy).Append(" enabled=").Append(sub.enabled)
    .Append(" alpha=").Append(sub.canvasRenderer.GetAlpha()).Append(" culled=").Append(sub.canvasRenderer.cull)
    .Append(" texture=").Append(texture!=null?texture.GetInstanceID():0);
  }
  Debug.Log(b.ToString());
 }
 void OnDestroy(){if(button!=null&&hoverAction!=null)button.OnMouseOver.RemoveListener(hoverAction);hoverAction=null;}
}
