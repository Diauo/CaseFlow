#!/usr/bin/env python3
"""New entry/source adapter boundaries, not Unity execution."""
from pathlib import Path
import re,subprocess
from stack_kernel_contracts import kernel_unchanged
from _freeze import frozen_ok
r=Path(__file__).resolve().parents[1];c=r/'src/CaseFlow.Client'
s=(c/'StackSources.cs').read_text();q=(c/'QuickStack.cs').read_text();u=(c/'StackEntryUi.cs').read_text();p=(c/'StackEntryPatches.cs').read_text();status=(c/'StackStatus.cs').read_text();ui=(c/'UserInterface.cs').read_text();plugin=(c/'Plugin.cs').read_text()
def check(ok,name):
 assert ok,name
 print('PASS: '+name)
kernel_unchanged(r,'bd3f890') is not False or skip('native prepare/submit/await/terminal verification kernel is unchanged from accepted test10 (baseline commit not in this checkout)')
check('new[]{EquipmentSlot.Backpack,EquipmentSlot.TacticalVest,EquipmentSlot.Pockets}' in s and 'AllSlots' not in s and 'GetAllItems' not in s,'body origins are exactly three explicitly named equipped containers, without recursion')
check('StackProof.Eligible(unload,item.QuestItem,item is Weapon' in s and 'foreach(var grid in parent.Grids)foreach(var item in grid.Items.ToArray())' in s,'source capture filters weapons, quests and nested grid containers at the direct layer')
check('ReferenceEquals(controller.Inventory.Equipment.GetSlot(slotName.Value),slot)' in s and 'ReferenceEquals(slot.ContainedItem,Parent)' in s,'a replaced equipped slot or parent reference retires body origin authority')
check('StackProof.SameOrigin(Parent,Grid.ParentItem,Grid,Item.CurrentAddress?.Container' in s and 'ReferenceEquals(x,Item)' in s,'source membership is exact original Grid and item reference, never just a parent ID')
check('parents.All(x=>x.ParentCurrent(controller))' in q and 'ReferenceEquals(controller.Inventory.Stash,stash)' in q,'every submission and confirmation retain captured stash and source-parent authority')
check('bool present=lease.Present();' in q and 'StackProof.ObservedUnits(before,present?source.StackObjectsCount:0,present)' in q,'partial body transfer observes the original grid; a normal full exit is not a parent lease failure')
check(q.index('if(observed!=expected)')<q.index('units+=expected;moved.Add(source.Id)') and 'PublishStackResult(session,controller,moved.Count,units' in q,'only verified source entries enter player count; ammunition units remain separate')
check('Batch.TryBegin()' in q and 'Batch.End();' in q and 'Batch.Pending!=null' in status and 'Batch.ForeignPendingCount>0' in status,'all entries share unchanged pending/foreign safety gates and distinguish busy reasons')
check('nameof(GridSortPanel.Show)' in p and all(x not in p for x in ['nameof(GridSortPanel.Sort)','SortAsync','ButtonClickHandler']),'new entry patches only capture native presentation, never intercept or chain sorting')
check('staging.gameObject.SetActive(false)' in u and u.index('DestroyImmediate(native)')<u.index('button.onClick=new Button.ButtonClickedEvent()')<u.index('clone.SetActive(true)'),'owned sort clone loses sorting controller and every old click binding before activation')
check('new Color32(231,201,97,255)' in u and 'icon.color=' in u and 'original.anchoredPosition+Vector2.up' in u and 'layout.ignoreLayout=true' in u,'native chrome/sprite swap is reused with owned gold icon above native sort, without layout participation')
check('ReferenceEquals(item,controller.Inventory.Stash)' in u and 'if(anchor!=null)anchor.Release();return;' in u and 'if(inRaid)' in p,'foreign/raid rebinding retires old button state rather than retaining a stale warehouse action')
check('if(current()&&!action.SuppressClick)StartStack(unload)' in u and 'StackBindingCurrent' in u and 'ReferenceEquals(controller.Inventory.Equipment,equipment)' in u,'both buttons revalidate actual screen/controller/stash and body equipment on click')
check('CaseFlow.QuickStack",Screen!' not in ui and 'stackButton=uiKit.Button' not in ui and 'RefreshStackEntries();' in ui and 'StartStack(false)' in plugin,'legacy floating action panel is gone while the shortcut and new entries remain')
check('if(Running){Batch.Interrupt();' in status and 'if(session!=epoch||!ReferenceEquals(controller,Controller)||!InStash)return;' in status,'busy entry clicks stop after the current operation; stale-session results do not overwrite another session')
check(all(x not in u+s+p for x in ['FindObjectsOfType','FindObjectOfType','Resources.FindObjectsOfTypeAll','parentId=','RunNetworkTransaction']), 'new native adapters do not scan the scene, mutate item parent data or create a second transaction backend')
frozen=['src/Shared','src/CaseFlow.Server','src/CaseFlow.Client/FoldTextProbe.cs','src/CaseFlow.Client/CaseBadgeView.cs','src/CaseFlow.Client/CaseBadgeModel.cs','src/CaseFlow.Client/CaseBadgePatches.cs','src/CaseFlow.Client/CaseBadgeUi.cs']
frozen_ok(r,'bd3f890',frozen,'schema/storage/provenance/settings/badges/probe are unchanged from accepted test10 beyond localization',check)
