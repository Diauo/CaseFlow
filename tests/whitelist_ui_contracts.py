#!/usr/bin/env python3
"""Whitelist UI source guardrails; these do not execute Unity."""
from pathlib import Path
import subprocess,re
from stack_kernel_contracts import kernel_unchanged
from _freeze import frozen_ok
r=Path(__file__).resolve().parents[1];c=r/'src/CaseFlow.Client'
w=(c/'CaseSettingsWindow.cs').read_text();s=(c/'WhitelistPanelState.cs').read_text()
def check(value,name):
 assert value,name
 print('PASS: '+name)
body=w.split(' void BuildBody()',1)[1].split(' RectTransform Stack(',1)[0]
check('kit.Scroll(root' not in body and 'kit.Scroll(whitelistArea,out whitelistScroll)' in body and 'NativeUiKit.Fill((RectTransform)whitelistScroll.transform)' in body,'only the whitelist scrolls, with its viewport filling the assigned list area')
check('new WhitelistPanelState()' in w and 'panel.ToggleExpanded()' in w and 'whitelistArea.gameObject.SetActive(panel.Expanded)' in w,'each window folds its own list without editing a rule')
check('白名单 (' in w and 'foldButton.SetRawText' in w,'fold header retains current whitelist count')
check('size.minHeight=0' in body and 'size.flexibleHeight=1' in body,'whitelist viewport yields height to exception controls instead of expanding the window')
request=w.split(' void RequestClearWhitelist()',1)[1].split(' void CloseClearConfirmation()',1)[0]
check('ShowMessageWindow' in request and 'forceShow:true' in request and 'panel.BeginClear' in request and 'panel.TryConfirmClear' in request,'clear uses the native confirmation dialog and a consumed whitelist snapshot')
check('BindingEpoch!=owner.UiEpoch' in request and 'owner.CurrentUiCase(Box)' in request and 'owner.UiEditable' in request and 'owner.CaseIdentityConflict(Box)' in request,'confirmation revalidates session, exact case object and read-only guards before mutation')
check('owner.ChangeCase(Box,r=>r.whitelist.templateIds.Clear())' in request and '清空白名单不会移除箱内物品' in request,'confirmed clear changes only seeds through the existing guarded edit path')
check('CloseClearConfirmation();' in w.split(' void NativeClosed()',1)[1] and 'panel.CancelPendingClear()' in w and 'dialog.Decline()' in w,'closing the bound window invalidates and closes only its own pending confirmation')
check('clearButton.Interactable=editable&&' in w and 'foldButton.Interactable=true' in w,'empty or read-only rules cannot clear; folding remains a safe read-only view action')
check(request.index('kit.Context.MessageWindowActive')<request.index('panel.BeginClear') and 'kit.Context.ScrolledMessageWindowActive' in request,'opening clear cannot decline an unrelated active native dialog')
check('名单或状态已变化，请重新确认。' in request,'stale confirmation rejection gives visible feedback')
for begin,end in [('void NativeClosed()','internal void Retire()'),('internal void Retire()','void CloseNative()'),('void OnDestroy()',None)]:
 block=w.split(begin,1)[1]
 if end:block=block.split(end,1)[0]
 check('CloseClearConfirmation();' in block,'owned pending confirmation is invalidated on '+begin)
refresh=w.split(' internal void Refresh()',1)[1].split(' void NativeClosed()',1)[0]
check(refresh.index('foldButton.Interactable=true')>refresh.index('foreach(var button') and 'if(layoutDirty)LayoutRebuilder' in refresh,'read-only fold override follows the button gate and layout rebuilds only on change')
ui=(c/'UserInterface.cs').read_text();kit=(c/'NativeUiKit.cs').read_text()
def metric(pattern,text):
 match=re.search(pattern,text)
 assert match is not None,'layout source metric missing: '+pattern
 return float(match.group(1))
note=metric(r'kit.Note\(form,.*?,(\d+)\)',body)
conflict=metric(r'kit.Note\(parent,Loc\.T\(\$?"服务端规则已更新.*?,(\d+),NativeUiKit.Accent',ui)
row=metric(r'Row\(parent,(\d+),"Action"',kit)
# 3 toggles + explanation + header + five gaps; all heights come from production snippets.
toggle=metric(r'Row\(parent,(\d+),"Toggle"',kit);header=metric(r'kit.Row\(form,(\d+),"WhitelistHeader"',body)
viewport_height=630-72-48-(3*toggle+note+header+5*5)-(conflict+3*row+3*5)-5
check(viewport_height>=110,f'conflict-state static height budget retains two whitelist rows ({viewport_height:g}px); not Unity execution')
check('CaseFlow 编辑' not in ui,'player recovery copy uses the functional Chinese name, not the project brand')
frozen=['src/Shared','src/CaseFlow.Server']
frozen_ok(r,'caseflow-test6-player-accepted',frozen,'accepted transaction kernel, schema and server remain unchanged; toolkit/hook edits must stay localization-only',check)
kernel_unchanged(r,'caseflow-test6-player-accepted') is not False or skip('accepted transaction kernel still matches its baseline (baseline commit not in this checkout)')
