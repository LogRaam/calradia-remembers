"""Runs the group PROSE bench (the ransom table) for a list of models, one at a time, with a spending cap.

usage: python -I Tools/GroupBench/sweep.py <models.txt> [--cap 25] [--reasoning off]
  (run from the `Calradia Remembers` folder; build the test project once before)

models.txt: one OpenRouter id per line, optionally "id | reasoning"; '#' comments. Cheapest first, so the cap stops the dearest.
Each transcript is copied to docs/benchmarks/group-prose/transcripts/<date>_<model>_<reasoning>.md, and one line per run is
appended to docs/benchmarks/group-prose/runs.tsv (the numbers the table is built from). Stops when the money spent in this
sweep (prose + NSFW fallback + fixed part, as each transcript header reports it) passes the cap.
"""
import datetime
import glob
import os
import re
import subprocess
import sys

HERE = os.getcwd()
OUT = os.path.join(HERE, "docs", "benchmarks", "group-prose")
HEADER = re.compile(
    r"Prose (?P<model>\S+) reasoning (?P<reasoning>\S+) \((?P<prose_calls>\d+) calls\), NSFW fallback \S+ \((?P<nsfw_calls>\d+) calls\).*?"
    r"Cost: prose\+dramaturge \$(?P<prose>[\d.]+), NSFW fallback \$(?P<nsfw>[\d.]+), judge\+minds\+interpreter \$(?P<fixed>[\d.]+)\. "
    r"(?P<minutes>[\d.]+) min\.(?: Wait before each NPC line: mean (?P<wait>[\d.]+) s, longest (?P<wait_max>[\d.]+) s\.)?")


def run(model: str, reasoning: str) -> dict:
    env = dict(os.environ, CR_SIM_PROSE=model, CR_SIM_PROSE_REASONING=reasoning)
    cmd = ["dotnet", "test", "CalradiaRemembers.Tests/CalradiaRemembers.Tests.csproj", "-p:NCrunch=1", "--no-build",
           "--filter", os.environ.get("CR_SWEEP_TEST", "FullyQualifiedName~ransom_table_composed_by_the_game"), "--logger", "console;verbosity=normal", "--", "NUnit.DefaultTimeout=0"]
    p = subprocess.run(cmd, env=env, capture_output=True, text=True, encoding="utf-8", errors="replace", timeout=1800)
    m = re.search(r"\[GROUP SIM\] written to (.+?\.md)", p.stdout)
    if not m:
        tail = (p.stdout + p.stderr)[-1500:]
        return {"error": "no transcript; " + tail.replace("\n", " ")}
    src = m.group(1).strip()
    text = open(src, encoding="utf-8").read().replace(chr(0x2014), ", ")
    # 01/12/2026: the key's monthly limit ran out mid-sweep and 27 "ok" scenes were empty refusals (HTTP 403) at $0. A key or credit
    # refusal ruins every later run as well, so it stops the sweep and the transcript is not kept.
    if re.search(r"HTTP 40[123]\b", text):
        return {"error": "the API key was refused (HTTP 401/402/403: key limit, credits or key)", "fatal": True}
    # A model OpenRouter no longer serves answers 404 and the NSFW fallback writes the whole scene (Euryale, 01/12/2026): not its scene.
    if "no longer available on OpenRouter" in text:
        return {"error": f"{model} is no longer served by OpenRouter (HTTP 404); the scene was the fallback's"}
    h = HEADER.search(text)
    if not h:
        return {"error": "header not read: " + text[:300]}
    name = f"{datetime.date.today():%Y-%m-%d}_{model.replace('/', '_')}_{reasoning}{os.environ.get('CR_SWEEP_SUFFIX', '')}.md"
    with open(os.path.join(OUT, "transcripts", name), "w", encoding="utf-8", newline="\n") as f:
        f.write(text)
    d = h.groupdict()
    d["file"] = name
    return d


def main() -> None:
    args = sys.argv[1:]
    if not args:
        sys.exit(__doc__)
    cap = float(args[args.index("--cap") + 1]) if "--cap" in args else 25.0
    default_reasoning = args[args.index("--reasoning") + 1] if "--reasoning" in args else "off"
    rows = []
    for line in open(args[0], encoding="utf-8"):
        line = line.split("#", 1)[0].strip()
        if not line:
            continue
        parts = [x.strip() for x in line.split("|")]
        rows.append((parts[0], parts[1] if len(parts) > 1 and parts[1] else default_reasoning))
    tsv = os.path.join(OUT, "runs.tsv")
    if not os.path.exists(tsv):
        with open(tsv, "w", encoding="utf-8", newline="\n") as f:
            f.write("date\tmodel\treasoning\tprose_calls\tnsfw_calls\tprose_usd\tnsfw_usd\tfixed_usd\tminutes\twait_mean_s\twait_max_s\tfile\n")
    spent = 0.0
    for i, (model, reasoning) in enumerate(rows, 1):
        if spent >= cap:
            print(f"CAP REACHED (${spent:.2f} >= ${cap:.2f}): stopped before {model}", flush=True)
            break
        print(f"[{i}/{len(rows)}] {model} ({reasoning})...", flush=True)
        try:
            d = run(model, reasoning)
        except subprocess.TimeoutExpired:
            d = {"error": "timed out after 30 min"}
        if "error" in d:
            print(f"  FAILED: {d['error'][:600]}", flush=True)
            if d.get("fatal"):
                print("STOPPED: fix the key or its limit on OpenRouter, then re-run the models not done.", flush=True)
                break
            continue
        cost = float(d["prose"]) + float(d["nsfw"]) + float(d["fixed"])
        spent += cost
        with open(tsv, "a", encoding="utf-8", newline="\n") as f:
            f.write("\t".join([f"{datetime.date.today():%Y-%m-%d}", model, reasoning, d["prose_calls"], d["nsfw_calls"], d["prose"], d["nsfw"],
                               d["fixed"], d["minutes"], d["wait"] or "", d["wait_max"] or "", d["file"]]) + "\n")
        print(f"  ok: prose ${d['prose']} ({d['prose_calls']} calls), Grok {d['nsfw_calls']} calls ${d['nsfw']}, fixed ${d['fixed']}, "
              f"{d['minutes']} min, wait {d['wait']} s; sweep total ${spent:.2f}", flush=True)
    print(f"DONE: ${spent:.2f} spent", flush=True)


if __name__ == "__main__":
    main()
