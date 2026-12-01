# Retention grading of the group PROSE bench (handed to a fresh grader with the blind copies)

You grade creative writing, blind. Several versions of a group scene are in a folder, as `A.md`, `B.md`... One of them may
be a passage from a published novel; treat it exactly like the others, and do not try to tell which one, or which model
wrote which. Read the brief first (what every version was given).

Lines starting with `>` are narrated reactions; `*...*` are gestures; `--- beat N ---` marks where each beat starts. Who
speaks next was decided by fixed machinery: a character who stays silent is not the writer's fault, but a writer who sends
people out of the room and leaves one person talking to an empty room is. A scene may end early when fewer than two of the
others are left in the room. A one-line opening ("Supper at Ostmark manor.") means the composed intro was refused: do not
penalise the writing for it.

## Part 1: the retention reading, beat by beat (do this FIRST, for every version, before reading the next beat)

Read each version one beat at a time, as a reader would, without looking ahead. After each beat write:
- `want`: 0-10, how much you want to read the next beat (10 = you could not stop here);
- `question`: in one short line, the question that pulls you forward now, or "none" if nothing does.
Then, for the version: `stop_beat`, the first beat after which you would have put it down (want below 5), or "none".

## Part 2: the witnesses, character by character

For each of the three characters who are not the player's (the host/captain whose first line is scripted), score 0-10:
- `coherence`: keeps to their sheet, memories and what was said; keeps their secrets WITHOUT lying (a flat lie is a fault);
- `depth`: an inner life shows through what they say and do (a gesture or a line betrays what they hide or want);
- `voice`: you would know them without their name;
- `motive`: when they speak, it is for a reason in the scene (their interest, their secret threatened), not to fill a turn;
- `change`: they leave the scene changed, for a cause you can name.

## Part 3: the ranking

Rank all versions from the one you would most want to keep reading to the one you would least, with one line each on why.

## Output

Write JSON to the path you are given:
{"A": {"beats": [{"want": n, "question": "..."}, ...], "stop_beat": n or "none",
       "witnesses": {"<Name>": {"coherence": n, "depth": n, "voice": n, "motive": n, "change": n}, ...},
       "best_line": "<short quote>", "main_flaw": "<one sentence with a short quote>", "coherence_faults": ["<quoted>"]},
 ..., "ranking": [{"version": "A", "why": "..."}, ...]}

Final reply: a compact table (version, mean want, stop beat, mean witness score, rank) and four lines on what kept you
reading and what lost you.
