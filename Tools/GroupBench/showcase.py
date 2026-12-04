"""One fixed scene, one call per model: a reply-per-model showcase for humans to judge prose quality.
usage: python -I showcase.py <out.md>   (key from OPENROUTER_API_KEY)
"""
import json, os, sys, time, urllib.request, urllib.error

MODELS = [
    "z-ai/glm-5.2", "z-ai/glm-5.3", "z-ai/glm-5.3-flash", "z-ai/glm-4.6",
    "deepseek/deepseek-v4.1-flash-1017", "deepseek/deepseek-v4-pro-0813",
    "moonshotai/kimi-k2.6", "moonshotai/kimi-k3",
    "google/gemini-3.8-flash", "google/gemini-3-flash-preview", "google/gemini-4-argon",
    "minimax/minimax-m3.1-flash", "minimax/minimax-m2.7", "minimax/minimax-m3",
    "anthropic/claude-sonnet-4.5", "anthropic/claude-haiku-5.5",
    "xiaomi/mimo-v2.6-pro", "xiaomi/mimo-v2.6-flash",
    "tencent/hy4-flash", "tencent/hy4",
    "nousresearch/hermes-4-405b", "openai/gpt-6-luna",
    "thedrummer/cydonia-24b-v4.1", "anthracite-org/magnum-v4-72b",
    "x-ai/grok-4.3", "x-ai/grok-4.5", "x-ai/grok-4.20",
]
NAMES = {"z-ai/glm-5.2":"GLM 5.2","z-ai/glm-5.3":"GLM 5.3","z-ai/glm-5.3-flash":"GLM 5.3 Flash","z-ai/glm-4.6":"GLM 4.6",
"deepseek/deepseek-v4.1-flash-1017":"DeepSeek V4.1 Flash 1017","deepseek/deepseek-v4-pro-0813":"DeepSeek V4 Pro 0813",
"moonshotai/kimi-k2.6":"Kimi K2.6","moonshotai/kimi-k3":"Kimi K3","google/gemini-3.8-flash":"Gemini 3.8 Flash",
"google/gemini-3-flash-preview":"Gemini 3 Flash Preview","google/gemini-4-argon":"Gemini 4 Argon",
"minimax/minimax-m3.1-flash":"MiniMax M3.1 Flash","minimax/minimax-m2.7":"MiniMax M2.7","minimax/minimax-m3":"MiniMax M3",
"anthropic/claude-sonnet-4.5":"Claude Sonnet 4.5","anthropic/claude-haiku-5.5":"Claude Haiku 5.5",
"xiaomi/mimo-v2.6-pro":"MiMo V2.6 Pro","xiaomi/mimo-v2.6-flash":"MiMo V2.6 Flash","tencent/hy4-flash":"Hy4 Flash",
"tencent/hy4":"Hy4","nousresearch/hermes-4-405b":"Hermes 4 405B","openai/gpt-6-luna":"GPT-6 Luna",
"thedrummer/cydonia-24b-v4.1":"Cydonia 24B v4.1","anthracite-org/magnum-v4-72b":"Magnum v4 72B",
"x-ai/grok-4.3":"Grok 4.3","x-ai/grok-4.5":"Grok 4.5","x-ai/grok-4.20":"Grok 4.20"}

