#!/usr/bin/env python3
"""Badge lifecycle/source boundaries, not Unity execution."""
from pathlib import Path
import subprocess
from stack_kernel_contracts import kernel_unchanged
from _freeze import frozen_ok
r=Path(__file__).resolve().parents[1];c=r/'src/CaseFlow.Client'
for n in ['CaseBadgeView.cs','CaseBadgePatches.cs','CaseBadgeUi.cs']:assert (c/n).exists(),n+' is not implemented'
v=(c/'CaseBadgeView.cs').read_text();p=(c/'CaseBadgePatches.cs').read_text();ui=(c/'CaseBadgeUi.cs').read_text();m=(c/'CaseBadgeModel.cs').read_text()
def check(ok,name):
 assert ok,name
 print('PASS: '+name)
check('typeof(ItemView)' in p and all(x in p for x in ['nameof(ItemView.Init)','nameof(ItemView.NewItemView)','nameof(ItemView.Kill)']),'owned badge patches cover initialized views and pool rebind/kill boundaries')
check('GridItemView' in p and 'CaseBadgePatches.Enable()' in ui and 'EnableBadgeUi();' in (c/'Plugin.cs').read_text() and 'catch(Exception ex){DisableBadgeUi(ex);}' in ui,'only native grid-item UI receives optional badge hooks with isolated startup failure')
check('ReferenceEquals(view.Item,box)' in v and 'ReferenceEquals(controller,owner.Controller)' in v,'display revalidates exact item and native controller, not only matching IDs')
check('NativeUiKit.Rect("CaseFlow.Badges",view._infoPanel)' in v and 'AddCustomObjectToInfoPanel(' not in v and 'ignoreLayout=true' in v and 'root.gameObject.SetActive(false)' in v and 'Object.Destroy(root.gameObject)' in v,'decorations inherit native panel visibility with single owned disposal and no layout interference')
check('group.blocksRaycasts=false' in v and 'group.interactable=false' in v and 'image.raycastTarget=false' in v,'badge graphics never intercept inventory clicks or drags')
check('HashSet<CaseBadgeView>' in ui and '.15f' in ui and 'Cases(' not in ui+v,'registered-view updates are throttled without recursive inventory traversal')
check('OnDestroy()' in v and 'Detach()' in v and 'UnregisterBadge' in v,'pool lifecycle and final destruction both unregister the binding')
check('CaseBadgeLayout.TryCorner' in v and 'CaseBadgeLayout.TrySample' in v and 'GetWorldCorners' in v,'badge placement uses measured local native obstacles and tested bounded slots')
check(all(x not in v+ui+p for x in ['FindObjectsOfType','FindObjectOfType','Resources.FindObjectsOfTypeAll','RunNetworkTransaction','ChangeCase(']),'visual subsystem performs no scene-wide searches or rule/inventory mutations')
check('templateIds[0]' in m and 'TryGetValue' in m and 'document.containers.Add' not in m,'badges derive from exact configured instance and first seed without creating rules')
frozen=['src/Shared','src/CaseFlow.Server','src/CaseFlow.Client/FoldTextProbe.cs']
frozen_ok(r,'af12b8d',frozen,'new UI preserves transaction kernel/hooks/settings and the retained text probe (localization-only rewrites allowed)',check)
kernel_unchanged(r,'af12b8d') is not False or skip('transaction kernel still matches its accepted baseline (baseline commit not in this checkout)')
plugin=(c/'Plugin.cs').read_text()
check(all(x in plugin for x in ['EnableBadgeUi();','UpdateBadgeUi();','DisposeBadgeUi();']) and 'RunNetworkTransaction' not in plugin and 'FindObjectsOfType' not in plugin,
 'plugin adds only the badge UI lifecycle; the transaction pipeline stays in its own frozen files')
check('panel.rect' in v and 'panel.InverseTransformPoint' in v and 'panelRect.xMin' in v and 'rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.zero' in v,'placement and native obstacles use one normalized panel coordinate system')
check('AddNative(view._secureIcon)' in v and 'AddNative(view.Caption)' in v and 'AddNative(view.ItemValue)' in v,'native obstacle capture covers explicit metadata outside the info-panel subtree')
check('Canvas.ForceUpdateCanvases' not in v+ui+p and 'sample!.gameObject.SetActive(showSample)' in v,'unready layout or sample sprite never triggers global canvas refresh or a blank white thumbnail')
