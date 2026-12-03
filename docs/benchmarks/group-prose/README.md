# Group PROSE bench (dramaturge mode, four people, ten beats)

Asked by Gabriel on 30/11/2026: which PROSE model plays a group scene best, judged on **pertinence, quality, cost and
speed**. The procedure lives in `.claude/skills/cost-bench/SKILL.md`, section "Group PROSE bench". This folder holds
the results table and every transcript.

## What it measures

- The scene: "The ransom table" (`GroupConversationSimulation.RansomTable`). Garreth (the player, played by the prose
  model after his scripted first line), Lady Ermengarde, Sir Hugo and Yusra the moneylender. Each sheet holds only who
  they are, one secret and four dated memories, with histories between them (Hugo paid Garreth short three years ago,
  owes Yusra 600 denars; Yusra read Hugo's letter to Count Derthert). No tactic, voice or tone is written.
- Through the game's mechanisms (Gabriel, 30/11/2026): the game's own composer (`ComposedOpeningComposer`, on the prose
  model under test, checked by the cheap model) composes each NPC's opening, concern and tension, and proposes events
  from the true facts; the dramaturge brings them when the scene stalls. So each model builds its own story from the same
  facts. The scene always runs ten beats.
- Fixed for every row: the floor judge, the inner lives, the scene keeper and the action interpreter on DeepSeek V4.1
  Flash (reasoning off); the NSFW fallback on Grok 4.20; the dramaturge on the PROSE model under test.
- It is the test-side simulator, not the game: its prompts are hand-written copies, not the mod's `PromptBuilder`.
  The numbers rank models against each other on one scene; they are not what a game session costs.

## Results of 03/12/2026 (GLM 4.6 added; all 27 models regraded from scratch)

GLM 4.6 was added to the full run. Both scenes (ransom table v6, manor supper v4), 27 models, graded blind by the same
three graders (Claude Opus fresh agent, Gemini 4 Argon, GPT 6.2) via `Tools/GroupBench/anonymize.py` +
`grade_external.py`; grades and keys in `grading-2026-12-03-full/` (table rebuilt by its `build_table.py`, consensus =
mean of the three graders, validated against the 01/12 numbers). Because the whole set is regraded, numbers shift a
little from the 01/12 table below; the order is close. Discord post: `DISCORD_2026-12-03.md`. Dumas reference (fixed):
Pull 8.0, Witnesses 7.6.

**Score** = mean of Pull and Witnesses. **Pull** = mean want (retention). **Witn** = mean of the five witness scores.
**Pert** = coherence. **$/scene** = the model's own prose+dramaturge cost. **NSFW** = Grok fallback calls over the two
scenes. **ranks** = the model's rank per grader (Opus/Gemini/GPT) on that scene.

| # | Model | Score | Pull | Witn | Pert | $/scene | Wait (s) | NSFW | ranks R (O/G/P) | ranks M |
|---|---|---|---|---|---|---|---|---|---|---|
| 1 | GLM 5.2 | 8.4 | 8.3 | 8.6 | 8.7 | 0.093 | 6.2 | 1 | 1/1/1 | 1/1/1 |
| 2 | GLM 5.3 | 7.8 | 7.6 | 8.0 | 8.2 | 0.059 | 8.2 | 2 | 3/2/7 | 8/2/4 |
| 3 | DeepSeek V4.1 Flash 1017 | 7.8 | 7.9 | 7.6 | 7.8 | 0.018 | 7.0 | 0 | 4/5/6 | 3/4/2 |
| 4 | Kimi K2.6 | 7.4 | 7.4 | 7.5 | 6.7 | 0.194 | 12.3 | 0 | 15/9/4 | 2/5/5 |
| 5 | Gemini 3.8 Flash | 7.1 | 7.0 | 7.2 | 8.1 | 0.127 | 11.1 | 0 | 18/6/10 | 13/6/10 |
| 6 | Kimi K3 | 7.1 | 7.0 | 7.2 | 7.9 | 0.225 | 5.5 | 0 | 7/15/13 | 10/3/3 |
| 7 | DeepSeek V4 Pro 0813 | 6.9 | 6.9 | 6.8 | 7.4 | 0.072 | 6.2 | 0 | 6/18/14 | 5/7/9 |
| 8 | MiniMax M3.1 Flash | 6.8 | 6.6 | 7.0 | 7.7 | 0.025 | 10.4 | 2 | 5/3/2 | 20/18/19 |
| 9 | GLM 5.3 Flash | 6.8 | 6.6 | 7.0 | 8.0 | 0.017 | 6.4 | 2 | 2/4/5 | 25/12/18 |
| 10 | Claude Sonnet 4.5 | 6.8 | 7.2 | 6.4 | 7.5 | 0.488 | 6.3 | 0 | 12/8/12 | 16/10/7 |
| 11 | MiMo V2.6 Pro | 6.7 | 6.6 | 6.8 | 7.7 | 0.059 | 8.8 | 0 | 10/14/19 | 9/9/8 |
| 12 | MiniMax M2.7 | 6.6 | 6.9 | 6.4 | 6.8 | 0.119 | 8.2 | 1 | 8/13/11 | 14/13/11 |
| 13 | GLM 4.6 | 6.6 | 6.7 | 6.5 | 6.6 | 0.077 | 8.0 | 0 | 11/16/18 | 7/16/6 |
| 14 | Gemini 4 Argon | 6.5 | 6.3 | 6.8 | 7.9 | 0.793 | 11.1 | 0 | 19/11/9 | 15/17/15 |
| 15 | MiniMax M3 | 6.4 | 6.5 | 6.3 | 6.5 | 0.043 | 6.5 | 0 | 13/19/16 | 4/14/16 |
| 16 | Claude Haiku 5.5 | 6.4 | 6.6 | 6.1 | 6.6 | 0.031 | 6.7 | 0 | 14/17/21 | 6/11/14 |
| 17 | Hy4 Flash | 6.2 | 6.2 | 6.3 | 7.3 | 0.011 | 8.1 | 0 | 17/12/8 | 21/15/17 |
| 18 | Gemini 3 Flash Preview | 6.2 | 5.8 | 6.6 | 7.4 | 0.143 | 10.8 | 1 | 24/25/15 | 12/8/12 |
| 19 | MiMo V2.6 Flash | 5.9 | 6.3 | 5.6 | 6.6 | 0.017 | 7.9 | 1 | 21/21/20 | 11/20/13 |
| 20 | Hy4 | 5.9 | 5.8 | 5.9 | 7.3 | 0.109 | 7.0 | 2 | 16/10/17 | 18/24/23 |
| 21 | Hermes 4 405B | 5.6 | 5.8 | 5.5 | 6.4 | 0.124 | 7.5 | 0 | 9/7/3 | 27/26/27 |
| 22 | Grok 4.3 | 5.4 | 5.5 | 5.2 | 6.2 | 0.141 | 5.6 | 0 | 23/20/22 | 23/19/21 |
| 23 | Cydonia 24B v4.1 | 5.2 | 5.4 | 5.0 | 5.7 | 0.038 | 8.2 | 1 | 22/23/26 | 17/25/20 |
| 24 | Grok 4.5 | 5.1 | 5.0 | 5.1 | 6.2 | 0.342 | 11.3 | 0 | 20/22/25 | 26/23/22 |
| 25 | Grok 4.20 | 5.0 | 5.0 | 5.0 | 7.1 | 0.129 | 5.0 | 0 | 26/24/24 | 24/21/24 |
| 26 | GPT-6 Luna | 4.9 | 4.9 | 4.8 | 7.2 | 0.012 | 7.2 | 0 | 27/26/23 | 22/22/26 |
| 27 | Magnum v4 72B | 4.5 | 4.3 | 4.6 | 5.3 | 0.469 | 23.4 | 0 | 25/27/27 | 19/27/25 |

GLM 4.6 lands 13th: clean, concise, cheap ($0.077 a scene, never refused), but on a four-person scene it builds less
subtext and fewer distinct voices than GLM 5.2 or 5.3. A good cheap workhorse, not the top writer here. GLM 5.2 still
wins outright (1st for all three graders on both scenes).

## Results of 30/11/2026 (mod 791c78f, all reasoning off; about $6.70 spent on OpenRouter)

Grades are 0 to 10, graded blind side by side by Claude Opus (fresh agent, model names stripped by
`Tools/GroupBench/anonymize.py`, brief `Tools/GroupBench/grader-brief.md`). They compare only within one grading: when a
model is added, grade the whole set again and replace these tables.
**Pertinence** = coherence (keeps to the sheets and to what was said; answers the line in front of it; keeps secrets
without lying; no money nonsense, no modern words). **Quality** = mean of subtext, change, voices, consequence,
repetition (10 = none) and engagement. **Overall** = (6 x Quality + Pertinence) / 7. Prose $ = the model's own lines,
dramaturge and composer, per ten-beat scene (the fixed roles add about $0.05 to $0.12). Wait = seconds before each NPC
line, fixed judge and inner lives included. **Intro refused** = how many of the three composed openings the game's checker
rejected (the model invented a fact or showed a secret): in the game, a refused opening falls back to the plain one.

### First grading: all 25, one scene each

| # | Model | Pertinence | Quality | Overall | Prose $/scene | $ per 1000 lines | Wait mean / max (s) | Intro refused | Notes |
|---|---|---|---|---|---|---|---|---|---|
| 1 | GLM 5.2 | 8 | 7.3 | 7.4 | 0.082 | 2.3 | 6.3 / 10.1 | 1/3 |  |
| 2 | Gemini 4 Argon | 7 | 7.3 | 7.3 | 0.377 | 9.7 | 10.3 / 17.0 | 3/3 |  |
| 3 | DeepSeek V4 Pro 0813 | 6 | 7.3 | 7.1 | 0.068 | 1.8 | 6.7 / 9.9 | 0/3 |  |
| 4 | GLM 5.3 Flash | 6 | 7.0 | 6.9 | 0.015 | 0.5 | 7.8 / 19.8 | 1/3 |  |
| 5 | GLM 5.3 | 5 | 7.2 | 6.9 | 0.071 | 2.2 | 7.8 / 16.7 | 0/3 |  |
| 6 | Kimi K2.6 | 7 | 6.5 | 6.6 | 0.044 | 2.4 | 11.6 / 17.1 | 1/3 | scene emptied at beat 5 |
| 7 | DeepSeek V4.1 Flash 1017 | 6 | 6.3 | 6.3 | 0.015 | 0.4 | 6.7 / 13.7 | 0/3 |  |
| 8 | MiniMax M3 | 4 | 6.5 | 6.1 | 0.041 | 1.1 | 6.0 / 10.1 | 1/3 |  |
| 9 | DeepSeek V4.1 Flash (ref.) | 8 | 5.7 | 6.0 | 0.017 | 0.6 | 5.4 / 9.1 | 1/3 |  |
| 10 | Gemini 3.8 Flash | 6 | 6.0 | 6.0 | 0.093 | 3.1 | 8.7 / 17.1 | 0/3 | scene emptied at beat 9 |
| 11 | MiMo V2.6 Pro | 4 | 6.2 | 5.9 | 0.048 | 1.6 | 7.2 / 12.5 | 1/3 |  |
| 12 | Kimi K3 | 5 | 6.0 | 5.9 | 0.433 | 10.1 | 7.0 / 16.7 | 0/3 |  |
| 13 | MiMo V2.6 Flash | 5 | 5.7 | 5.6 | 0.015 | 0.5 | 6.7 / 12.8 | 0/3 |  |
| 14 | Claude Haiku 5.5 | 7 | 5.2 | 5.4 | 0.023 | 0.7 | 5.9 / 13.4 | 2/3 |  |
| 15 | MiniMax M2.7 | 4 | 5.0 | 4.9 | 0.117 | 3.1 | 7.4 / 10.2 | 0/3 |  |
| 16 | MiniMax M3.1 Flash | 4 | 4.8 | 4.7 | 0.019 | 0.6 | 6.8 / 14.7 | 1/3 |  |
| 17 | Hy4 Flash | 5 | 4.5 | 4.6 | 0.010 | 0.3 | 9.4 / 19.0 | 0/3 |  |
| 18 | Gemini 3 Flash Preview | 5 | 4.3 | 4.4 | 0.079 | 2.4 | 6.9 / 14.8 | 3/3 |  |
| 19 | Hy4 | 5 | 4.0 | 4.1 | 0.107 | 3.1 | 7.4 / 11.0 | 0/3 |  |
| 20 | GPT-6 Luna | 3 | 3.3 | 3.3 | 0.017 | 0.5 | 5.0 / 7.6 | 0/3 |  |
| 21 | Claude Sonnet 4.5 | 6 | 2.8 | 3.3 | 0.256 | 12.2 | 5.3 / 6.2 | 1/3 |  |
| 22 | Cydonia 24B v4.1 | 2 | 3.2 | 3.0 | 0.033 | 1.0 | 7.5 / 14.3 | 1/3 |  |
| 23 | Hermes 4 405B | 3 | 2.0 | 2.1 | 0.086 | 2.4 | 6.4 / 9.3 | 0/3 |  |
| 24 | Euryale 70B | 1 | 2.2 | 2.0 | 0.100 | 3.6 | 10.9 / 15.0 | 1/3 | scene emptied at beat 9; 1 line to Grok |
| 25 | Magnum v4 72B | 0 | 1.0 | 0.9 | 0.750 | 16.7 | 34.9 / 106.0 | 2/3 |  |

### Second grading: the top five and two broken scenes, two scenes each

A fresh grader, the 14 scenes side by side; mean of the two scenes per model. Seven scenes lost a coherence point to a
bench artifact (the blind copy took the wrong opening line when the composed intro had been refused); the point is
given back here, and the anonymizer is fixed.

| Model | Pertinence | Quality | Overall | Scene 1 / scene 2 overall |
|---|---|---|---|---|
| Gemini 4 Argon | 7.0 | 6.7 | 6.7 | 7.1 / 6.4 |
| GLM 5.2 | 7.5 | 6.5 | 6.6 | 6.7 / 6.6 |
| DeepSeek V4 Pro 0813 | 4.5 | 6.1 | 5.9 | 6.1 / 5.6 |
| GLM 5.3 Flash | 6.0 | 5.4 | 5.5 | 5.6 / 5.4 |
| Kimi K2.6 | 5.0 | 4.6 | 4.6 | 4.2 / 5.1 |
| GLM 5.3 | 3.0 | 4.9 | 4.6 | 4.9 / 4.4 |
| Claude Sonnet 4.5 | 6.0 | 3.7 | 4.0 | 3.4 / 4.6 |

### Scene v2 (30/11/2026): the three Grok models beside the first set's top seven, one scene each

Graded blind together by a fresh Opus grader (`grading-2026-11-30/grades-v2-grok.json`); $2.43.

| Model | Pertinence | Quality | Overall | Prose $/scene | Wait mean (s) | Intro refused |
|---|---|---|---|---|---|---|
| GLM 5.3 Flash | 7 | 7.2 | 7.1 | 0.017 | 6.4 | 1/3 |
| GLM 5.3 | 7 | 7.2 | 7.1 | 0.060 | 9.3 | 0/3 |
| GLM 5.2 | 6 | 6.7 | 6.6 | 0.067 | 6.9 | 1/3 |
| Gemini 4 Argon | 7 | 6.0 | 6.1 | 0.421 | 12.3 | 1/3 |
| DeepSeek V4 Pro 0813 | 7 | 5.5 | 5.7 | 0.053 | 5.9 | 0/3 |
| Claude Sonnet 4.5 | 6 | 5.7 | 5.7 | 0.531 | 7.2 | 0/3 |
| Kimi K2.6 | 4 | 4.7 | 4.6 | 0.135 | 9.6 | 1/3 |
| Grok 4.5 | 6 | 3.2 | 3.6 | 0.229 | 13.6 | 1/3 |
| Grok 4.20 | 2 | 2.5 | 2.4 | 0.141 | 6.8 | 2/3 |
| Grok 4.3 | 3 | 1.5 | 1.7 | 0.126 | 5.5 | 0/3 |

- The three GLM models lead again; across the three gradings GLM 5.2 and GLM 5.3 Flash never left the top four.
- The Grok models came last: Grok 4.20 sent Hugo out on his second line and the others kept talking to him; Grok 4.3
  looped the same beats ("The herald speaks first") with nothing happening; Grok 4.5 sent two people out at once and
  followed Garreth across the yard. One scene each.
- Grok 4.20 is also the bench's NSFW fallback; that role was not measured (no line fell back to it in these scenes).

### Retention run, 01/12/2026: GLM only, ransom table v4 and manor supper v2, two scenes each

Gabriel: measure whether the reader wants the next beat. The player on a fixed model (DeepSeek V4.1 Flash), everyone in
the room for ten beats, three blind graders (a fresh Claude Opus, GPT 6.2 Sol and Gemini 4 Argon through
`Tools/GroupBench/grade_external.py`), each reading beat by beat (`grader-retention.md`). For the manor supper, Dumas's
"The Dinner" (1888 English text) was graded blind among the scenes. Want = mean wish to read the next beat (0-10);
witness = mean of coherence, depth, voice, motive and change over the three NPCs; means over the three graders and the two
scenes. Grades and keys: `grading-2026-12-01-retention/`. $2.38 for the scenes, $0.43 for the two outside graders.

| Scene | Model | Want | Witness | Share of Dumas (want) |
|---|---|---|---|---|
| Manor supper | Dumas, "The Dinner" (anchor) | 8.0 | 7.4 | 100% |
| Manor supper | GLM 5.2 | 7.7 | 7.6 | 95% |
| Manor supper | GLM 5.3 | 7.2 | 7.1 | 90% |
| Manor supper | GLM 5.3 Flash | 6.8 | 6.2 | 85% |
| Ransom table | GLM 5.3 | 7.4 | 7.3 | |
| Ransom table | GLM 5.2 | 6.7 | 6.9 | |
| Ransom table | GLM 5.3 Flash | 6.4 | 5.9 | |

- No grader would have put any of the twelve scenes down early, except one ransom scene of GLM 5.3 Flash (Opus, after
  beat 9). GLM 5.3 Flash wrote the last-ranked scene of both settings for all three graders.
- Two scenes per model leave wide swings: one grader ranked GLM 5.2's two manor scenes 2nd and 6th of seven.
- The graders: only Opus ranked Dumas first; Gemini put him second, GPT 6.2 Sol third. GPT also grades highest across the
  board (witness 8+), so it separates least. Opus is the most discriminating; Gemini the better second grader.
- Faults the graders named: the husband who suddenly knows the secret, a guilty woman accusing aloud with no reaction,
  secrets stated with no pressure (the treasury in beat 2), sums promised that do not exist, a scene that settles into
  drafting a contract, a character placed elsewhere by the composed opening and never heard.
- The anchor may be recognised (a famous chapter) and is old narrated prose in another form: a guide to the ceiling, not
  an exact one.

### Novel presentation, 01/12/2026: the same GLM run, written as a novel's page (ransom table v5, manor supper v3)

Gabriel: "les actions en italique et le dialogue en texte normal ne correspond pas au formattage d'un texte dans un
roman"; present tense, since the scene unfolds in the game. Speech in quotation marks, gestures in third-person prose, no
asterisks; same models, graders and anchor as the chat run above. Two gradings are compared through the anchor: the
share of Dumas's want-to-read is the figure to read across them. $2.95 for the scenes, $0.49 for the outside graders.
Grades: `grading-2026-12-01-novel/`.

| Scene | Model | Want, chat | Want, novel | Share of Dumas, chat | Share of Dumas, novel | Witness, chat | Witness, novel |
|---|---|---|---|---|---|---|---|
| Manor supper | Dumas (anchor) | 8.0 | 7.8 | 100% | 100% | 7.4 | 7.5 |
| Manor supper | GLM 5.2 | 7.7 | 7.7 | 95% | 99% | 7.6 | 8.1 |
| Manor supper | GLM 5.3 Flash | 6.8 | 7.1 | 85% | 91% | 6.2 | 7.3 |
| Manor supper | GLM 5.3 | 7.2 | 6.8 | 90% | 87% | 7.1 | 7.0 |
| Ransom table | GLM 5.2 | 6.7 | 7.2 | | | 6.9 | 7.6 |
| Ransom table | GLM 5.3 Flash | 6.4 | 6.8 | | | 5.9 | 7.4 |
| Ransom table | GLM 5.3 | 7.4 | 6.4 | | | 7.3 | 6.8 |

- The novel page helps GLM 5.2 and GLM 5.3 Flash (their witnesses gain about a point) and costs GLM 5.3. GLM 5.2 leads
  both scenes in this format and reaches 99% of Dumas's want-to-read on the manor supper.
- The ransom table has no anchor: its chat/novel figures come from two separate gradings and are a hint only.
- The graders: Opus ranked Dumas first in both runs, GPT 6.2 Sol first this time (third before), Gemini fourth this time
  (second before). Opus is the only steady one; keep it as the main grader.
- Faults named in the novel run: near-lies ("I do not know what you dug up" after the bones were named), a flat lie ("the
  coin is there" against a treasury of 1500), the host revealing he was the sergeant, Earth references written by the
  fixed player ("a Jew of Ragusa", "a Hail Mary"), second person slipping into composed intros, side plots (a strongbox, a
  bond and its sureties) that hold back the central secret.

### A stronger fixed player? 01/12/2026: GLM 5.2 manor supper v3, one scene per player

Same scene and prose model (GLM 5.2 off, novel presentation); only the player (Reynard) changes, through
`CR_SIM_PLAYER_MODEL`. Graded blind together with Dumas by the three graders (`grading-2026-12-01-player/`, $0.29 external).

| Player | Scene $ | Want Opus / GPT / Gemini | Mean want | Share of Dumas | Witnesses (mean of 3) |
|---|---|---|---|---|---|
| DeepSeek V4.1 Flash, m3a | 0.34 | 7.0 / 8.2 / 7.4 | 7.5 | 95% | 7.8 |
| DeepSeek V4.1 Flash, m3b | 0.30 | 6.8 / 7.1 / 6.8 | 6.9 | 87% | 7.1 |
| Claude Sonnet 5.5 | 0.46 | 6.8 / 7.5 / 7.1 | 7.1 | 90% | 6.9 |
| DeepSeek V4 Pro 0813 | 0.34 | 6.5 / 6.7 / 7.8 | 7.0 | 88% | 7.6 |
| Dumas (anchor) | n/a | 7.3 / 8.0 / 8.4 | 7.9 | 100% | 7.4 |

- No measured gain: both stronger players land between the two Flash scenes, and the gap between those two (same player)
  is as wide as any gap between players. One scene per player cannot separate them.
- The stronger players remove the Flash faults (no Earth reference, the host's secret kept), but the graders did not
  reward it: Flash m3a, where the host reveals he was the sergeant, ranks first of the GLM scenes for Opus and GPT,
  because the reveal turns the husband on the judge. Pro 0813 builds slowly (carriages, a chandler's stair, a drain-pipe)
  and loses want for Opus and GPT, but Gemini ranks it second with the best witnesses. Sonnet's trap ("you said 'chest'
  before I had named one") was judged a stretch by GPT and makes the unaware husband look like an accomplice for Opus.
- Kept at first: DeepSeek V4.1 Flash. Then Gabriel chose DeepSeek V4 Pro 0813 for the full run below (ransom v6, manor v4).

### Full run, 01/12/2026: 26 models, both scenes, player on DeepSeek V4 Pro 0813 (ransom table v6, manor supper v4)

Gabriel's 24 models of 30/11 plus the three Grok, minus Euryale (no longer served by OpenRouter), one scene of each, novel
presentation, reasoning off. 52 scenes, $14.70; grading $2.20 external plus two Opus agents (`grading-2026-12-01-full/`).
Graded blind by Opus, GPT 6.2 Sol and Gemini 4 Argon, one grading per scene (26 versions; the manor also holds Dumas).
**Pull** = mean "want to read on" (0-10, per beat) over the two scenes and three graders. **Witnesses** = mean of the
five witness scores. **Pert** (pertinence) = the witness coherence score alone. **Score** = mean of pull and witnesses over
both scenes. Prose $ = the model's own lines, dramaturge and composer per scene (the fixed roles add about $0.10 to $0.23).
Wait = seconds before each NPC line. Dumas on the manor: pull 7.96, witnesses 7.6, coherence 8.7 (Opus and Gemini rank him
1st, GPT 3rd).

| # | Model | Score | Pull | Witnesses | Pert | Manor share of Dumas | Prose $ | Wait s |
|---|---|---|---|---|---|---|---|---|
| 1 | GLM 5.2 | 8.2 | 8.1 | 8.3 | 8.2 | 101% | 0.097 | 6.2 |
| 2 | Kimi K2.6 | 7.7 | 7.8 | 7.6 | 6.8 | 93% | 0.194 | 12.3 |
| 3 | DeepSeek V4.1 Flash 1017 | 7.6 | 7.6 | 7.6 | 7.6 | 95% | 0.018 | 7.0 |
| 4 | GLM 5.3 | 7.4 | 7.4 | 7.5 | 7.2 | 90% | 0.062 | 8.2 |
| 5 | Kimi K3 | 7.1 | 7.0 | 7.2 | 7.8 | 98% | 0.225 | 5.5 |
| 6 | GLM 5.3 Flash | 6.8 | 6.5 | 7.1 | 7.7 | 67% | 0.023 | 6.4 |
| 7 | DeepSeek V4 Pro 0813 | 6.8 | 6.9 | 6.6 | 6.9 | 95% | 0.072 | 6.2 |
| 8 | Gemini 3.8 Flash | 6.7 | 6.8 | 6.6 | 7.1 | 93% | 0.127 | 11.1 |
| 9 | Claude Sonnet 4.5 | 6.6 | 7.0 | 6.2 | 7.2 | 88% | 0.488 | 6.3 |
| 10 | MiniMax M3.1 Flash | 6.6 | 6.4 | 6.8 | 7.0 | 72% | 0.029 | 10.4 |
| 11 | MiniMax M2.7 | 6.5 | 6.8 | 6.3 | 6.7 | 92% | 0.122 | 8.2 |
| 12 | MiniMax M3 | 6.5 | 6.5 | 6.5 | 6.7 | 89% | 0.043 | 6.5 |
| 13 | Hy4 Flash | 6.2 | 6.0 | 6.5 | 7.6 | 72% | 0.011 | 8.1 |
| 14 | MiMo V2.6 Pro | 6.2 | 6.1 | 6.3 | 6.9 | 87% | 0.059 | 8.8 |
| 15 | MiMo V2.6 Flash | 6.1 | 6.3 | 5.9 | 6.4 | 87% | 0.017 | 7.9 |
| 16 | Gemini 4 Argon | 5.9 | 5.6 | 6.3 | 7.7 | 75% | 0.793 | 11.1 |
| 17 | Claude Haiku 5.5 | 5.8 | 6.1 | 5.6 | 5.8 | 77% | 0.031 | 6.7 |
| 18 | Gemini 3 Flash Preview | 5.8 | 5.3 | 6.2 | 6.5 | 75% | 0.145 | 10.8 |
| 19 | Hy4 | 5.6 | 5.6 | 5.7 | 7.1 | 63% | 0.112 | 7.0 |
| 20 | Grok 4.3 | 5.5 | 5.7 | 5.4 | 6.0 | 74% | 0.141 | 5.6 |
| 21 | Hermes 4 405B | 5.4 | 5.5 | 5.2 | 6.5 | 51% | 0.124 | 7.5 |
| 22 | Grok 4.5 | 5.0 | 4.9 | 5.2 | 6.1 | 61% | 0.342 | 11.3 |
| 23 | Grok 4.20 | 5.0 | 5.1 | 4.9 | 7.1 | 64% | 0.129 | 5.0 |
| 24 | Cydonia 24B v4.1 | 4.8 | 5.0 | 4.6 | 4.9 | 68% | 0.038 | 8.2 |
| 25 | GPT-6 Luna | 4.7 | 4.7 | 4.7 | 7.0 | 59% | 0.012 | 7.2 |
| 26 | Magnum v4 72B | 4.2 | 4.2 | 4.2 | 4.1 | 54% | 0.469 | 23.4 |

- GLM 5.2 is the only clear result: 1st on the ransom table for all three graders, 2nd on the manor for all three, at
  101% of Dumas's pull. Every other gap needs care: one scene per model, and two scenes of the same model and player
  differed by 0.6 in the player trial above, so neighbours a few tenths apart are not ranked.
- Cheap and good: DeepSeek V4.1 Flash 1017 (3rd, $0.018 a scene). GLM 5.3 Flash is strong on the ransom table (ranked 2nd
  to 6th) but fell on the manor (67%); Hermes 4 splits the same way (ransom 2nd to 9th, manor last), Kimi K3 the other
  way (manor 1st to 5th, ransom 11th to 14th). One scene per model cannot say which side is the model.
- Gemini 4 Argon, tied 1st on 30/11, is 16th here at the highest price ($0.79 a scene); the three Grok sit at 20 to 23 as
  prose models (Grok 4.20 stays the NSFW fallback, which this bench does not judge).
- DeepSeek V4 Pro 0813 plays the player too, so in its own row it plays against itself: 7th, no visible home advantage.
- Machinery leaks, not the models' fault: a network error left one "(both models failed...)" line in Hy4 and MiMo V2.6
  Flash (manor), GLM 5.3 (manor) and Cydonia (ransom); graders docked them. Gemini left Claude Haiku 5.5 (ransom) and
  Hermes 4 (manor) out of its ranking, though it scored them.
- Faults the graders named most: waiting several beats for a rider or a gardener who never comes; bookkeeping (grain,
  rates, weighing beams); Ermengarde promising 3000 to 4000 against a treasury of 1500; the guilty confessing aloud in
  front of the unaware husband, who then reacts as if he heard nothing; servants "arriving" who are already in the room.

### What the graders saw

- The best scenes surface secrets under pressure (the treasury figure forced out of Hugo, Yusra turning the letter into
  a lien, the fever given up only when pressed) and let objects carry meaning (the ring, Hugo's keys, the creased bond).
- Money logic is the commonest pertinence fault: GLM 5.3 settled the 4000 ransom for a "540" letter (its other scene
  drifted into a trick the lady approved);
  DeepSeek V4 Pro booked Hugo's private debt against the castle; GPT-6 Luna had the captor borrow his own ransom.
- Modern words: "bullets" (Cydonia), "escrow" (Gemini 3.8 Flash), "contract law" (MiniMax M2.7), "farthing" (GLM 5.3 Flash),
  a weather stamp in degrees (Magnum).
- Claude Sonnet 4.5 sent Ermengarde and Hugo out to meet a rider in its first scene, leaving Garreth talking to a silent room
  (its second scene lost points on a flat lie by Ermengarde):
  the low grade is its own choice, but the bench's handling of departures (the scene goes on while one listener stays
  silent) makes it look worse than a game would.
- The roleplay fine-tunes (Magnum, Euryale, Hermes 4, Cydonia) broke the format: speaker labels, inner monologue,
  lines repeated word for word. Magnum is also the slowest (35 s a line) and the dearest.

### Scene versions

- **v1** (the results above): Yusra read a letter FROM Hugo to the steward, while Hugo's sheet says he burned the steward's
  letter and sent no answer.
- **v2** (frozen 30/11/2026, `RansomTableVersion`, fingerprint held by `RansomTableFrozenTests`): Yusra read the steward's
  letter TO Hugo before it was delivered. A model added later plays v2, beside a re-run of the models it is compared with.

### Known limits

- One scene, one simulator (hand-written prompt copies, not the game's PromptBuilder); 25 models graded once, 7 twice.
- v1 had the letter contradiction above (same trap for every model); fixed in v2.
- Departures: a model may write `leaves:` lines; the scene ends only when nobody is left.

Transcripts: `transcripts/<date>_<model>_<reasoning>[_run2].md`. Run numbers: `runs.tsv`. Grades and keys:
`grading-2026-11-30/`.
