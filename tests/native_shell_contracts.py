#!/usr/bin/env python3
"""Source guardrails for the real GridWindow host; NOT Unity runtime tests."""
from pathlib import Path
import re,subprocess
from stack_kernel_contracts import kernel_unchanged
from _freeze import normalize, frozen_ok
root=Path(__file__).resolve().parents[1]
client=root/'src/CaseFlow.Client'
window=(client/'CaseSettingsWindow.cs').read_text();ui=(client/'UserInterface.cs').read_text();patch=(client/'Patches.cs').read_text();plugin=(client/'Plugin.cs').read_text()
source='\n'.join(p.read_text() for p in client.glob('*.cs'))
def check(ok,name):
    assert ok,name
    print('PASS: '+name)
check(re.search(r'Instantiate(?:<GridWindow>)?\([^;\n]*_gridWindowTemplate',source) is not None,'shell is an actual clone of the game GridWindow template')
check('CaseSettingsWindow : MonoBehaviour' in window and '_windowTransform=root' not in window and '_captionPanel=header' not in window,'settings component no longer draws or replaces native window chrome')
check('EPriorityWindowMode.Disabled' in window and 'RegisterWindow' in window,'owned host is independently registered with native priority targeting disabled')
check('ItemContext itemContext' in window+ui and 'plugin.Edit(box,itemContext)' in patch,'right-click forwards the current native item context to the host')
check('typeof(GridWindow)' in patch and 'ShowGrids' in patch and re.search(r'GetComponent<CaseSettingsWindow>\(\)\s*==\s*null',patch) is not None,'grid suppression is instance-marker scoped, never container-template scoped')
check('SetSiblingIndex' in window and 'LayoutElement' in window and '"_containedGrids"' in source,'custom content uses the native body slot with explicit layout constraints')
check('_sortPanel' in window and '_searchableView' in window and 'SetActive(false)' in window,'owned settings host hides native item manipulation controls')
check('host._searchableView.gameObject.SetActive(false)' not in window,'search component shares the host GameObject: hiding it must not deactivate the window')
check(all('search.'+field+'.gameObject.SetActive(false)' in window for field in ['_searchButton','_unsearchedPanel','_searchTimer']) and 'search._unsearchedButtonLoader.SetActive(false)' in window,'only native search child widgets are hidden, including loader and optional timer')
check('OpenWindow(' not in window+ui,'settings do not enter native item-window deduplication')
frozen=['src/Shared','src/CaseFlow.Server']
frozen_ok(root,'caseflow-test4-player-accepted',frozen,'accepted transaction kernel, matching, persistence and server sources remain unchanged beyond localization/version metadata',check)
k=kernel_unchanged(root,'caseflow-test4-player-accepted')
check(k,'accepted transaction kernel still matches its baseline') if k is not None else print('SKIP: accepted transaction kernel (baseline commit not in this checkout)')
if k is None:print('SKIP: accepted provenance and native submission hooks (baseline commit not in this checkout)')
else:
    old=subprocess.check_output(['git','show','caseflow-test4-player-accepted:src/CaseFlow.Client/Patches.cs'],cwd=root,text=True)
    check(normalize(old.split('sealed class UiDrop:ModulePatch',1)[1])==normalize(patch.split('sealed class UiDrop:ModulePatch',1)[1]),'accepted provenance and native submission hooks are unchanged beyond localization')
check('NativeUiCleanupWarning' in window and 'NativeUiCleanupWarning' in ui and 'Logger.LogWarning' in ui,'native host cleanup failures remain visible in logs with debug disabled')
cleanup=window.split(' void CleanupPartialShow()',1)[1].split(' void TryCleanup(',1)[0]
check(cleanup.index('NativeOwner(host)=null!')>cleanup.index('"generated grids"') and cleanup.index('partial.OnClose-=host.Close')<cleanup.index('NativeUi.GetValue(host)'), 'partial cleanup retains owner through UI/context disposal and detaches native close first')
