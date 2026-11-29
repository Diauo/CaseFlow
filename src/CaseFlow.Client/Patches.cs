using System;
using System.Reflection;
using System.Threading.Tasks;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using SPT.Reflection.Patching;
using UnityEngine;

namespace CaseFlow;
internal static class Patches
{
 [ThreadStatic] internal static int SplitUi;
 static bool uiCaptureFailed;
 static void MarkUi(OperationResult operation)
 {
  if(uiCaptureFailed)return;
  try{if(operation.Succeeded)Instance?.Origins.MarkPlayer(operation.Value);}
  catch(Exception ex){uiCaptureFailed=true;Instance?.Fail(Loc.T("物品来源捕获发生异常，已停用该捕获路径；原生仓库仍可操作","An exception occurred while capturing the item source; that capture path was disabled. The native stash still works"),ex);}
 }
 internal static void Enable()
 {
  new ScreenShow().Enable();new ScreenClose().Enable();new ContainerMenu().Enable();new SettingsGrids().Enable();
  new UiDrop().Enable();new UiQuickMove().Enable();new TransferQuantity().Enable();new SplitQuantity().Enable();new Submission().Enable();
 }
 sealed class ScreenShow:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(InventoryScreen),"Show",new[]{typeof(InventoryScreen.InventoryScreenController)});
  [PatchPostfix] static void Postfix(InventoryScreen __instance,InventoryScreen.InventoryScreenController controller)
  {try{Instance?.Open(__instance,controller);}catch(Exception ex){Instance?.Fail(Loc.T("仓库界面初始化失败","Failed to initialize the stash UI"),ex);}}
 }
 sealed class ScreenClose:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(InventoryScreen),"Close",Type.EmptyTypes);
  [PatchPrefix] static void Prefix(InventoryScreen __instance)=>Instance?.Close(__instance);
 }
 static Plugin? Instance=>Plugin.Instance;
 sealed class ContainerMenu:ModulePatch
 {
  static Sprite? tagIcon;
  static Sprite? ResolveTagIcon(ContextInteractions<EItemInfoButton> interactions)
  {
   if(tagIcon!=null)return tagIcon;
   if(interactions.TryGetCustomIcon(EItemInfoButton.Tag,out var custom)&&custom!=null)return tagIcon=custom;
   var loaded=Resources.Load<Sprite>("Characteristics/Icons/"+nameof(EItemInfoButton.Tag))??Resources.Load<Sprite>("Characteristics/Icons/icon_info_tag");
   if(loaded!=null)return tagIcon=loaded;
   var menu=ItemUiContext.Instance?._contextMenu?._interactionButtonsContainer?._specifiedButtons?.GetSpecifiedButton(EItemInfoButton.Tag,null!) as ContextMenuButton;
   if(menu!=null&&menu._icon!=null&&menu._icon.sprite!=null)return tagIcon=menu._icon.sprite;
   return null;
  }
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemUiContext),"GetItemContextInteractions",new[]{typeof(ItemContext),typeof(Action)});
  [PatchPostfix] static void Postfix(ItemContext itemContext,ContextInteractions<EItemInfoButton> __result)
  {
   try
   {
    if(__result==null)return;
    var caption=Loc.T("快速堆叠设置","Quick Stack Settings");
    // A fixed per-context key replaces any older callback rather than accumulating it.
    // Either language may have registered the button earlier; clear both.
    __result.RemoveDynamicInteraction("快速堆叠设置");__result.RemoveDynamicInteraction("Quick Stack Settings");__result.RemoveDynamicInteraction("CaseFlow 设置");
    var plugin=Instance;
    if(plugin==null||itemContext.Item is not CompoundItem box||!plugin.ValidCase(box))return;
    // Native Show AND redraw call CreateDynamicContextButton, which also calls BindButton.
    __result._dynamicInteractions[caption]=new DynamicContextInteraction("CaseFlow.Settings",caption,()=>plugin.Edit(box,itemContext),ResolveTagIcon(__result));
   }catch(Exception ex){Instance?.Fail(Loc.T("CaseFlow 右键菜单创建失败","Failed to create the CaseFlow context menu"),ex);}
  }
 }
 sealed class SettingsGrids:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridWindow),nameof(GridWindow.ShowGrids));
  [PatchPrefix] static bool Prefix(GridWindow __instance)=>__instance.GetComponent<CaseSettingsWindow>()==null;
 }
 sealed class UiDrop:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridView),"CanAccept",new[]{typeof(DragItemContext),typeof(ItemContext),typeof(OperationResult).MakeByRefType()});
  [PatchPostfix] static void Postfix(bool __result,OperationResult operation)
  {if(__result)MarkUi(operation);}
 }
 sealed class UiQuickMove:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemUiContext),"QuickFindAppropriatePlace",new[]{typeof(ItemContext),typeof(ItemController),typeof(bool),typeof(bool),typeof(bool)});
  [PatchPostfix] static void Postfix(OperationResult __result)
  {MarkUi(__result);}
 }
 sealed class TransferQuantity:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(TransferResult),"ExecuteWithNewCount",new[]{typeof(int),typeof(bool)});
  [PatchPostfix] static void Postfix(TransferResult __instance,OperationResult<TransferResult> __result)
  {if(__result.Succeeded)Instance?.Origins.Propagate(__instance,__result.Value);}
 }
 sealed class SplitQuantity:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(SplitResult),"ExecuteWithNewCount",new[]{typeof(ItemController),typeof(int)});
  [PatchPrefix] static void Prefix(SplitResult __instance,out bool __state)
  {__state=Instance?.Origins.IsPlayer(__instance)==true;if(__state)SplitUi++;}
  [PatchFinalizer] static Exception? Finalizer(Exception? __exception,bool __state)
  {if(__state)SplitUi--;return __exception;}
 }
 sealed class Submission:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemController),"RunNetworkTransaction",new[]{typeof(IOperationResult),typeof(Callback)});
  [PatchPrefix] static bool Prefix(ItemController __instance,IOperationResult operationResult,ref Callback callback)
  {
   var plugin=Instance;if(plugin==null)return true;
   try
   {
    if(SplitUi>0)plugin.Origins.MarkPlayer(operationResult);
    if(!ReferenceEquals(plugin.Controller,__instance)||plugin.Origins.IsAutomatic(operationResult))return true;
    var learn=plugin.PrepareLearning(operationResult,__instance);
    plugin.Batch.ForeignSubmitted(operationResult);
    var original=callback;int terminal=0;
    callback=result=>{
     try
     {
      if(System.Threading.Interlocked.Exchange(ref terminal,1)==0)plugin.Queue(()=>
      {
       try{if(result!=null&&result.Succeed)learn?.Invoke();else plugin.Trace("Player operation failed; no learning");}
       finally{plugin.Batch.ForeignCompleted(operationResult);}
      });
     }
     catch(Exception ex){plugin.Fail(Loc.T("白名单学习回调失败","Whitelist learning callback failed"),ex);}
     finally{original?.Invoke(result);}
    };
   }catch(Exception ex){plugin.Fail(Loc.T("物品来源识别失败，本次未学习","Failed to identify the item source; nothing was learned this time"),ex);}
   return true;
  }
 }
}