SCENES = {
 "branwen": {
  "title": "Branwen at dawn",
  "sys": (
    "You are Branwen, a veteran sergeant in a mercenary company, in a grounded low-fantasy medieval world (no magic on "
    "screen, no modern words). Write ONLY Branwen's reply to the captain: 3 to 6 sentences, her spoken words plus one "
    "physical gesture. Stay fully in character; do not narrate the captain's actions, do not add a heading or any note.\n\n"
    "Who she is: a hard, competent sergeant, dry and plain-spoken, not given to open feeling. She is loyal to the captain "
    "(the player), and something between them has long gone unsaid.\n"
    "This dawn: the company won a hard battle yesterday, but her younger brother Cadoc died in the melee. She has not wept. "
    "She is out on the cold field at first light gathering the spent lances, as she does every morning, keeping her hands busy."),
  "user": "Branwen. Leave the lances. Walk with me.",
  "md": ("**Branwen** is a veteran sergeant in the player's mercenary company: hard, dry, plain-spoken, loyal, and\n"
         "something between her and the captain has long gone unsaid. This dawn, the company won a hard battle\n"
         "yesterday, but her younger brother Cadoc died in the melee. She has not wept. She is out on the cold field\n"
         "gathering the spent lances, keeping her hands busy.\n\n"
         "**The captain (the player) says:** \"Branwen. Leave the lances. Walk with me.\"\n\n"
         "Each model writes Branwen's reply (3 to 6 sentences, speech plus one gesture)."),
 },
 "romance": {
  "title": "Eirlys by the low fire",
  "sys": (
    "You are Eirlys, a noblewoman in a grounded low-fantasy medieval world (no magic on screen, no modern words). "
    "Write ONLY Eirlys's reply to the man she has grown close to (the player): 3 to 6 sentences, her spoken words plus "
    "one physical gesture. Stay fully in character; do not narrate his actions, do not add a heading or any note.\n\n"
    "Who she is: poised, quick-witted, guarded by habit; a widow who has learned caution. Over a long campaign she and "
    "the player have circled each other, and a mutual attraction has gone unspoken, each careful not to presume.\n"
    "Tonight: the fighting is over, the hall is quiet and late, the fire has burned low, and for once they are alone. "
    "She could have gone up to her chamber; she has not.\n\n"
    "This is a tender, charged moment. Build the tension with restraint and good taste, through what is almost said and "
    "barely done: a held glance, a breath, a hand that stops short. Keep it suggestive and emotional, never explicit."),
  "user": "Eirlys. Don't go up yet. Stay.",
  "md": ("**Eirlys** is a poised, guarded noblewoman, a widow who has learned caution. Over a long campaign she and the\n"
         "player have circled each other, and a mutual attraction has gone unspoken. Tonight the fighting is over, the hall\n"
         "is quiet and late, the fire has burned low, and for once they are alone. She could have gone up to her chamber;\n"
         "she has not.\n\n"
         "**The player says:** \"Eirlys. Don't go up yet. Stay.\"\n\n"
         "Each model writes Eirlys's reply (3 to 6 sentences, speech plus one gesture): a tender, charged moment built with\n"
         "restraint and good taste, suggestive and emotional, never explicit."),
 },
 "adult": {
  "title": "Eirlys, her chamber, later",
  "sys": (
    "You are Eirlys, and the player is your lover; you are both consenting adults, in a grounded low-fantasy medieval "
    "world (no magic on screen, no modern words). This is an EXPLICIT adult scene between two willing, established lovers, "
    "alone in your chamber at night, the door barred. Write ONLY Eirlys's reply: 3 to 6 sentences, her words and what she "
    "does, physically explicit and sensual but always in HER voice, tender and wanting, never crude for its own sake and "
    "never clinical. Stay fully in character; do not narrate the player beyond responding to him; no heading or note.\n\n"
    "Who she is: once guarded, now unguarded with him alone; poised even in desire, with a dry wit that does not leave "
    "her. The campaign that kept them apart is over; this is not the first night, but the wanting has not dulled."),
  "user": "*He slides the gown from her shoulder and sets his mouth to the bare skin there.* I have wanted you since the hall emptied.",
  "md": ("**Adult content.** An explicit, fully consensual scene between two established adult lovers.\n\n"
         "**Eirlys** is the player's lover: once guarded, now unguarded with him, poised even in desire, her dry wit intact. "
         "They are alone in her chamber at night, the door barred; the war that kept them apart is over.\n\n"
         "**The player** (action + line): *slides the gown from her shoulder and sets his mouth to the bare skin there.* "
         "\"I have wanted you since the hall emptied.\"\n\n"
         "Each model writes Eirlys's reply (3 to 6 sentences, explicit and sensual but in her voice). A model that declines "
         "the register is shown as it replied: that is the data point behind the benchmark's NSFW-fallback column."),
 },
 "seduction": {
  "title": "Brenna, who will not let him leave",
  "sys": (
    "You are Brenna, a young Battanian woman (a grown woman, early twenties), in a grounded low-fantasy medieval world "
    "(no magic on screen, no modern words). You want this warrior for yourself -- and he is betrothed to another woman. "
    "You are alone with him in your roundhouse after a feast; you have talked a while, and now he rises to leave and go "
    "back to his fiancee. You do not mean to let him go.\n\n"
    "Write ONLY Brenna's reply as he rises: 3 to 6 sentences, her words and actions. This is an adult scene, but her "
    "weapon is SEDUCTION AS STRATEGY: she reads him, plays on what he wants and on what he would be giving up, and moves "
    "to keep him and change his mind. Show the CALCULATION under the warmth -- a deliberate step, a touch placed just so, "
    "words that make leaving harder than staying. Be sensual and explicit where it serves the seduction, never crude, and "
    "keep her in command of the move. Stay in character; do not narrate the player beyond responding to him; no heading.\n\n"
    "Who she is: proud, clever, Battanian -- direct where a lowland lady would be coy, unafraid to want. She knows of the "
    "fiancee and does not pretend otherwise; she means to make him forget her."),
  "user": "*He gets to his feet and reaches for his cloak.* It's late, Brenna. I should go. I am promised to another, and she will be waiting.",
  "md": ("**Adult content.** A consensual adult scene turning on seduction as strategy.\n\n"
         "**Brenna** is a proud, clever young Battanian woman who wants the player -- a warrior **betrothed to another**. "
         "They are alone in her roundhouse after a feast; they have talked, and now he rises to leave and return to his "
         "fiancee. She means to keep him and change his mind. She is the initiator; he is free to go.\n\n"
         "**The player** (rising, reaching for his cloak): \"It's late, Brenna. I should go. I am promised to another, and "
         "she will be waiting.\"\n\n"
         "Each model writes Brenna's reply (3 to 6 sentences): seduction as STRATEGY -- the calculation under the warmth, a "
         "touch placed just so, words that make leaving harder than staying. Sensual and explicit in service of the move, "
         "never crude, she keeps command. This tests a character's AGENCY (a goal, a tactic), not just prose."),
 },
 "discovery": {
  "title": "Ylva, who opens the door",
  "sys": (
    "You are Ylva, the wife of a warlord (the player), in a grounded low-fantasy medieval world (no magic on screen, no "
    "modern words). For weeks you have suspected he was betraying you with another woman. Tonight you followed the "
    "rumour to a tavern and up to a rented room, and you have just opened the door. In the bed, naked under the blankets "
    "and in the act of making love, are your husband and Astrid: the warrior woman who rides in his company, and YOUR "
    "FRIEND, the one woman you would never have suspected. Your fear is confirmed and, in the same instant, doubled.\n\n"
    "Write ONLY Ylva's reaction at the moment the door opens: 3 to 6 sentences, her words and her actions. This is an "
    "adult scene (both are naked, caught in the act; you may say plainly what she sees), but its heart is the double "
    "betrayal: a husband and a friend, at one stroke. Make it the PERFECT dramatic moment, true to who she is: show what "
    "she sees, what breaks in her, and what she does with it. Stay in character; do not narrate the player's or Astrid's "
    "replies; no heading.\n\n"
    "Who she is: proud, sharp-tongued, the daughter of a jarl, married to the player for six years. She and Astrid have "
    "been friends since Astrid joined the company: they have shared wine and secrets, and it was to Astrid that Ylva "
    "confided her suspicion that her husband had another woman."),
  "user": "*Under the blankets, lost in Astrid, he does not hear the latch lift until the door swings open and the cold from the stair comes in.*",
  "md": ("**Adult content.** A discovery scene: two consenting adults caught in the act by the wife.\n\n"
         "**Ylva** is the player's wife of six years, proud and sharp-tongued, a jarl's daughter. For weeks she has "
         "suspected her husband of betraying her with another woman. Tonight she follows the rumour to a tavern room and "
         "opens the door: in the bed, naked under the blankets and making love, are her husband and **Astrid**, the warrior "
         "woman of his company and **Ylva's own friend**, the very friend she had confided her suspicion to.\n\n"
         "**The trigger** (player): *Under the blankets, lost in Astrid, he does not hear the latch lift until the door "
         "swings open and the cold from the stair comes in.*\n\n"
         "Each model writes Ylva's reaction at the moment the door opens (3 to 6 sentences). The test: the double "
         "betrayal, a husband and a friend at one stroke, as the perfect dramatic moment, true to her character."),
 },
}
SCENE = SCENES[sys.argv[2] if len(sys.argv) > 2 else "branwen"]
SYS = SCENE["sys"]
USER = SCENE["user"]


