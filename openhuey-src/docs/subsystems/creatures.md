# The creatures

## Purpose

The house's lesser creatures, placed by the story (or scattered about Fiona's room by a count),
kept across rooms, coming after her. Two classes, as in the original (`src/game/creature.c`):

- **Spirits** (CreatureA, slots 0..6): a glow with a fading trail, bobbing in the air. Out of
  play until Fiona comes within its reach; then it comes after her - straight at her when it
  can, along a path when not, through doors off screen when she leaves. If it reaches her it
  vanishes in a burst of light with a noise (kind $D) the stalkers hear; if its time runs out
  first it fades away. Red ones also leave a noise where they go. While Fiona can't be reached
  (hiding, held) it hangs about near her. Holding item $8D (in the equipment's slot 3) keeps
  them away.
- **Homunculi** (CreatureB, slots 7..9; O_HMB/HMB_000): small walking figures that watch her,
  follow, grab her and can be struck (`scripts/creatures/homunculus.fs`).

The kind-$19 creature (an event character, `Kind25_*`) and room $4F's commands (the spirits that
vanish at a spot there) are separate. Kind $19's one use is the voice's figure in the telephone
call's movie (castle-1f-8, `voice-kind`): the movie moves it, and the cast loads it as an event
figure. Its class's own walking (creature.c's `cr19_*`) is reached by no room, so it isn't built.

The original's objects: the manager gCreatures (10 slots: `Creatures_*`), SceneGame +0x706480
(its resources, the story's +0x74 / +0x78: `SceneGame_PlaceCreature`,
`SceneGame_SetCreatureCount`, `SceneGame_RoomCreatures`), and each creature's own block
(+0x1540). Their state is kept across rooms in the progress (+0x878: 36 bytes a slot,
`CreatureA_Save`, `Creatures_Keep`).

## Actors

`creatures` (`scripts/creatures.fs`): the slots - placing, removing, keeping them in the
progress, the story's questions. Each creature is an actor of its own (`spirit` in
`scripts/creatures/spirit.fs`); it moves itself on the floor (a body: radius 1.5, height 16; it may
stand anywhere on the mesh - its paths keep off $40080, and put somewhere at random it keeps to
its floor of a split room) and draws its glow through the engine's particles (`spirit-new`: the six glows
and trail, the vanishing burst).

By name: the slots and how a creature moves (`creature-move`: free, about her, struck, holding
her) are in `messages.fs`, shared with Fiona, Hewie, the things and the story; the floor flags
the creatures mind are in `creatures/her.fs`; a spirit's kinds in `creatures/state.fs`; a
homunculus's states (`hstate#`), animations and sounds at the top of its file. The off-screen
trip record is a structure (`/trip`, `creatures/trip.fs`).

## API

| Message | Stack | Direction | Meaning |
|---|---|---|---|
| `creature-place` | `( room level tri kind reach which yaw -- )` | in, the story (0x8A) | A creature of `kind` (bit 7: a homunculus) in `room` on `tri`, on `level` (0 / 1: which floor of a split room; 2 both), coming when Fiona is within `reach` x 10 (0: at once); `which` -1 a free slot 0..5, else slot 6. Out of the room being played: no triangle. |
| `creatures-clear` | `( which -- )` | in, the story (0xCB) | 0 all, 1 slots 0..6, 2 slots 7..9: gone. |
| `creature-count` | `( n other -- )` | in, the story (0x99) | How many to scatter about the next rooms (other bit 7: homunculi). |
| `creature-doing` | `( slot room mode up -- )` | out, broadcast by each creature each frame | Where it is and its move mode (2: hanging about her) - for the story's 0x53 and 0x58. |
| `thing-blow` | `( damage yaw -- )` | in, from `things` | A magnesia's blow (in any room; taken once in play). |
| `creature-gone` | `( slot -- )` | out, to `creatures` | It has vanished or faded: its slot is free. |
| `exit-taken` / `entered-room` / `arrived` | | in (broadcasts) | Fiona leaving by an exit (they follow); a room coming in (back on the floor, in play or not). |

