# Bayrak Avı · Design direction

## Concept: the putting green and the scorecard

A flag standing in a hole is a golf pin. The game already has holes, a flag that rises out of one,
tries that cost points, and a list of players with scores. So the app is built from two real objects:

- **The green**: the board. Holes are cups cut into a putting green, each covered by a numbered marker.
- **The scorecard**: everything around the board. Cream paper, ink, thin ruled lines, numbers in cells.
  Stats, the guess row, settings and the results list are all scorecard rows.

Swap test: remove the name and logo, and it still reads as "a flag in one of these holes, scored on a card".

Dial: ENERGY 2 / RHYTHM 2 / MOTION 2.

## Palette (60-30-10)

| Role | Token | Hex | Why |
|---|---|---|---|
| 60 Paper | `Paper` | #F2EDE0 | Scorecard stock. Light theme because the card is paper and the game is played in daylight. |
| 60 rules | `Rule` | #D9D1BC | Ruled lines between scorecard rows. Decorative, not text. |
| 30 Green | `Green` | #2F6B45 | The putting green. Only the board and its cups use it. |
| 30 green shades | `GreenDark` #24543A, `Cup` #14231A, `CupEdge` #0E1A13 | | Depth inside the green and the holes. |
| Marker | `Lid` #E6DECA, `LidEdge` #1B2420 | | Hole covers: paper discs with an ink ring, numbered like pin positions. |
| Ink | `Ink` | #1B2420 | Text and the primary button fill. 13.6:1 on paper. |
| Muted ink | `Muted` | #5B6359 | Secondary text. 5.3:1 on paper. |
| 10 Flag red | `Flag` | #B8261E | The single accent. The flag, the found moment, the leader's mark. Nothing else is red. 5.4:1 on paper. |

The primary action is ink, not accent. Red appears only where the flag is, so the eye goes to the flag.

## Typography

- **Fira Sans Condensed** SemiBold / Bold: titles, numbers, button labels. Condensed figures fit in scorecard cells
  and read like course signage. It covers Turkish and Cyrillic, which the 4 languages need.
- **Fira Sans** Regular: body text and rules.
- Labels in sentence case with normal letter spacing. No wide-tracked uppercase.
- Scale: 12 caption · 15 body · 18 row title · 28 screen title · 56 score.

## Shape and space

- Radii: 4 for cells, buttons and fields; 16 for the green only; circles for cups and markers.
- Outlines: 1.5px ink on interactive cells. No drop shadows, no glow, no blur.
- Spacing scale: 4 · 8 · 12 · 20 · 32.

## Motif

The scorecard row: a label on the left, a value in a boxed cell on the right, a ruled line under it.
It repeats in stats, the guess row, settings and results.

## Components

- `PrimaryButton`: ink fill, paper text, radius 4, height 48. One per screen.
- `SecondaryButton`: paper fill, ink 1.5px outline.
- `TextButton`: ink text, underlined, no box. Menu items and Back.
- `Cell`: square ink-outlined cell (guess choices, difficulty, rounds). Selected = ink fill, paper text.
- `ScoreRow`: label · value cell · rule. Results rows add rank, name and time.
- `Green`: board with cups and markers.

## Screens

- **Menu**: title in large ink type, the green with one raised flag under it, menu as a column of text buttons,
  "Oyuna başla" as the only filled button.
- **Game**: scorecard header (player, round), a big prize number as the focal point with tries and time as
  small cells beside it, the green, the guess row as numbered cells.
- **Result**: the score stamped big; red only when the flag was found and the score is positive.
- **Results**: a real scorecard table: rank, name, games, time, score; ruled rows; the leader gets a red flag mark.
- **Settings / Rules / Developers**: scorecard rows on paper, no floating card.

## Motion (purpose)

- Marker wobble at round start: shows the flag has been hidden again.
- Marker slides off, flag rises: the reveal is the game's moment.
- Guess row nudges once at round start: the guess must be made before the first marker.
- Confetti only on a new record. No loops.
