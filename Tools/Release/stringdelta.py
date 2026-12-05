# -*- coding: utf-8 -*-
# The translatable text that changed since the last release, in one small file translators can work from.
# AdaletNamluda55 (Discord, 04/12/2026), who translates the mod into Turkish with an AI: "Translating all the files from
# scratch is quite a hassle ... Could you please add any additional lines you'll be adding from now on to an external .txt
# file?" Gabriel (04/12/2026): "oui tout le monde peut l'avoir. Go." So the file ships in the module, beside the English
# templates, for every player.
#
# Usage: python Tools/Release/stringdelta.py <version> [--base <commit>]
#   Compares every ModuleData/Languages/EN/std_*.xml with its copy at the last release commit (the newest commit whose
#   message starts "Release "; run it during the cut, before that version's own Release commit) and writes
#   CalradiaRemembers/ModuleData/Languages/TRANSLATION_DELTA.txt: per file, the lines added (ready to paste), the lines
#   whose English changed under the same id (with the old English, so a translation that no longer fits is found), and
#   the ids removed. Overwritten at each release: it always describes the step from the previous version to this one.
import os, re, subprocess, sys

if len(sys.argv) < 2 or sys.argv[1].startswith("--"):
    sys.exit("usage: stringdelta.py <version> [--base <commit>]")
VERSION = sys.argv[1].lstrip("v")
ROOT = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", ".."))
EN = "CalradiaRemembers/ModuleData/Languages/EN"
OUT = os.path.join(ROOT, "CalradiaRemembers", "ModuleData", "Languages", "TRANSLATION_DELTA.txt")
# Every string line the generators write: <string id="..." text="..." /> (the text keeps its XML escapes as written).
LINE = re.compile(r'<string\s+id="([^"]+)"\s+text="([^"]*)"\s*/>')


def git(*args):
    r = subprocess.run(["git", *args], cwd=ROOT, capture_output=True, text=True, encoding="utf-8")
    return r.stdout if r.returncode == 0 else None


if "--base" in sys.argv:
    BASE = sys.argv[sys.argv.index("--base") + 1]
else:
    # The SUBJECT only: --grep reads every line of a message, and a body line opening "Release commit" once made this
    # script take its own commit as the base.
    BASE = next((line.split(" ", 1)[0] for line in (git("log", "--format=%H %s") or "").splitlines()
                 if line.split(" ", 1)[-1].startswith("Release ")), "")
    if not BASE:
        sys.exit("no commit whose message starts 'Release ': pass --base <commit>")

submodule = git("show", BASE + ":SubModule.xml") or ""
m = re.search(r'<Version value="v?([^"]+)"', submodule)
PREVIOUS = m.group(1) if m else BASE[:8]
if PREVIOUS == VERSION:
    sys.exit("the base commit is already %s: run this before the Release commit of the new version, or pass --base" % VERSION)


def strings(text):
    return {i: t for i, t in LINE.findall(text or "")}


files = sorted(f for f in os.listdir(os.path.join(ROOT, EN)) if f.startswith("std_") and f.endswith(".xml"))
old_listing = git("ls-tree", "--name-only", BASE, EN + "/") or ""
old_files = {os.path.basename(p) for p in old_listing.split()}
for gone in sorted(old_files - set(files)):
    if gone.startswith("std_"): files.append(gone)

sections, totals = [], [0, 0, 0]
for f in files:
    path = os.path.join(ROOT, EN, f)
    new = strings(open(path, encoding="utf-8-sig").read()) if os.path.exists(path) else {}
    old = strings(git("show", "%s:%s/%s" % (BASE, EN, f))) if f in old_files else {}
    added = [i for i in new if i not in old]
    changed = [i for i in new if i in old and old[i] != new[i]]
    removed = [i for i in old if i not in new]
    if not (added or changed or removed):
        continue
    totals[0] += len(added); totals[1] += len(changed); totals[2] += len(removed)
    s = ["=" * 78, f, "=" * 78]
    if f not in old_files:
        s.append("A NEW FILE in this version: copy it whole from EN/ and add a <LanguageFile> line for it in your")
        s.append("language_data.xml, as the English one does. Its lines are all listed below.")
    elif not os.path.exists(path):
        s.append("This file is GONE in this version: remove it and its <LanguageFile> line from your translation.")
    if added:
        s.append("")
        s.append("-- Added (%d): paste inside <strings> in your copy of this file, then translate the text." % len(added))
        s += ['<string id="%s" text="%s" />' % (i, new[i]) for i in added]
    if changed:
        s.append("")
        s.append("-- Changed (%d): same id, new English. Your translation describes the old English: read it again." % len(changed))
        for i in changed:
            s.append('<string id="%s" text="%s" />' % (i, new[i]))
            s.append('    was: %s' % old[i])
    if removed:
        s.append("")
        s.append("-- Removed (%d): the mod no longer uses these ids; you may delete their lines." % len(removed))
        s += removed
    s.append("")
    sections.append("\n".join(s))

head = [
    "CALRADIA REMEMBERS - TRANSLATABLE TEXT CHANGED IN %s (since %s)" % (VERSION, PREVIOUS),
    "",
    "This file lists only what changed in the English files of EN/ between %s and %s, so a translation" % (PREVIOUS, VERSION),
    "made for %s can be brought up to date without translating everything again. A line your translation" % PREVIOUS,
    "lacks simply shows in English: nothing breaks while you catch up. Keep every id exactly as it is and every",
    "{NAME} in a line (the mod fills it in). How to make a translation: README.txt in this folder.",
    "This file is rewritten at each release and always describes the step from the previous version.",
    "",
    "Added: %d. Changed: %d. Removed: %d." % tuple(totals),
    "",
]
if not sections:
    head.append("Nothing changed: a translation made for %s is complete for %s." % (PREVIOUS, VERSION))
    head.append("")
with open(OUT, "w", encoding="utf-8", newline="\r\n") as w:
    w.write("\n".join(head + sections))
print("%s -> %s: added %d, changed %d, removed %d; wrote %s" % (PREVIOUS, VERSION, totals[0], totals[1], totals[2], os.path.relpath(OUT, ROOT)))
