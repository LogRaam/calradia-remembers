"""Assemble full_table.json for the group-prose bench from 3 graders x 2 scenes.
Consensus = mean of the 3 graders (opus, gemini, gpt), validated against the 01/12 table.
Run from anywhere; paths are absolute.
"""
import json, re, os, glob

G = r"C:/Users/logra/.claude/jobs/e273d2af/tmp/grade"
TX = r"V:/OneDrive/Programmation/GIT Workspace/Bannerlord LLM project/Calradia Remembers/docs/benchmarks/group-prose/transcripts"
DUMAS_PULL = 8.0  # fixed reference from the 01/12 grading


def J(p):
    return json.load(open(p, encoding="utf-8"))


def grader_scene(scene):  # returns dict grader -> {letter: {'want','wit','coh','overall'}}
    out = {}
    srcs = {"opus": f"{G}/opus-{scene}.json",
            "gem":  f"{G}/ext/gemini-{scene}.json",
            "gpt":  f"{G}/ext/gpt-{scene}.json"}
    for g, path in srcs.items():
        d = J(path)
        d = d.get("grades", d)  # external files nest under 'grades'
        per = {}
        for letter, v in d.items():
            if not isinstance(v, dict) or "beats" not in v:
                continue
            beats = [b.get("want") for b in v["beats"] if isinstance(b, dict) and isinstance(b.get("want"), (int, float))]
            want = sum(beats) / len(beats) if beats else None
            subs, cohs = [], []
            for ch, s in (v.get("witnesses") or {}).items():
                if not isinstance(s, dict):
                    continue
                for k in ("coherence", "depth", "voice", "motive", "change"):
                    if isinstance(s.get(k), (int, float)):
                        subs.append(s[k])
                if isinstance(s.get("coherence"), (int, float)):
                    cohs.append(s["coherence"])
            wit = sum(subs) / len(subs) if subs else None
            coh = sum(cohs) / len(cohs) if cohs else None
            if want is not None and wit is not None:
                per[letter] = {"want": want, "wit": wit, "coh": coh, "overall": (want + wit) / 2}
        out[g] = per
    return out


def consensus(per_grader, letter, field):
    vals = [per_grader[g][letter][field] for g in per_grader if letter in per_grader[g] and per_grader[g][letter].get(field) is not None]
    return sum(vals) / len(vals) if vals else None


def ranks(per_grader, letter, letters):
    r = []
    for g in ("opus", "gem", "gpt"):
        pg = per_grader.get(g, {})
        order = sorted([l for l in letters if l in pg], key=lambda l: pg[l]["overall"], reverse=True)
        r.append(str(order.index(letter) + 1) if letter in order else "-")
    return "/".join(r)


def header(path):
    t = open(path, encoding="utf-8").read()
    def f(pat, d=0.0):
        m = re.search(pat, t)
        return float(m.group(1)) if m else d
    return {"prose": f(r"prose\+dramaturge \$([0-9.]+)"),
            "nsfw": int(f(r"NSFW fallback \S+ \((\d+) calls\)")),
            "min": f(r"([0-9.]+) min"),
            "wait": f(r"mean ([0-9.]+) s")}


def main():
    keyR = J(f"{G}/keys/keyR.json"); keyM = J(f"{G}/keys/keyM.json")
    # letter -> model id (from source filename: 2026-..._<org>_<model>_off_r6.md)
    def model_of(src):
        b = os.path.basename(src)
        m = re.match(r"\d{4}-\d\d-\d\d_(.+)_off_[rm]\d", b)
        return m.group(1).replace("_", "/", 1)
    R = grader_scene("R"); M = grader_scene("M")
    modelsR = {L: model_of(v) for L, v in keyR.items()}
    modelsM = {L: model_of(v) for L, v in keyM.items()}
    # map model -> letter per scene
    mlR = {mid: L for L, mid in modelsR.items()}
    mlM = {mid: L for L, mid in modelsM.items()}
    rows = []
    for mid in sorted(mlR):
        lR, lM = mlR[mid], mlM.get(mid)
        wantR = consensus(R, lR, "want"); witR = consensus(R, lR, "wit"); pertR = consensus(R, lR, "coh")
        wantM = consensus(M, lM, "want"); witM = consensus(M, lM, "wit"); pertM = consensus(M, lM, "coh")
        pull = (wantR + wantM) / 2; witn = (witR + witM) / 2
        score = (wantR + wantM + witR + witM) / 4
        pert = (pertR + pertM) / 2
        # cost/wait from transcripts
        org, model = mid.split("/", 1)
        hr = header(glob.glob(f"{TX}/*_{org}_{model}_off_r6.md")[0])
        hm = header(glob.glob(f"{TX}/*_{org}_{model}_off_m4.md")[0])
        rows.append({"model": mid, "wantR": wantR, "wantM": wantM, "witR": witR, "witM": witM,
                     "pertR": pertR, "pertM": pertM, "pull": pull, "witn": witn, "pert": pert, "score": score,
                     "ranksR": ranks(R, lR, list(modelsR)), "ranksM": ranks(M, lM, list(modelsM)),
                     "prose_cost": (hr["prose"] + hm["prose"]) / 2, "nsfw": hr["nsfw"] + hm["nsfw"],
                     "minutes": hr["min"] + hm["min"], "wait": (hr["wait"] + hm["wait"]) / 2,
                     "share": pull / DUMAS_PULL})
    rows.sort(key=lambda r: r["score"], reverse=True)
    json.dump({"rows": rows}, open(f"{G}/full_table_new.json", "w", encoding="utf-8"), indent=1, ensure_ascii=False)
    # markdown
    print(f"{'#':>2} {'Model':28} {'Score':>5} {'Pull':>5} {'Witn':>5} {'Pert':>5} {'$/sc':>6} {'Wait':>5} {'NSFW':>4} {'ranksR':>8}")
    for i, r in enumerate(rows, 1):
        print(f"{i:>2} {r['model']:28} {r['score']:5.1f} {r['pull']:5.1f} {r['witn']:5.1f} {r['pert']:5.1f} {r['prose_cost']:6.3f} {r['wait']:5.1f} {r['nsfw']:>4} {r['ranksR']:>8}")


if __name__ == "__main__":
    main()