The story's words: `creature-place`, `creatures-clear`, `creature-count`, `creature-action?`
(0x53: one in this room in that move mode), `self-near-creature?` (0x58: touching one of 7..9).

## Rules (spirits: CreatureA_*)

**Kinds** (D_004164F0, 37 entries; the pattern behind them): $00..$11 blue, $12..$23 red, $24
blue (it comes after 61 frames, whatever her distance; it floats 9 lower). Within each colour
(k = kind mod 18): k >= 9 comes straight at her only when the way ends on her own triangle - the
others when it ends on any under her (`way-straight?`); its time is 1800
x 1 / 2 / 4 frames by (k mod 9) / 3, its speed 0.125 x (k mod 3 + 1).

**Set up** (CreatureA_Setup, _SetupKind): bob 0.5 / 0.05, fade $80, turning every 20 frames;
it gives up straight at her on another level after 60 tries (30 if straight-only). From its
progress slot when that one is in use: its time, reach, out, come.

**Coming** (CreatureA_FionaDistance): her distance across the floor; it comes once she is on
a triangle it reaches and within its reach (or reach 0, or kind $24 after 61 frames). Out
(sent after her off screen): its rest of 1800 x (1..4) frames runs down; then, still elsewhere,
it comes.

**Each frame** (CreatureA_Frame): its trail (three points in turn: its place 12 above its bob),
whether she holds $8D; thinking; bobbing; touching her; then its state:
- not come: idle (holding $8D: its fade state);
- in the room being played: its time up - it fades away (a sound $8C); else on;
- elsewhere: its time up - gone; else travelling.

**Thinking** (CreatureA_Think): elsewhere - out of play, travelling once come, else idle. In her
room: not come - idle (on its triangle's centre the first time); come - its time runs; she
can't be reached (state flag 9, or her mode 3) - hanging about her (move mode 2), unless she
holds $8D; she hidden and busy - idle; else after a door it may use (CreatureA_FirstDoor) when
one leads her way, else after her (from afar with $8D only within 40).

**After her** (_StateAfterFiona, _StraightAtFiona): straight at her at its speed when her
triangle is reachable over its paths' mask ($40080 - coming for her, `reaches-her?` with no mask)
(not when she is held right by it); on another level it gives up after
its tries while within 2; on a triangle flagged $20000 that it can't cross it gives up at once
(its time ends); else along a path to her triangle.

**Hanging about** (_StateHangAbout): a spot 10..25 before or behind her, turned at random, on a
triangle not its own nor blocked ($04020028) - 17 tries - and it walks there; again when done.

**Touching her** (_Seen): come, she not hidden nor held, their bodies touching: a noise ($D, at
it), a burst of light 12 above it (red / blue) with a sound ($8B) unless in an event; it sinks
(0.1 faster each frame) to 12 below and fades 8 a frame; red ones then make a noise (3) at their
place, blue ones a level $80 noise in their room; gone.

**Following her out** (_FionaLeft, _Travel): awake in the room she leaves, on its side of the room
(its level; 2 either) with a path to her exit's far spot, it walks that off screen at half its
speed - its body moving in the room it was left in - and goes through her exit's door at the end;
nearer her exit than she is, through the door it last made for instead; already as near the door
as the far spot and straight to it, through at once (creatures/trip.fs, shared with the homunculi).
No way to her exit: its trip from that room, door by door - its route to her room, each leg's
length counted down at its speed (2/3 with company); at each door, through it if the way is
open, else that door marked closed and the trip ends. Into the room being played: at the exit's
spot, facing in. Only the first leg is at 2/3 (CreatureA_Travel clears its company as a leg
ends); while state flag $18 (`stalkers-stay`) is set it doesn't travel at all. (Before 0.2.50 it
counted the straight distance to her exit down, out of play.)

