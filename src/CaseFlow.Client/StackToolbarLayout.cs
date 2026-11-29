using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
namespace CaseFlow;
// Reversible lease over current-stash toolbar positions; never reparent or rewire native controls.
internal sealed class StackToolbarLayout
{
 sealed class Position{internal Vector2 Original,Applied;internal Position(Vector2 value){Original=Applied=value;}}
 readonly Dictionary<RectTransform,Position> positions=new Dictionary<RectTransform,Position>();
 readonly List<RectTransform> stale=new List<RectTransform>();
 readonly Vector3[] corners=new Vector3[4];Transform? parent;
 internal void Apply(RectTransform sort,float cellPitch)
 {
  if(parent!=sort.parent){Restore();parent=sort.parent;}
  if(parent==null)return;
  var sortBounds=Bounds(sort,parent);
  foreach(Transform child in parent)
  {
   if(child==sort||child is not RectTransform rect||rect.name.StartsWith("CaseFlow.",StringComparison.Ordinal)||positions.ContainsKey(rect))continue;
   if(!StackUiPolicy.ShiftSibling(sortBounds,Bounds(rect,parent),cellPitch))continue; // cheap geometry first; component scan only for candidates
   if(rect.GetComponentsInChildren<MonoBehaviour>(true).Any(x=>x is IPointerClickHandler))positions.Add(rect,new Position(rect.anchoredPosition));
  }
  stale.Clear();
  foreach(var pair in positions)
  {
   var rect=pair.Key;if(rect==null||rect.parent!=parent){stale.Add(rect!);continue;}
   var position=pair.Value;
   // A native/mod-driven relayout is a new baseline, not a reason to accumulate another offset.
   var live=rect.anchoredPosition;
   if(!Mathf.Approximately(live.y,position.Applied.y))position.Original=new Vector2(live.x,live.y);
   position.Applied=new Vector2(live.x,position.Original.y+cellPitch);rect.anchoredPosition=position.Applied;
  }
  for(int i=0;i<stale.Count;i++)positions.Remove(stale[i]);
 }
 BadgeRect Bounds(RectTransform rect,Transform coordinates)
 {
  rect.GetWorldCorners(corners);float left=float.PositiveInfinity,bottom=float.PositiveInfinity,right=float.NegativeInfinity,top=float.NegativeInfinity;
  foreach(var point in corners){var local=coordinates.InverseTransformPoint(point);left=Mathf.Min(left,local.x);bottom=Mathf.Min(bottom,local.y);right=Mathf.Max(right,local.x);top=Mathf.Max(top,local.y);}
  return new BadgeRect(left,bottom,right-left,top-bottom);
 }
 internal void Restore()
 {
  foreach(var pair in positions)
  {
   var rect=pair.Key;var position=pair.Value;
   // Do not undo an unrelated native/mod write that happened since our last application.
   if(rect!=null&&rect.parent==parent&&Mathf.Approximately(rect.anchoredPosition.y,position.Applied.y))rect.anchoredPosition=new Vector2(rect.anchoredPosition.x,position.Original.y);
  }
  positions.Clear();parent=null;
 }
}
