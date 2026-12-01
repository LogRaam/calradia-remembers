"""Blind copies of group-simulation transcripts, for the PROSE bench (see .claude/skills/cost-bench/SKILL.md, "Group PROSE bench").

usage: python -I Tools/GroupBench/anonymize.py <out_dir> <transcript.md> [<transcript.md> ...]

Each transcript keeps only the setting and "## The scene"; the header (which names the models), the "[NSFW model]" marks and
the "why each turn" section (which lists fallbacks) are dropped. The copies are named A.md, B.md... in a shuffled order, and
key.json maps each letter back to its source file. Lines the NSFW model wrote are not marked in the copy: the grader judges
the scene as a player would read it, and the fallback count is reported apart, from the original header.
"""
import json
import os
import random
import re
import string
import sys


def blind(text: str) -> str:
    # The setting is the first italic line after the header (Render writes it right after the cast line). Searching the whole
    # file for any italic line picked a debug heading or a later line when the composed opening had been refused (30/11/2026,
    # the second grading docked seven versions for an "opening" that was the tool's, not the writer's).
    lines = text.split("## The scene", 1)[0].splitlines()
    setting = next((l for l in lines if l.startswith("*") and l.endswith("*") and not l.startswith("**")), "")
    scene = text.split("## The scene", 1)[1] if "## The scene" in text else text
    scene = scene.split("## Why each turn", 1)[0]
    scene = scene.replace(" [NSFW model]", "")
    scene = re.sub(r"(?m)^\s*`actions:.*`\s*$\n?", "", scene)
    return f"{setting}\n\n## The scene\n{scene.strip()}\n"


def main() -> None:
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    out, sources = sys.argv[1], sys.argv[2:]
    os.makedirs(out, exist_ok=True)
    order = sources[:]
    random.SystemRandom().shuffle(order)
    key = {}
    # A to Z, then AA, AB...: zip over the 26 letters alone silently dropped the 27th version (01/12/2026, the full bench with Dumas).
    labels = list(string.ascii_uppercase) + [x + y for x in string.ascii_uppercase for y in string.ascii_uppercase]
    assert len(order) <= len(labels)
    for letter, src in zip(labels, order):
        with open(src, encoding="utf-8") as f:
            text = f.read()
        with open(os.path.join(out, f"{letter}.md"), "w", encoding="utf-8", newline="\n") as f:
            f.write(blind(text))
        key[letter] = os.path.basename(src)
    with open(os.path.join(out, "key.json"), "w", encoding="utf-8", newline="\n") as f:
        json.dump(key, f, indent=2)
    print(f"{len(key)} blind copies in {out}; key.json holds the mapping (do not show it to the grader).")


if __name__ == "__main__":
    main()