**Put at random** (CreatureA_PlaceRandom; in by a door with no spot, or placed with none): a
triangle not flagged 8, on its floor of a split room, its middle outside every exit's area
(`off-the-doors?`, creatures/trip.fs).

**Drawn** (CreatureA_Draw; GAME_FIX 32 x 32 cells): its core (cell $40,64: white, 2.5), its colour
(cell $A0,64: red / blue, 2.5 + its glow), three trail points fading and shrinking, its body
(cell $60,64, palette 3; vanishing: in its colour); all additive but the body; vanishing: only
the body. Layer $19.

**Kept** (CreatureA_Save, Creatures_Keep): each slot's state into the progress when the game is
saved and as rooms change; an empty slot cleared.

## Rules (homunculi: CreatureB_*)

**A homunculus** (slots 7..9; O_HMB/HMB_000, walking by its animations' root motion; a body 3 x
6, kept off triangles $04020028): kind $80.. (the story's `kind`; bit 7 set), its sight (`reach`
x 10), its heading, and - placed with a height (the story's `f`) - dropped from that high.
Strength by kind (D_0042C460): $80 5, $81 6, $82 7, the rest 5; its time out 9000 frames for
all. Kinds $88 / $89, not yet awake, walk anywhere (no blocked triangles; paths kept off $40080)
until they come to their spot (state $E, out of reach of blows on the way), then $04020028 again
(CreatureB_SetupKind, _StateWalkSpot). Put in the room being played with no triangle
(CreatureB_EnterRoom, Actor_TeleportRandom): a random triangle not of its mask's floor, on its
level (0 / 1: off the other half; else where both meet), off the exits' areas; state 0.

**Seeing her** (Actor_CanWalkBetween, mask 0 - in states 0 / 1, $10 and after her): straight from
it to her and back over $40080 and $4000 (the engine's `can-walk-between?`; the original's
corner cases left out). Noticing her or Hewie, its own mask (Actor_TriTo); straight at her, its
paths' mask.

**Waking** (_Distances, _Notices): resting, it notices Fiona on a triangle it reaches within its
sight, Hewie in its room on his within 30, a blow, or anything at all with no sight: a cry
(sound 1), and it is out in state $D (turn to her; $E for kinds $88 / $89: to its spot).
Dropped, it falls first (state $B: animation $1001, falling 0.085 faster each frame, a thud -
sound 5 - then up, $1800, a sound at frame 34) and wakes once it notices her.

**Its states** (+0x69 the wanted one, +0x62 the one running; each with its first animation):
- 0 / 1 **watching** her (idle 0 quiet / $1C00, a chatter - sound 2 - every 44 frames), turning to
  face her; every 150 frames with state flag 9 set - 9, her caught - $C, out of her sight - $10;
  in sight every 90 frames - 5 (or, having held off before, 7 or the other watch by a coin -
  never, as it is: settling clears that unless it has held her, and it settles as it holds off).
- 5 **after her** (walking, $200): flag 9 - 9; her caught - $C; she hidden or busy (no flag $A)
  - $F; across the divider - $12; her in move 4 / 3 - 7. Straight at her when it can (not on
  another level after 30 tries close by); within 10 on her triangle it grabs (3) - not when
  holding her before, nor her in move 8; else its path to her (re-planned; her triangle blocked
  - $A; no path and no way between - $10). At 40..80 from her, every 150 / 300 / 450 frames it
  settles to watch (0 or 1 by a coin).
- 7 / 9 / $A / $C / $10 **approaching** a spot by her (10 / 20 / 5 / 20 / 10 away): a spot 10..25
  before or behind her, turned at random, reachable and off its own triangle; turn to it within
  30 degrees, walk there; turn to her, then watch (0 or 1). Each holds while its reason does
  (flag 9, her off the mesh, her caught, out of sight), else back to 0 / 5.
- $D **turn to her** (within 20 degrees: 5); $E its **spot** (room $8F triangle $E; room $91 $D0 /
  $9F for kinds $88 / $89), then turn to her; $F **waiting** while she's hidden or busy (flag 9 -
  9; flag $A or her free - 5); $12 **held off** across the divider (idles 0 and $1C00 every 90
  frames, facing her; on her side again - 0).
