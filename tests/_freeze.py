"""Shared freeze helpers.

The guards below exist to stop accidental regression of the transaction kernel, the
shared schema and the server. They must NOT fail merely because a player-visible
string was routed through the bilingual switch, so both sides are compared after
localization wrappers are collapsed to a placeholder.
"""
import re
import subprocess

# Loc.T("中文","English") / Loc.Bi(...) / Loc.Known(...) -> "<loc>"
_WRAPPER = re.compile(r'Loc\.(?:T|Bi|Known)\(\s*\$?"(?:[^"\\]|\\.)*"\s*,\s*\$?"(?:[^"\\]|\\.)*"\s*\)')
_SINGLE = re.compile(r'Loc\.(?:T|Known)\(\s*\$?"(?:[^"\\]|\\.)*"\s*\)')


_LOC = re.compile(r'"<loc>"')
# any remaining string literal holding CJK text (raw literal before localization)
_RAW_CJK = re.compile(r'"((?:[^"\\]|\\.)*)"')
_CJK = re.compile(r'[\u4e00-\u9fff]')
_VERSION = re.compile(r'<Version>[^<]*</Version>')


def normalize(text):
    text = _WRAPPER.sub('"<loc>"', text)
    text = _SINGLE.sub('"<loc>"', text)
    text = _RAW_CJK.sub(lambda m: '"<loc>"' if _CJK.search(m.group(1)) else m.group(0), text)
    # A release bumps the assembly version; that is packaging metadata, not behaviour.
    return _VERSION.sub('<Version>V</Version>', text)


def show(root, baseline, path):
    return subprocess.check_output(['git', 'show', baseline + ':' + path], cwd=root, text=True)


def baseline_available(root, baseline):
    """A public checkout has no internal development tags; guards must say SKIP, never pass."""
    try:
        subprocess.check_output(['git', 'rev-parse', '--verify', '--quiet', baseline + '^{commit}'],
                                cwd=root, text=True, stderr=subprocess.DEVNULL)
        return True
    except subprocess.CalledProcessError:
        return False


def same_except_loc(root, baseline, path):
    """True when the only change since baseline is localization wrapping."""
    try:
        return normalize(show(root, baseline, path)) == normalize((root / path).read_text())
    except subprocess.CalledProcessError:
        return False


def diff_quiet(root, baseline, paths):
    """Tracked source files under `paths` whose content changed beyond localization.

    Returns None when the baseline commit is absent, so callers report SKIP instead of
    silently treating an unverifiable tree as clean.
    """
    if not baseline_available(root, baseline):
        return None
    tracked = subprocess.check_output(['git', 'ls-files', '--', *paths], cwd=root, text=True).split()
    return [p for p in tracked if not same_except_loc(root, baseline, p)]


def frozen_ok(root, baseline, paths, message, check=None, skip=None):
    """Freeze guard: fail loudly on tampering, skip honestly when the baseline is absent.

    Each contract file defines its own `check`/`skip`, so the caller passes them in.
    """
    changed = diff_quiet(root, baseline, paths)
    if changed is None:
        note = message + ' (baseline commit not in this checkout)'
        return skip(note) if skip else print('SKIP: ' + note)
    if check is None:
        raise RuntimeError('frozen_ok requires the caller\'s check()')
    return check(not changed, message + ('' if not changed else ': ' + ', '.join(changed)))
