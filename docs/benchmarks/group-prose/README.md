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

## Results

Grades are 0 to 10, graded blind side by side by Claude Opus. They are comparable only within one grading: when a model
is added, the whole set is graded again and this table is replaced, not appended to.
**Pertinence** = coherence (keeps to the sheets, the record and what was said; answers the line in front of it; keeps
secrets without lying). **Quality** = the mean of subtext, change, voices, consequence, repetition (10 = none) and
engagement. Cost is the prose model's own (lines + dramaturge), per ten-beat scene; the fixed part (about $0.12) and the
Grok fallback are given apart. Wait = seconds before each NPC line, judge and inner lives included.

| Model (reasoning) | Pertinence | Quality | Prose $/scene | Grok lines ($) | Wait mean / max (s) | Runs |
|---|---|---|---|---|---|---|
| DeepSeek V4.1 Flash (off) | not graded yet | not graded yet | 0.030 | 0 ($0) | 6.3 / 17.8 | 1 |

Transcripts: `transcripts/<date>_<model>_<reasoning>.md` (the simulator's own output, unchanged).
