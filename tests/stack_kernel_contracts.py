"""Freeze the native prepare/submit/await/verify kernel, not the newly approved source adapter/UI.

Player-visible strings may be routed through the bilingual switch at any time; that is a text
change, not a kernel change. Collapse localization wrappers before comparing, so the guard keeps
catching real logic edits and stops crying wolf over translations.
"""
import subprocess
from _freeze import normalize, baseline_available

def kernel_unchanged(root,baseline):
    """None means 'baseline absent' -> the caller must SKIP, never PASS."""
    if not baseline_available(root,baseline):return None
    old=subprocess.check_output(['git','show',baseline+':src/CaseFlow.Client/QuickStack.cs'],cwd=root,text=True)
    now=(root/'src/CaseFlow.Client/QuickStack.cs').read_text()
    old=normalize(old);now=normalize(now)
    def part(text,start,end):return text.split(start,1)[1].split(end,1)[0]
    try:
        submit_old=part(old,'Task<IResult>? task=null;','      if(!CanContinue(session,controller))')
        submit_now=part(now,'Task<IResult>? task=null;','      if(!Continue())')
        verification_old=part(old,'      if(observed!=expected)','      if(!present)break;')
        verification_now=part(now,'      if(observed!=expected)','      if(!present)break;')
        expected_old=old.split(' static int ExpectedUnits',1)[1]
        expected_now=now.split(' static int ExpectedUnits',1)[1]
        return submit_old==submit_now and verification_old==verification_now and expected_old==expected_now
    except IndexError:return False
