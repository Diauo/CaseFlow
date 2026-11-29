using System;
using System.Collections.Generic;
using System.Linq;
using EFT.InventoryLogic;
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
   ?ReferenceEquals(controller.Inventory.Stash,Parent)
   :slotName.HasValue&&ReferenceEquals(controller.Inventory.Equipment.GetSlot(slotName.Value),slot)&&ReferenceEquals(slot.ContainedItem,Parent);
  internal bool Present()=>Grid.Items.Any(x=>ReferenceEquals(x,Item))&&StackProof.SameOrigin(Parent,Grid.ParentItem,Grid,Item.CurrentAddress?.Container,true);
 }
 static SourceLease[] CaptureSources(InventoryController controller,bool unload)
 {
  var result=new List<SourceLease>();var seen=new HashSet<string>(StringComparer.Ordinal);
  void Capture(CompoundItem parent,Slot? slot,EquipmentSlot? slotName)
  {
   if(parent.QuestItem||parent.Grids==null)return;
   foreach(var grid in parent.Grids)foreach(var item in grid.Items.ToArray())
   {
    if(!StackProof.Eligible(unload,item.QuestItem,item is Weapon,item is CompoundItem nested&&nested.Grids?.Length>0)||!seen.Add(item.Id))continue;
    if(!ReferenceEquals(item.CurrentAddress?.Container,grid)||!ReferenceEquals(grid.ParentItem,parent))continue;
    result.Add(new SourceLease(item,grid,parent,slot,slotName));
   }
  }
  if(!unload)Capture(controller.Inventory.Stash,null,null);
  else foreach(var name in new[]{EquipmentSlot.Backpack,EquipmentSlot.TacticalVest,EquipmentSlot.Pockets})
  {
   var slot=controller.Inventory.Equipment.GetSlot(name);
   if(slot?.ContainedItem is CompoundItem parent)Capture(parent,slot,name);
  }
  return result.OrderBy(x=>x.Item.Id,StringComparer.Ordinal).ToArray();
 }
}
