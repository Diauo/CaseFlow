#!/usr/bin/env python3
"""Stable build entry point for UI source contracts (not Unity execution)."""
from pathlib import Path
import runpy
runpy.run_path(str(Path(__file__).with_name('native_ui_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('native_shell_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('whitelist_ui_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('fold_text_probe_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('badge_ui_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('combined_stack_contracts.py')),run_name='__main__')
runpy.run_path(str(Path(__file__).with_name('ui_feedback_contracts.py')),run_name='__main__')
