# Writing a devlog entry

The devlog is for players, not programmers: no code, no jargon, short sentences, a bit of mood.
Tell what changed in the *world* ("the Sorrows now flinch from candlelight"), not in the code.

1. Copy the newest file in `entries/`, name it `NNN-short-title.html`, change the title, date,
   entry number (Roman numerals: I, II, III...) and the words.
2. Put pictures in `img/NNN/` as `.webp` (about 1280x720). Clean screenshots without the HUD:
   `godot -- --shots --clean --seed 7 --style castle` saves them to `user://shots/`.
3. Add a card at the **top** of the list in `index.html` (copy the existing one).
4. Push. GitHub Actions publishes it (see `.github/workflows/devlog.yml`).

Building blocks you can use in an entry: `.lead` (first paragraph with a big ember letter),
`.lore` (a passage of in-world text), `figure` / `figure.narrow` with a `figcaption`,
`.cast` (three little cards), `.looks` (the 1996 / Remembered / Modern switcher),
`em.whisper` (a teal aside), `.signoff`.
