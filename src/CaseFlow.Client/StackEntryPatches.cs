using System;
using System.Reflection;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPTushonka.Reflection.Patching;
namespace CaseFlow;
internal static class StackEntryPatches
{
 internal static void Enable(){new SortShown().Enable();new BodyShown().Enable();new BodyClosed().Enable();}
 sealed class SortShown:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridSortPanel),nameof(GridSortPanel.Show));
  [PatchPostfix] static void Postfix(GridSortPanel __instance,InventoryController controller,CompoundItem item)
  {try{Plugin.Instance?.TrackStackSort(__instance,controller,item);}catch(Exception ex){Plugin.Instance?.StackEntryError(ex);}}
 }
 sealed class BodyShown:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ContainersPanel),nameof(ContainersPanel.Show));
  [PatchPostfix] static void Postfix(ContainersPanel __instance,InventoryEquipment equipment,InventoryController inventoryController,bool inRaid)
  {if(inRaid){var old=__instance.GetComponent<StackBodyAnchor>();if(old!=null)old.Release();return;}try{Plugin.Instance?.TrackStackBody(__instance,inventoryController,equipment);}catch(Exception ex){Plugin.Instance?.StackEntryError(ex);}}
 }
 sealed class BodyClosed:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ContainersPanel),nameof(ContainersPanel.Close));
  [PatchPrefix] static void Prefix(ContainersPanel __instance)
  {var binding=__instance.GetComponent<StackBodyAnchor>();if(binding!=null)binding.Release();}
 }
}
