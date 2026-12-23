using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;
namespace CaseFlow;
public sealed partial class Plugin
{
 readonly HashSet<CaseBadgeView> badgeViews=new HashSet<CaseBadgeView>();
 float nextBadgeRefresh;bool badgeFailed;
 [HideFromIl2Cpp] void EnableBadgeUi()
 {
  try{CaseBadgePatches.Enable();}
  catch(Exception ex){DisableBadgeUi(ex);}
 }
 [HideFromIl2Cpp] internal void RegisterBadge(CaseBadgeView badge){if(!badgeFailed)badgeViews.Add(badge);}
 [HideFromIl2Cpp] internal void UnregisterBadge(CaseBadgeView badge)=>badgeViews.Remove(badge);
 [HideFromIl2Cpp] internal void TrackBadge(GridItemView view,ItemController controller)
 {
  if(badgeFailed||Il2CppCompat.TryCast<CompoundItem>(view.Item)==null)return;
  // Init may precede InventoryScreen.Show postfix: gate visibility later, not capture.
  var badge=view.GetComponent<CaseBadgeView>();if(badge==null)badge=view.gameObject.AddComponent<CaseBadgeView>();
  badge.Bind(this,view,controller);
 }
 [HideFromIl2Cpp] void UpdateBadgeUi()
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
 [HideFromIl2Cpp] void HideBadgeUi()
 {
  foreach(var badge in badgeViews.ToArray())if(badge!=null)
   try{badge.Hide();}catch(Exception ex){Logger.LogWarning("Badge hide: "+ex);}
 }
 [HideFromIl2Cpp] internal void DisableBadgeUi(Exception error)
 {
  if(badgeFailed)return;badgeFailed=true;
  HideBadgeUi();Logger.LogWarning("容器标识已暂停；快速堆叠和原生库存仍可使用。 "+error);
 }
 [HideFromIl2Cpp] void DisposeBadgeUi()
 {
  foreach(var badge in badgeViews.ToArray())if(badge!=null)
   try{badge.Detach();}catch(Exception ex){Logger.LogWarning("Badge detach: "+ex);}
  badgeViews.Clear();
 }
}
