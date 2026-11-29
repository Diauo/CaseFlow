using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using UnityEngine;
namespace CaseFlow;
public sealed partial class Plugin
{
 readonly HashSet<CaseBadgeView> badgeViews=new HashSet<CaseBadgeView>();
 float nextBadgeRefresh;bool badgeFailed;
 void EnableBadgeUi()
 {
  try{CaseBadgePatches.Enable();}
  catch(Exception ex){DisableBadgeUi(ex);}
 }
 internal void RegisterBadge(CaseBadgeView badge){if(!badgeFailed)badgeViews.Add(badge);}
 internal void UnregisterBadge(CaseBadgeView badge)=>badgeViews.Remove(badge);
 internal void TrackBadge(GridItemView view,ItemController controller)
 {
  if(badgeFailed||view.Item is not CompoundItem)return;
  // Init may precede InventoryScreen.Show postfix: gate visibility later, not capture.
  var badge=view.GetComponent<CaseBadgeView>();if(badge==null)badge=view.gameObject.AddComponent<CaseBadgeView>();
  badge.Bind(this,view,controller);
 }
 void UpdateBadgeUi()
 {
  if(badgeFailed||Time.unscaledTime<nextBadgeRefresh)return;
  nextBadgeRefresh=Time.unscaledTime+.15f;
  try
  {
   foreach(var badge in badgeViews.ToArray())
   {
    if(badge==null){badgeViews.Remove(badge!);continue;} // Unity fake-null still has its instance key.
    badge.RefreshBadge();
   }
  }
  catch(Exception ex){DisableBadgeUi(ex);}
 }
 void HideBadgeUi()
 {
  foreach(var badge in badgeViews.ToArray())if(badge!=null)
   try{badge.Hide();}catch(Exception ex){Logger.LogWarning("Badge hide: "+ex);}
 }
 internal void DisableBadgeUi(Exception error)
 {
  if(badgeFailed)return;badgeFailed=true;
  HideBadgeUi();Logger.LogWarning("容器标识已暂停；快速堆叠和原生库存仍可使用。 "+error);
 }
 void DisposeBadgeUi()
 {
  foreach(var badge in badgeViews.ToArray())if(badge!=null)
   try{badge.Detach();}catch(Exception ex){Logger.LogWarning("Badge detach: "+ex);}
  badgeViews.Clear();
 }
}
