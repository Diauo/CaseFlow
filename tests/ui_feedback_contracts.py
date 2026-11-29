"""test11 feedback guardrails; these are not live Unity tests."""
from pathlib import Path
import subprocess,sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from _freeze import frozen_ok
r=Path(__file__).resolve().parents[1];c=r/'src/CaseFlow.Client'
u=(c/'StackEntryUi.cs').read_text();layout=(c/'StackToolbarLayout.cs').read_text();status=(c/'StackStatus.cs').read_text()
def check(ok,name):
 assert ok,name
 print('PASS: '+name)
body=u.split('internal bool StackBodyBindingCurrent',1)[1].split(';',1)[0]
check('IsChildOf' not in body and all(x in body for x in ['InStash','ReferenceEquals(Controller,controller)','ReferenceEquals(controller.Inventory.Stash,stash)','ReferenceEquals(controller.Inventory.Equipment,equipment)','activeInHierarchy']),'global player equipment panel stays isolated by active Lobby and exact native inventory references, not a false ancestry requirement')
check('pockets._slotHeader.gameObject.activeInHierarchy' in u and 'GetComponentsInChildren<TMP_Text>(false)' in u and 'pockets._headerText.gameObject.activeInHierarchy' in u,'unload uses a visible modern native slot header; legacy inactive header is not a mounting target')
check('toolbar.Apply(original,ItemViewFactory.CellSize+ItemViewFactory.BorderSize)' in u and 'position.Original.y+cellPitch' in layout and 'internal void Hide(){toolbar.Restore();' in u and 'internal void Release(){toolbar.Restore();' in u,'toolbar reserves one native cell with an absolute offset and restores on hide/release')
check('rect.parent==parent&&Mathf.Approximately(rect.anchoredPosition.y,position.Applied.y)' in layout and 'rect.parent!=parent' in layout and 'IPointerClickHandler' in layout and 'StackUiPolicy.ShiftSibling' in layout,'native position lease ignores broad/foreign controls and preserves cross-parent or external-position changes')
check('QuickStackText.Warn(' in status and 'else EFT.Communications.NotificationManager.DisplaySingletonNotification(Message)' in status,'ordinary completion and no-op states use the native non-warning information channel')
frozen=['src/CaseFlow.Client/QuickStack.cs','src/CaseFlow.Client/StackSources.cs','src/CaseFlow.Client/StackProof.cs','src/Shared','src/CaseFlow.Server']
frozen_ok(r,'ff9a4e5',frozen,'UI feedback fixes do not alter the combined inventory pipeline, source scope, provenance or storage beyond localization',check)
