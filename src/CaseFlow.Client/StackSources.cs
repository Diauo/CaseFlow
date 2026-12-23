using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
using Il2CppInterop.Runtime.Attributes;
namespace CaseFlow;
public sealed partial class Plugin
{
 // An origin is an exact original Grid and, for body sources, an exact equipped slot.
 sealed class SourceLease
 {
  internal readonly Item Item;internal readonly Grid Grid;internal readonly CompoundItem Parent;
  readonly Slot? slot;readonly EquipmentSlot? slotName;
  internal SourceLease(Item item,Grid grid,CompoundItem parent,Slot? slot,EquipmentSlot? slotName)
  {Item=item;Grid=grid;Parent=parent;this.slot=slot;this.slotName=slotName;}
  internal bool ParentCurrent(InventoryController controller)=>slot==null
   ?Il2CppCompat.Same(controller.Inventory.Stash,Parent)
   :slotName.HasValue&&Il2CppCompat.Same(controller.Inventory.Equipment.GetSlot(slotName.Value),slot)&&Il2CppCompat.Same(slot.ContainedItem,Parent);
  internal bool Present()=>Il2CppCompat.Enumerate(Grid.Items).Any(x=>Il2CppCompat.Same(x,Item))&&Il2CppCompat.Same(Parent,Grid.ParentItem)&&Il2CppCompat.Same(Grid,Item.CurrentAddress?.Container);
 }
 [HideFromIl2Cpp] static SourceLease[] CaptureSources(InventoryController controller,bool unload)
 {
  var result=new List<SourceLease>();var seen=new HashSet<string>(StringComparer.Ordinal);
  void Capture(CompoundItem parent,Slot? slot,EquipmentSlot? slotName)
  {
   if(parent.QuestItem||parent.Grids==null)return;
   foreach(var grid in parent.Grids)
   {
    if(grid==null)continue;
    foreach(var item in Il2CppCompat.Enumerate(grid.Items))
    {
     if(item==null)continue;
     var nested=Il2CppCompat.TryCast<CompoundItem>(item);
     if(!StackProof.Eligible(unload,item.QuestItem,Il2CppCompat.TryCast<Weapon>(item)!=null,nested!=null&&nested.Grids?.Length>0)||!seen.Add(item.Id))continue;
     if(!Il2CppCompat.Same(item.CurrentAddress?.Container,grid)||!Il2CppCompat.Same(grid.ParentItem,parent))continue;
     result.Add(new SourceLease(item,grid,parent,slot,slotName));
    }
   }
  }
  if(!unload)Capture(controller.Inventory.Stash,null,null);
  else foreach(var name in new[]{EquipmentSlot.Backpack,EquipmentSlot.TacticalVest,EquipmentSlot.Pockets})
  {
   var slot=controller.Inventory.Equipment.GetSlot(name);
   var parent=Il2CppCompat.TryCast<CompoundItem>(slot?.ContainedItem);
   if(parent!=null)Capture(parent,slot,name);
  }
  return result.OrderBy(x=>x.Item.Id,StringComparer.Ordinal).ToArray();
 }
}
