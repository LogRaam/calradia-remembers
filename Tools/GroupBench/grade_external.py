"""A second, non-Claude grader for the group PROSE bench, through OpenRouter.

usage: python -I Tools/GroupBench/grade_external.py <model id> <blind folder> <brief.md> <out.json>
  (run from `Calradia Remembers`; the key comes from OPENROUTER_API_KEY or LLM Roleplay Service/NpcMemoryService.LiveLlmTests/livellm.settings.json)

Sends Tools/GroupBench/grader-retention.md, the brief and every blind copy (A.md, B.md...) in one request and saves the JSON
the model returns. Never send key.json: move it out of the folder first (anonymize.py writes it there).
"""
import glob
import json
import os
import re
import sys
import time
import urllib.request

HERE = os.getcwd()


def api_key() -> str:
    key = os.environ.get("OPENROUTER_API_KEY", "")
    if key:
        return key
    path = os.path.join(HERE, "..", "LLM Roleplay Service", "NpcMemoryService.LiveLlmTests", "livellm.settings.json")
    text = re.sub(r"(?m)^\s*//.*$", "", open(path, encoding="utf-8").read())
    return json.loads(text).get("apiKey", "")


def main() -> None:
    if len(sys.argv) != 5:
        sys.exit(__doc__)
    model, folder, brief, out = sys.argv[1:]
    if os.path.exists(os.path.join(folder, "key.json")):
        sys.exit("key.json is in the blind folder: move it out before grading.")
    rubric = open(os.path.join(HERE, "Tools", "GroupBench", "grader-retention.md"), encoding="utf-8").read()
    files = sorted(glob.glob(os.path.join(folder, "*.md")))
    versions = "\n\n".join(f"===== VERSION {os.path.splitext(os.path.basename(f))[0]} =====\n{open(f, encoding='utf-8').read()}" for f in files)
    prompt = (rubric + "\n\nThe JSON is your whole reply: no prose before or after it, no code fence.\n\n===== THE BRIEF =====\n"
              + open(brief, encoding="utf-8").read() + "\n\n" + versions)
    body = json.dumps({"model": model, "messages": [{"role": "user", "content": prompt}], "max_tokens": 32000, "temperature": 0.2,
                       "usage": {"include": True}}).encode()
    req = urllib.request.Request("https://openrouter.ai/api/v1/chat/completions", data=body,
                                 headers={"Authorization": "Bearer " + api_key(), "Content-Type": "application/json"})
    start = time.time()
    with urllib.request.urlopen(req, timeout=900) as r:
        resp = json.load(r)
    content = resp["choices"][0]["message"]["content"] or ""
    # Some chatty graders (gemini-4-argon on the manor scene) append a second JSON object or trailing prose, which a
    # greedy {.*} then fails to parse ("Extra data"). Take the FIRST complete JSON object and ignore whatever follows.
    parsed = None
    start_idx = content.find("{")
    if start_idx >= 0:
        try:
            parsed = json.JSONDecoder().raw_decode(content[start_idx:])[0]
        except json.JSONDecodeError:
            m = re.search(r"\{.*\}", content, re.S)
            parsed = json.loads(m.group(0)) if m else None
    usage = resp.get("usage", {})
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        json.dump({"model": model, "seconds": round(time.time() - start, 1), "usage": usage, "grades": parsed, "raw": None if parsed else content},
                  f, indent=1, ensure_ascii=False)
    print(f"{model}: {'parsed' if parsed else 'NOT PARSED'}, {len(files)} versions, cost {usage.get('cost')}, {round(time.time() - start)} s -> {out}")


if __name__ == "__main__":
    main()
