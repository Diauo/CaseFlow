using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
namespace CaseFlow;
internal static class CaseBadgePatches
{
 internal static void Enable(){new Initialized().Enable();new Rebinding().Enable();new Retiring().Enable();}
 static void Detach(ItemView instance)
 {
  var view=Il2CppCompat.TryCast<GridItemView>(instance);
  if(view==null)return;
  try{var badge=view.GetComponent<CaseBadgeView>();if(badge!=null)badge.Detach();}
  catch(Exception ex){Plugin.Instance?.DisableBadgeUi(ex);}
 }
 sealed class Initialized:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemView),nameof(ItemView.Init));
  [PatchPostfix] static void Postfix(ItemView __instance)
  {
   var view=Il2CppCompat.TryCast<GridItemView>(__instance);
   if(view==null)return;
   var plugin=Plugin.Instance;if(plugin==null)return;
   try{var controller=view.ItemController;if(controller!=null)plugin.TrackBadge(view,controller);}
   catch(Exception ex){plugin.DisableBadgeUi(ex);}
  }
 }
 sealed class Rebinding:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemView),nameof(ItemView.NewItemView));
  [PatchPrefix] static void Prefix(ItemView __instance)=>Detach(__instance);
 }
 sealed class Retiring:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemView),nameof(ItemView.Kill));
  [PatchPrefix] static void Prefix(ItemView __instance)=>Detach(__instance);
 }
}
