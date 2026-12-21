# Design gaps

> Companion to `DESIGN.md`: what is still missing or wrong in 2.0.0. The first
> version of this file listed what the game lacked before the day loop, the screens, the
> saves, the story, the sound and the tutorial were built. Those are all in the game now.

## By rubric category

| # | Category | State in 2.0.0 |
|---|---|---|
| 1 | Gameplay and mechanics | Built: a 0 to 100 flask made by hand decides the afternoon's fight |
| 2 | Story | Built: animated scenes and a sixteen-page illustrated diary |
| 3 | Assets | Rendered from Quaternius's CC0 packs, with the small parts the packs lack made here (`redesign/credits.md`); effects and voices are synthesised. The music was generated with Google's generative AI |
| 4 | Size and levels | Built: five roads, four guardian fights |
| 5 | Physics | Built: every bench, the thrown flasks, knockback, ice and bog |
| 6 | Usability | Built: spotlight tutorial, pause, save slots, settings |
| 7 | Sound and music | Built: a track per moment, effects, Animalese voices |
| 8 | AI | Built: utility AI for the fighters, a scored state machine for the guardians |

## Open

- **The new fighter movement** has been measured by the test suites, not judged by hand in a long play.
- **The Caverns' ask is on the safe side.** Two fighters with Okay flasks can still sometimes win it.
- **The guardian's ward blocks the wrong element.** Heavy Fire damage raises a Water ward, so
  Fire still lands in full, and a fighter carrying Water stops throwing until it ends.
- **The AI never chooses a flask.** Each fighter carries one kind, so it only picks a target.
- **Unused inputs.** Cluster size and closing speed are worked out for every throw and no
  consideration scores them. Throws are not aimed ahead of a moving monster.
- **The AI's reasoning is not shown.** `LastBreakdown` is filled, but no screen reads it, and
  the "AI thinking" setting does nothing.
- **Text size** is read from the settings and no screen sets it.
- **The boss sketch** that was to grow in the diary is not built.
- **The installer** script has not been run on a clean PC. Releases are a zip and a tar.gz.
- **The music is not self-made.** It is credited as AI-generated; check what the course allows.
