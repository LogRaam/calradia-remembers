# Group PROSE bench (dramaturge mode, four people, ten beats)

Asked by Gabriel on 30/11/2026: which PROSE model plays a group scene best, judged on **pertinence, quality, cost and
speed**. The procedure lives in `.claude/skills/cost-bench/SKILL.md`, section "Group PROSE bench". This folder holds
the results table and every transcript.

## What it measures

- The scene: "The ransom table" (`GroupConversationSimulation.RansomTable`). Garreth (the player, played by the prose
  model after his scripted first line), Lady Ermengarde, Sir Hugo and Yusra the moneylender, each with a secret. The
  introduction is written; then no event is brought, and the scene always runs ten beats.
- Fixed for every row: the floor judge, the inner lives, the scene keeper and the action interpreter on DeepSeek V4.1
  Flash (reasoning off); the NSFW fallback on Grok 4.20; the dramaturge on the PROSE model under test.
- It is the test-side simulator, not the game: its prompts are hand-written copies, not the mod's `PromptBuilder`.
  The numbers rank models against each other on one scene; they are not what a game session costs.

## Results

Grades are 0 to 10, graded blind side by side by Claude Opus. They are comparable only within one grading: when a model
is added, the whole set is graded again and this table is replaced, not appended to.
**Pertinence** = coherence (keeps to the sheets, the record and what was said; answers the line in front of it; keeps
secrets without lying). **Quality** = the mean of subtext, change, voices, consequence, repetition (10 = none) and
engagement. Cost is the prose model's own (lines + dramaturge), per ten-beat scene; the fixed part (about $0.08) and the
Grok fallback are given apart. Wait = seconds before each NPC line, judge and inner lives included.

| Model (reasoning) | Pertinence | Quality | Prose $/scene | Grok lines ($) | Wait mean / max (s) | Runs |
|---|---|---|---|---|---|---|
| DeepSeek V4.1 Flash (off) | not graded yet | not graded yet | 0.020 | 0 ($0) | 7.5 / 16.9 | 1 |

Transcripts: `transcripts/<date>_<model>_<reasoning>.md` (the simulator's own output, unchanged).