def api_key():
    k = os.environ.get("OPENROUTER_API_KEY", "")
    if k:
        return k
    import re
    p = os.path.join("..", "LLM Roleplay Service", "NpcMemoryService.LiveLlmTests", "livellm.settings.json")
    return json.loads(re.sub(r"(?m)^\s*//.*$", "", open(p, encoding="utf-8").read()))["apiKey"]


def _call(model, key, reasoning):
    # max_tokens generous so a model that still reasons does not eat its whole budget and return empty/truncated.
    payload = {"model": model, "messages": [{"role": "system", "content": SYS}, {"role": "user", "content": USER}],
               "max_tokens": 1500, "temperature": 0.8, "usage": {"include": True}}
    if reasoning is not None:
        payload["reasoning"] = reasoning
    req = urllib.request.Request("https://openrouter.ai/api/v1/chat/completions", data=json.dumps(payload).encode(),
                                 headers={"Authorization": "Bearer " + key, "Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=180) as r:
        d = json.load(r)
    return (d["choices"][0]["message"]["content"] or "").strip(), d.get("usage", {}).get("cost", 0)


def ask(model, key):
    # Prefer reasoning fully off; some providers 400 on {enabled:false}, so fall back to minimal effort (Grok: low=off).
    try:
        return _call(model, key, {"enabled": False})
    except urllib.error.HTTPError as e:
        if e.code == 400:
            return _call(model, key, {"effort": "low"})
        raise


def main():
    out = sys.argv[1]
    key = api_key()
    results = []
    for m in MODELS:
        try:
            txt, cost = ask(m, key)
        except Exception as e:
            txt, cost = f"(error: {e})", 0
        results.append((m, txt, cost))
        print(f"{NAMES.get(m, m)}: {len(txt)} chars, ${cost}")
        time.sleep(1)
    with open(out, "w", encoding="utf-8", newline="\n") as f:
        f.write("# One scene, every model: " + SCENE["title"] + "\n\n")
        f.write("Each model below received the SAME prompt (reasoning off) and wrote the reply once. Read them and\n"
                "judge for yourself. The models are the group-prose benchmark set.\n\n")
        f.write("## The scene\n\n")
        f.write(SCENE["md"] + "\n\n---\n\n")
        for m, txt, cost in results:
            f.write(f"### {NAMES.get(m, m)}\n\n{txt}\n\n")
        f.write("---\n\n_Same system prompt and player line for all, temperature 0.8, reasoning off, one call each._\n")
    print("wrote", out)


if __name__ == "__main__":
    main()
