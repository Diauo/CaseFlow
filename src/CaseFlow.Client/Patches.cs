using System;
using System.Collections.Generic;
using System.Reflection;
using Comfort.Common;
using Diz.LanguageExtensions;
using EFT.InventoryLogic;
using EFT.InventoryLogic.Operations;
using EFT.UI;
using EFT.UI.DragAndDrop;
using HarmonyLib;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CaseFlow;
internal static class Patches
{
 [ThreadStatic] internal static int SplitUi;
 [ThreadStatic] internal static int TransferUi;
 static bool uiCaptureFailed;
 static readonly Dictionary<IntPtr,Action> pendingLearns=new Dictionary<IntPtr,Action>();
 static void MarkUi(OperationResult? operation)
 {
  if(uiCaptureFailed||operation==null)return;
  try{if(operation.Succeeded)Instance?.MarkPlayerOrigin(operation.Value);}
  catch(Exception ex){uiCaptureFailed=true;Instance?.Fail(Loc.T("物品来源捕获发生异常，已停用该捕获路径；原生仓库仍可操作","An exception occurred while capturing the item source; that capture path was disabled. The native stash still works"),ex);}
 }
 static void RememberLearn(AbstractOperation op,Action learn)
 {
  if(op.Pointer==IntPtr.Zero)return;
  if(pendingLearns.Count>=64)pendingLearns.Clear();
  pendingLearns[op.Pointer]=learn;
 }
 static Action? TakeLearn(AbstractOperation op)
 {
  if(op.Pointer==IntPtr.Zero)return null;
  if(!pendingLearns.TryGetValue(op.Pointer,out var learn))return null;
  pendingLearns.Remove(op.Pointer);
  return learn;
 }
 internal static void ClearPendingLearns()=>pendingLearns.Clear();
 internal static void Enable()
 {
  new ScreenShow().Enable();new ScreenClose().Enable();new ContainerMenu().Enable();
  new QuickToggleClick().Enable();new QuickToggleDragGuard().Enable();
  new SettingsGrids().Enable();new SettingsGridsExplicit().Enable();
  new UiDrop().Enable();new UiDropSubmit().Enable();new UiQuickMove().Enable();
  new GridTransferQuantity().Enable();new SlotTransferQuantity().Enable();new SplitQuantity().Enable();
  new ConvertOperation().Enable();new Submission().Enable();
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
  [PatchPrefix] static void Prefix(InventoryScreen __instance){ClearPendingLearns();Instance?.Close(__instance);}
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
   var boxed=Il2CppConversions.BoxIl2Cpp(EItemInfoButton.Tag).TryCast<Il2CppSystem.Enum>();
   var menu=boxed!=null?Il2CppCompat.TryCast<ContextMenuButton>(ItemUiContext.Instance?._contextMenu?._interactionButtonsContainer?._specifiedButtons?.GetSpecifiedButton(boxed,null!)):null;
   if(menu!=null&&menu._icon!=null&&menu._icon.sprite!=null)return tagIcon=menu._icon.sprite;
   return null;
  }
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemUiContext),"GetItemContextInteractions",new[]{typeof(ItemContext)});
  [PatchPostfix] static void Postfix(ItemContext itemContext,ContextInteractions<EItemInfoButton> __result)
  {
   try
   {
    if(__result==null)return;
    // Clear all CaseFlow menu keys across both languages and both states before adding.
    __result.RemoveDynamicInteraction("快速堆叠设置");__result.RemoveDynamicInteraction("Quick Stack Settings");__result.RemoveDynamicInteraction("CaseFlow 设置");
    __result.RemoveDynamicInteraction("启用快速堆叠");__result.RemoveDynamicInteraction("Enable Quick Stack");
    var plugin=Instance;
    var box=Il2CppCompat.TryCast<CompoundItem>(itemContext?.Item);
    if(plugin==null||box==null||!plugin.ValidCase(box))return;
    bool quickEnable=!plugin.HasPendingException&&!plugin.CaseIdentityConflict(box)&&plugin.Rule(box)?.enabled!=true;
    var caption=quickEnable?Loc.T("启用快速堆叠","Enable Quick Stack"):Loc.T("快速堆叠设置","Quick Stack Settings");
    var id=quickEnable?"CaseFlow.QuickEnable":"CaseFlow.Settings";
    Il2CppSystem.Action action=quickEnable?(Il2CppSystem.Action)(()=>plugin.QuickToggleCase(box,true)):(Il2CppSystem.Action)(()=>plugin.Edit(box,itemContext!));
    // Native Show AND redraw call CreateDynamicContextButton, which also calls BindButton.
    __result._dynamicInteractions[caption]=new DynamicContextInteraction(id,caption,action,ResolveTagIcon(__result),null,null);
   }catch(Exception ex){Instance?.Fail(Loc.T("CaseFlow 右键菜单创建失败","Failed to create the CaseFlow context menu"),ex);}
  }
 }
 sealed class QuickToggleClick:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridItemView),nameof(GridItemView.OnClick),new[]{typeof(PointerEventData.InputButton),typeof(Vector2),typeof(bool)});
  [PatchPrefix] static bool Prefix(GridItemView __instance,PointerEventData.InputButton button)
  {
   if(button!=PointerEventData.InputButton.Left)return true;
   var plugin=Instance;if(plugin==null||!plugin.InStash||!plugin.IsQuickToggleHeld())return true;
   var box=Il2CppCompat.TryCast<CompoundItem>(__instance?.Item);
   if(box==null||!plugin.ValidCase(box))return true;
   try{plugin.QuickToggleCase(box);}
   catch(Exception ex){plugin.Fail(Loc.T("容器快速切换失败","Failed to quick-toggle case"),ex);}
   return false;
  }
 }
 sealed class QuickToggleDragGuard:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemView),nameof(ItemView.OnBeginDrag),new[]{typeof(PointerEventData)});
  [PatchPrefix] static bool Prefix(ItemView __instance,PointerEventData eventData)
  {
   if(eventData==null||eventData.button!=PointerEventData.InputButton.Left)return true;
   var plugin=Instance;if(plugin==null||!plugin.InStash||!plugin.IsQuickToggleHeld())return true;
   var box=Il2CppCompat.TryCast<CompoundItem>(__instance?.Item);
   return box==null||!plugin.ValidCase(box);
  }
 }
 // GridWindow.ShowGrids is inlined in IL2CPP; intercept ContainedGridsView.Show instead.
 sealed class SettingsGrids:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ContainedGridsView),nameof(ContainedGridsView.Show),new[]{typeof(CompoundItem),typeof(ItemContext),typeof(ItemController),typeof(FilterPanel),typeof(ItemUiContext),typeof(bool)});
  [PatchPrefix] static bool Prefix(ContainedGridsView __instance)=>__instance.GetComponentInParent<CaseSettingsWindow>()==null;
 }
 sealed class SettingsGridsExplicit:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ContainedGridsView),nameof(ContainedGridsView.Show),new[]{typeof(CompoundItem),typeof(ItemContext),typeof(Il2CppReferenceArray<GridView>),typeof(Il2CppReferenceArray<SlotView>),typeof(ItemController),typeof(FilterPanel),typeof(ItemUiContext),typeof(bool)});
  [PatchPrefix] static bool Prefix(ContainedGridsView __instance)=>__instance.GetComponentInParent<CaseSettingsWindow>()==null;
 }
 sealed class UiDrop:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridView),"CanAccept",new[]{typeof(DragItemContext),typeof(ItemContext),typeof(OperationResult).MakeByRefType()});
  [PatchPostfix] static void Postfix(bool __result,ref OperationResult operation)
  {if(__result)MarkUi(operation);}
 }
 // GridView.Method_Private_Task_IOperationResult_0 submits player drag-and-drop operations
 // (and inlines ItemController.RunNetworkTransaction in IL2CPP).
 sealed class UiDropSubmit:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridView),"Method_Private_Task_IOperationResult_0",new[]{typeof(IOperationResult)});
  [PatchPrefix] static void Prefix(IOperationResult operationResult)
  {
   var plugin=Instance;
   if(plugin!=null&&operationResult!=null&&!plugin.IsAutomaticOrigin(operationResult))plugin.MarkPlayerOrigin(operationResult);
  }
 }
 sealed class UiQuickMove:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(ItemUiContext),"QuickFindAppropriatePlace",new[]{typeof(ItemContext),typeof(ItemController),typeof(bool),typeof(bool),typeof(bool)});
  [PatchPostfix] static void Postfix(OperationResult __result)
  {MarkUi(__result);}
 }
 // TransferResult.ExecuteWithNewCount is inlined into GridView/SlotView quantity callbacks in IL2CPP.
 sealed class GridTransferQuantity:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(GridView.__c__DisplayClass63_0),"_AcceptOnce_b__3",new[]{typeof(int)});
  [PatchPrefix] static void Prefix(GridView.__c__DisplayClass63_0 __instance,out bool __state)
  {__state=__instance!=null&&Instance?.IsPlayerOrigin(__instance._transferResult_5__3)==true;if(__state)TransferUi++;}
  [PatchFinalizer] static Exception? Finalizer(Exception? __exception,bool __state)
  {if(__state)TransferUi--;return __exception;}
 }
 sealed class SlotTransferQuantity:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(SlotView.__c__DisplayClass73_0),"_AcceptItem_b__2",new[]{typeof(int)});
  [PatchPrefix] static void Prefix(SlotView.__c__DisplayClass73_0 __instance,out bool __state)
  {__state=__instance!=null&&Instance?.IsPlayerOrigin(__instance._transferResult_5__3)==true;if(__state)TransferUi++;}
  [PatchFinalizer] static Exception? Finalizer(Exception? __exception,bool __state)
  {if(__state)TransferUi--;return __exception;}
 }
 sealed class SplitQuantity:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(SplitResult),"ExecuteWithNewCount",new[]{typeof(ItemController),typeof(int)});
  [PatchPrefix] static void Prefix(SplitResult __instance,out bool __state)
  {__state=Instance?.IsPlayerOrigin(__instance)==true;if(__state)SplitUi++;}
  [PatchFinalizer] static Exception? Finalizer(Exception? __exception,bool __state)
  {if(__state)SplitUi--;return __exception;}
 }
 // Virtual override on BackEndInventoryController: never inlined by IL2CPP.
 // Propagates operation origin from IOperationResult to AbstractOperation and prepares learning.
 sealed class ConvertOperation:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(BackEndInventoryController),nameof(BackEndInventoryController.ConvertOperationResultToOperation),new[]{typeof(IOperationResult)});
  [PatchPostfix] static void Postfix(BackEndInventoryController __instance,IOperationResult operationResult,AbstractOperation __result)
  {
   var plugin=Instance;if(plugin==null||operationResult==null||__result==null)return;
   try
   {
    if(SplitUi>0||TransferUi>0)plugin.MarkPlayerOrigin(operationResult);
    if(!Il2CppCompat.Same(plugin.Controller,__instance))return;
    if(plugin.IsAutomaticOrigin(operationResult)){plugin.MarkAutomaticOrigin(__result);return;}
    if(!plugin.IsPlayerOrigin(operationResult))return;
    plugin.MarkPlayerOrigin(__result);
    var learn=plugin.PrepareLearning(operationResult,__instance);
    if(learn!=null)RememberLearn(__result,learn);
   }catch(Exception ex){plugin.Fail(Loc.T("物品来源识别失败，本次未学习","Failed to identify the item source; nothing was learned this time"),ex);}
  }
 }
 // Virtual override on BackEndInventoryController: covers both direct and inlined RunNetworkTransaction callers.
 sealed class Submission:ModulePatch
 {
  protected override MethodBase GetTargetMethod()=>AccessTools.Method(typeof(BackEndInventoryController),nameof(BackEndInventoryController.Execute),new[]{typeof(AbstractOperation),typeof(Callback)});
  [PatchPrefix] static bool Prefix(BackEndInventoryController __instance,AbstractOperation operation,ref Callback networkCallback)
  {
   var plugin=Instance;if(plugin==null||operation==null)return true;
   try
   {
    if(!Il2CppCompat.Same(plugin.Controller,__instance)||plugin.IsAutomaticOrigin(operation))return true;
    var learn=TakeLearn(operation);
    plugin.Batch.ForeignSubmitted(operation);
    var original=networkCallback;int terminal=0;
    networkCallback=(Callback)new Action<IResult>(result=>{
     try
     {
      if(System.Threading.Interlocked.Exchange(ref terminal,1)==0)plugin.Queue(()=>
      {
       try{if(result!=null&&result.Succeed)learn?.Invoke();else plugin.Trace("Player operation failed; no learning");}
       finally{plugin.Batch.ForeignCompleted(operation);}
      });
     }
     catch(Exception ex){plugin.Fail(Loc.T("白名单学习回调失败","Whitelist learning callback failed"),ex);}
     finally{original?.Invoke(result);}
    });
   }catch(Exception ex){plugin.Fail(Loc.T("物品来源识别失败，本次未学习","Failed to identify the item source; nothing was learned this time"),ex);}
   return true;
  }
 }
}