- 3 **grabbing** her: a spot round her in turn - her side it is on (2 before or 2 behind her),
  the other, 2 right, 2 left - walked to (move 8; blocked: a request $C to her); with her held
  (her move 4, sub $12): turn to her, a sound (8), $1900; then sounds 9 and 4, $1901, chattering
  (9 every 35, 4 every 70 frames) while she's held; let go - $1902, the threat up 75, a noise
  ($80); at its end it leaves (4), never to grab again.
- 2 **hit** (a blow of kind 1, 2 or 4 - her shove, kick; Hewie's bite): facing the blow, $1001 from
  the front, $1000 from behind, a sound (3), its strength down by the damage; out of reach while
  it reels; no strength left - it leaves (4); else 30 frames, up ($1800, a sound at frame 34), 5.
- 4 **leaving**: $1801, out of reach, fading 2 a frame from $FF, a sound ($A) at frame 65; at its
  end gone, leaving a bubbling (64 bubbles and 32 drops welling up; at frame 100 a splat on the
  floor). Its time out off screen: gone the same way.

**At a door on its trip** (_Travel, at a leg's end or its walk's): held by someone, it waits there;
shut - or locked against creatures (Progress_ExitPassable kind 2) - marked so and the trip over. It
waits first, then looks (a spirit looks first and isn't kept by that lock). Since 0.2.50.

**Following her out** (_FionaLeft, _Travel): awake in the room she leaves, it plans a path to her
exit's far spot (Rooms_ExitPointThrough; not across the divider) and walks it off screen at 0.35 a
frame - its body moving in the room it was left in - then goes through the door it made for (on
this side; shut: marked, the trip over). No path there: if another open exit has one, a path to
hers anyhow (no divider check); none - its trip from that room as the spirits', door by door.
Nearer her exit than she is, it walks there but keeps the door it last made for (back the way it
came, when that door is here). Already as near the door as the far spot and straight to it:
through at once. Not while state flag $18 is set. Through a door off screen its place stays as
it was, with no triangle (CreatureB_ThroughExit): coming into the room being played so, it is put
at random.

**Off screen** it keeps its place in its room (the original's creatures stay put where she left
them): back in play there it stands where it was (its triangle the one under it). A magnesia in
its room reaches it there, and it can tread on one (things.md); the blow waits until it is in
play (CreatureB_ActionState runs only then). Placed off screen, or back from a loaded game, it has
no place until the room is played. (CreatureB_RoomEntered's re-placing - a homunculus on a
triangle of its mask's floor put elsewhere - is never reached in the original: its +0x8 is only
ever 0 or 2, never the 1 it waits for; CreatureA_EnterRoom's +0x10 the same.)

**Kept** (CreatureB_Save / _Load): as a spirit's, and its strength, the state it is in, its
heading and how high it still is (the progress' `creature-states`, apart from the spirits'
records so older saves load: their homunculi come back at full strength, watching); leaving
(state 4), its slot not in use. Back from a loaded game it is in that state again - reeling, it
starts afresh; not awake and high up, dropping.

**Drawn**: its model (lit as the room; dimmed while leaving). Resting and not out: drawn.

## Status

**C1, C2, C3 built.** (A spirit leaves her be while she is out of reach - `fiona-plight` 3: struck,
seized, set aside by the story's 0x21 - as the original's +0x2D.) Spirits (`creatures/spirit.fs`): placing (0x8A), clearing (0xCB), the
story's 0x53, kept in the progress and back from a loaded game (`game-loaded`); waiting for her
within reach, after her straight or by a path, giving up on another level, hanging about her
while she hides, touching her (the burst; `fiona-request` $D), fading at its time; drawn by the
engine (`spirit-new`). Homunculi (`creatures/homunculus.fs`): resting until they notice her (or
Hewie), dropped from a height, watching, after her, approaching spots by her for each reason
(hidden, unseen, out of sight, off the mesh, held), held off across a divider, grabbing her
(the four spots round her; `fiona-request` $C on the way), struck by her blows (`fiona-blow`,
once a blow; `blow-taken` back), leaving with no strength left or at their time; the story's
0x58. Both off screen by `creatures/trip.fs`. Fiona's side: `fiona-unseen` (item $89, still 60
frames - free and standing, or held crouched in a hiding place: `fiona.fs` still-for-it?), her blows numbered. Hewie's side (Hewie_PickTarget, Hewie_Bite): each creature
tells `creature-doing ( slot room mode up )` - up: a spirit after her, a homunculus awake; he
goes for a homunculus holding her down, else the stalker, else the nearest creature up and not
struck; his rush and his pounce bite the homunculi his mouth comes within 10 of (once each,
`fiona-blow` numbered below 0), and a bite landed eases his temper with her (sound $6C). The
spirits take no bites. Doors (`creatures/trip.fs` door-watch; CreatureA_FirstDoor / _Think,
CreatureB_HeadForDoor - its states 8 and 6): one standing in an exit's area as its door is played
waits there while the door stands open, carrying on once the door is still; the door shut, it goes
through after whoever used it. A homunculus after her holds off while the stalker stands at the
front of a door it is by ($11, CreatureB_StateDoor). A homunculus's footsteps (CreatureB_Footsteps):
walking, sound 6 / 7 as each foot comes down. Leaving, it fades and bubbles well up where it sinks
- 64 bubbles, 32 drops thrown up, a stain on the floor at frame 100 (the engine's `welling`,
Cr19Bubbles). The story's count (0x99, SceneGame_RoomCreatures; `creatures-on`): each frame of
play (and after a loaded game, 5), each free slot of the first `n` gets a spirit of any kind in a
room next to hers (within two open doors), sent after her - out, resting 1..4 minutes, then on
its way; with company (the stalker or a figure of the story up in her room) at 2/3 the pace for
its first leg. One gone, the next frame another takes its slot. Checked by
`tests/creatures/test_spirits.fs` (40) and `test_homunculi.fs` (38), Hewie's in
`tests/hewie/test_pounce.fs`; seen on screen.

Not yet:
- The special spots of rooms $8F / $91 checked only by the numbers.
- Spirits: with no way to her exit, the original carries on counting down whatever leg it had (ours
  starts its trip from that room). The story's count of homunculi (0x99 with bit 7: no room asks
  for it).
- A homunculus finding the door at a trip's end locked against creatures (Progress_ExitPassable
  kind 2) also sets its +0x8 to 2 - not kept. The door it last made for starts as none (the
  original's starts as whatever its block held).
- Kind $19's own walking: no room uses it (above). (Room $4F's command 4 - a spirit put away at its
  spot - is the kit's `spirit-put-away-near?`.)

**Read again, 2026-11 (0.2.42).** Fiona as the creatures see her was our own guess - "doing
anything" (`her-doing`) and a movie playing - where the original reads her +0x2D (stepping back,
at a door, struck, set aside), her script (+0xE0), Character_Held and flag $18: now `fiona-plight`'s
reach bits 4 / 8 / 16. A spirit is left be (CreatureA_Think's StateNone) only with +0x2D and a
script both; it bursts on her unless +0x2D, held, or (flag $18) a script has her - so mid kick or at
a push it takes her, as the original's, and hidden it may still touch her (only hanging about keeps
it off). A homunculus bides (CreatureB_StateByProgress) on +0x2D or her script, not on whatever she
is doing; with the stalkers kept (flag $18) out of play or with her scripted it hangs back.

