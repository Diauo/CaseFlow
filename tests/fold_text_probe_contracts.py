#!/usr/bin/env python3
"""Read-only, bounded, owned-button diagnostic contracts; not Unity tests."""
from pathlib import Path
r=Path(__file__).resolve().parents[1];c=r/'src/CaseFlow.Client'
p=c/'FoldTextProbe.cs'
assert p.exists(),'owned fold-button observer is not implemented'
s=p.read_text();w=(c/'CaseSettingsWindow.cs').read_text()
def check(ok,name):
 assert ok,name
 print('PASS: '+name)
check('AddComponent<FoldTextProbe>()' in w and 'foldProbe.Initialize(foldButton)' in w,'diagnostics attach only to the owned fold button')
check('foldProbe.CaptionChanged()' in w and 'OnMouseOver.AddListener' in s and 'OnMouseOver.RemoveListener' in s,'capture caption changes and hover with owned listener cleanup')
check('budget=12' in s and '--budget' in s and 'void Update(' not in s and 'void LateUpdate(' not in s,'observer has a finite per-window event budget and no polling loop')
check('WaitForEndOfFrame' in s and 'WaitForSecondsRealtime' in s,'observe rendered state and completed hover animation without forcing either')
check(all(x not in s for x in ['ForceMeshUpdate(', 'SetAllDirty(', 'SetVerticesDirty(', 'SetRawText(', 'SetActive(', 'ChangeCase(', 'FindObjectsOfType', 'File.Write', 'GetJson', 'PostJson']),'probe does not alter rendering, rules, inventory or external state')
check(all(x in s for x in ['characterCount','materialCount','materialReferenceIndex','colors32','atlasIndex','glyphRect','TMP_SubMeshUI','GetInheritedAlpha','GetAlpha','glyph.']), 'probe records character, vertex alpha, atlas and submesh evidence')
check('if(foldProbe!=null)foldProbe.CaptionChanged()' in w,'caption observer call uses Unity-aware lifetime guard')
check('CaseFlow.TextProbe' in s and 'Debug.Log(' in s,'diagnostic output is identifiable without enabling broad debug logging')
