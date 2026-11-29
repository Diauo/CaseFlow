#!/usr/bin/env python3
"""Native-UI source contracts and frozen-core gate; NOT Unity runtime tests."""
from pathlib import Path
import subprocess,re
from stack_kernel_contracts import kernel_unchanged
from _freeze import normalize, frozen_ok
ROOT=Path(__file__).resolve().parents[1]
def check(value,name):
    assert value,name
    print('PASS: '+name)
client=ROOT/'src/CaseFlow.Client'
check((client/'CaseSettingsWindow.cs').is_file(),'dedicated per-case native window implementation exists')
window=(client/'CaseSettingsWindow.cs').read_text();kit=(client/'NativeUiKit.cs').read_text();ui=(client/'UserInterface.cs').read_text();plugin=(client/'Plugin.cs').read_text();patch=(client/'Patches.cs').read_text()
check('GridWindow' in window and 'RegisterWindow(host,context)' in window,'settings use native window lifecycle and input registration')
check('DefaultUIButton' in kit and 'UpdatableToggle' in kit and 'TextMeshProUGUI' in kit,'native controls and TMP rendering replace IMGUI')
check('OnGUI(' not in ui and 'GUILayout.' not in ui+window+kit,'temporary immediate-mode GUI removed')
check(not (client/'InputShield.cs').exists(),'transparent input shield removed in favor of native uGUI hit testing')
check('Dictionary<string,CaseSettingsWindow>' in ui+plugin and 'CaseSettingsModel.Preview' in ui+window,'each case binds to an independent native settings view')
check('bool Panel' not in plugin and 'listCases' not in ui+plugin and re.search(r'\bSelected\b',ui+plugin) is None,'no global selected-case panel or all-case navigation')
check(all(text not in ui+window for text in ['全部箱子','保存／重试保存','为这个箱子启用 CaseFlow']),'normal flow has no all-case/save/introductory enable steps')
menu=patch.split('sealed class ContainerMenu:ModulePatch',1)[1].split('sealed class UiDrop:ModulePatch',1)[0]
check('new DynamicContextInteraction("CaseFlow.Settings"' in menu and '!plugin.Ready' not in menu,'right-click remains the settings entry even if initialization failed')
check('SetIsOnWithoutNotify' in kit+window and 'AutoSaveRetry.Delay' in plugin,'rendering does not replay user edits; failed auto-saves retry with bounded policy')
check(all(term not in ui+window+kit for term in ['FindObjectOfType','FindObjectsOfType','Resources.FindObjectsOfTypeAll']),'UI uses scoped references without full-scene discovery')
frozen=['src/Shared/FlowStorage.cs','src/Shared/DocumentIO.cs','src/Shared/RuleMatcher.cs','src/Shared/OperationOrigins.cs','src/Shared/BatchGate.cs','src/Shared/Model.cs','src/CaseFlow.Server']
frozen_ok(ROOT,'caseflow-test3-before-native-ui',frozen,'native transaction kernel, authority, schema and server baseline remain unchanged beyond localization/version metadata',check)
k=kernel_unchanged(ROOT,'caseflow-test3-before-native-ui')
check(k,'native transaction kernel still matches its baseline') if k is not None else print('SKIP: native transaction kernel (baseline commit not in this checkout)')
footer=ui.split('internal string UiFooter=>',1)[1].split(';',1)[0]
check('conflictRevision.HasValue?' in footer and footer.index('conflictRevision.HasValue?')<footer.index('saveError!=null?'),'conflict footer never promises a stopped automatic retry')
check('!saving' not in ui.split('internal bool UiEditable=>',1)[1].split(';',1)[0] and 'if(!UiEditable' in ui,'safe edits remain enabled while saving; initialization failure stays read-only')
check('WindowContext!=null&&gameObject.activeSelf' in window and 'WindowContext.SetSelected();return;' in window,'focusing an open case never creates another native registration')
check('staging.gameObject.SetActive(false)' in ui and ui.index('staging.gameObject.SetActive(false)')<ui.index('Object.Instantiate(uiKit.Context._gridWindowTemplate') and ui.index('root.gameObject.SetActive(false)')<ui.index('AddComponent<CaseSettingsWindow>'),'native template cloned inactive and owned marker installed before activation')
check('ReferenceEquals(current,box)' in ui and 'BindingEpoch!=owner.UiEpoch' in window,'stale case objects and sessions cannot edit another active binding')
check('go.layer=parent.gameObject.layer' in kit,'owned UI objects inherit the native UI layer')
if k is None:print('SKIP: player/automatic operation provenance hooks (baseline commit not in this checkout)')
else:
    old_patch=subprocess.check_output(['git','show','caseflow-test3-before-native-ui:src/CaseFlow.Client/Patches.cs'],cwd=ROOT,text=True)
    check(normalize(old_patch.split('sealed class UiDrop:ModulePatch',1)[1])==normalize(patch.split('sealed class UiDrop:ModulePatch',1)[1]),'player/automatic operation provenance hooks are unchanged beyond localization')
for name,source in [('UserInterface.cs',ui),('CaseSettingsWindow.cs',window),('Plugin.cs',plugin)]:
    bad=[]
    for number,line in enumerate(source.splitlines(),1):
        values=re.findall(r'(?:Message\s*=\s*|Fail\s*\(\s*)\$?"((?:[^"\\]|\\.)*)"',line)
        values+=re.findall(r'\bkit\.(?:Text|Note|Toggle|Button|ActionRow)\([^,\n]+,\s*\$?"((?:[^"\\]|\\.)*)"',line)
        for value in values:
            literal=re.sub(r'\{[^{}]*\}','',value)
            if re.search(r'[A-Za-z]{3,}',literal) and not re.search(r'[\u4e00-\u9fff]',literal):bad.append((number,value))
    check(not bad,'Chinese player text: '+name+' '+str(bad))
cfg=(client/'ConfigSettings.cs').read_text()
check('Config.Bind("Diagnostics","Debug logging"' in cfg and 'Config.Bind("Controls","Quick Stack"' in cfg,'existing config keys survive native UI replacement and the split settings file')
check('HasCharacter' in kit and 'ownedFont.fallbackFontAssetTable=' in kit and 'DisposeNativeUi();' in plugin,'native/CJK font ownership is scoped to the mod UI')
change=ui.split('internal void ChangeCase',1)[1].split('internal void ImportCase',1)[0]
check('uiRevision++;return;' in change and 'catch(Exception ex){uiRevision++;' in change,'refused or faulted edits always trigger control state resynchronization')
check('ReferenceEquals(existing.Box,box)' in ui and 'owner.CurrentUiCase(Box)' in window,'cached window never reuses a replaced native case object')
check('toggle.targetGraphic=hit' not in kit and 'NativeUiKit.SetEditable(master,editable)' in window and 'group.alpha=value?1f:.45f' in kit,'read-only toggles retain a visible checkbox target and dim the complete row')
