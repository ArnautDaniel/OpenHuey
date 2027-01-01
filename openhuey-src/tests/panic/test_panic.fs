\ the panic and Fiona's fear (docs/subsystems/panic.md, fiona.md F2). Headless:
\   build/openhuey-src/openhuey --test openhuey-src/tests/panic/test_panic.fs
IN: test-panic
USING: tester engine game-state actors messages room-names common facts flag-names game fiona.state fiona.model debug ;

: stage ( -- s )  game:panic enter  panic:stage @  leave-actor ;
: level ( F: -- l )  game:panic enter  panic:level f@  leave-actor ;
: about ( F: x y -- flag )  f- fabs 0.05e f< ;
: her@ ( xt -- x )  fiona enter  execute  leave-actor ;
: bits ( -- b )  [: her-fear-bits @ ;] her@ ;
: anim ( -- id )  ['] anim@ her@ ;
: hold ( key -- )  true key-hold ;   : release ( key -- )  false key-hold ;

3 run-frames
0 fiona send costume  1 run-frames   \ (her clothes: these are her mechanics, not the new game's slip)
game:story send story-stop  deliver  progress pr.state 8 0 fill   \ (no room scripts: this test sets the flags by hand)
testing calm at the start
T{ stage -> 0 }T
testing a level set by the story: its stage
T{ 70 game:panic send panic-level!  game-tick  stage -> 1 }T
testing the ladders each is at, for the stalker's fear on a ladder (0.3.2: only on hers - Panic_FearInputs' RoomSlots_Bytes)
: ladders ( -- st her )  game:panic enter  panic:st-ladder @  panic:her-ladder @  leave-actor ;
T{ 2 game:panic send stalker-ladder  deliver  ladders drop -> 2 }T
T{ -1 game:panic send stalker-ladder  deliver  ladders drop -> -1 }T
full-suite   \ (on: waits, scenes, walks - the full run's)
testing calming with time (calm danger: 0.1 a frame) - down to stage 0 under 60
T{ 99 run-frames  level 60e about -> -1 }T
T{ 5 run-frames  stage -> 0 }T

testing a fright: half of it lasting, half passing (30 -> +30)
0 game:panic send panic-level!  game-tick
T{ 30e f>cell game:panic send fright  game-tick  level 30e about -> -1 }T

testing her panic's start (the level at 100, on her feet): the world held still its 30 frames - then let go (SubPlay's flags & $F)
0 game:panic send panic-level!  game-tick
T{ 100 game:panic send panic-level!  3 run-frames  panic-starting state-flag?  stage -> -1 4 }T
T{ 35 run-frames  panic-starting state-flag? -> 0 }T
testing ... never left on: a scene taking the camera, or the panic reset, lets the world go at once
0 game:panic send panic-level!  game-tick  100 game:panic send panic-level!  3 run-frames
T{ game:panic send panic-reset  2 run-frames  panic-starting state-flag? -> 0 }T

testing out of breath from stage 2: Fiona's bit 1
T{ 80 game:panic send panic-level!  3 run-frames  stage  bits 1 and -> 2 1 }T

testing panicking (stage 4): she screams, her fear bit 2, the panic run
T{ 4 game:panic send panic-stage!  33 run-frames  stage  bits 2 and -> 4 2 }T   \ (her panic's start first: 30 frames held still)
T{ key: W hold  8 run-frames  anim -> $206 }T   \ (by frame 13 the run has taken her into a wall: a stumble)
T{ key: W release  anim dup $206 = swap $1001 = or -> -1 }T      \ (she runs on blindly, or stumbles)
testing running blindly into walls: stumbles (0x1001), then a fall (0xB00) that ends the panic
: seen ( n anim -- flag )  false swap rot 0 ?do  game-tick  dup anim = if  nip true swap leave  then  loop  drop ;
T{ 600 $1001 seen -> -1 }T
testing whatever happens, the panic passes and she is free again
T{ 1200 run-frames  stage  [: her-doing @ ;] her@ -> 0 0 }T

testing a fall (one stumble in five: the dice loaded) ends the panic early, she stays down
testing until it has passed (0xB01), then gets up (0xB02)
: loaded ( -- )   \ the next roll under 0.2
    1 begin  dup seed !  rnd 0.2e f< 0= while  1+  repeat  seed ! ;
: fall-seen ( n -- flag )  false swap 0 ?do  loaded game-tick  anim $B00 = if  drop true leave  then  loop ;
4 game:panic send panic-stage!  key: W hold  5 run-frames
T{ 900 fall-seen  key: W release  3 run-frames  stage -> -1 5 }T
T{ 200 $B01 seen  stage -> -1 5 }T
T{ 900 $B02 seen -> -1 }T
T{ 120 run-frames  stage  [: her-doing @ ;] her@ -> 0 0 }T

testing turning to flee (Q): she whips round (0x403), her fear up 10
: fear ( F: -- f )  fiona enter  her-fear f@  leave-actor ;
: press-key ( key -- )  dup true key-hold  game-tick  false key-hold ;
T{ fear f>s  key: E press-key  60 $403 seen  -> 0 -1 }T
T{ 60 run-frames  fear 2.95e about  [: her-doing @ ;] her@ -> -1 0 }T   \ (10 up, then calming 0.15 a frame standing)

testing the screen's heartbeat (ScreenFade_Frame): at each breath the pulse 0, back to $80 by 4 a frame; the grey with the level
: pulse ( -- n )  game:panic enter  panic:pulse @  leave-actor ;
: grey ( -- n )  game:panic enter  panic:shake @  leave-actor ;
: beat-seen ( -- flag )  120 0 do  game-tick  pulse 4 < if  true unloop exit  then  loop  false ;
T{ 85 game:panic send panic-level!  beat-seen -> -1 }T
T{ 10 run-frames  pulse 36 49 within  grey 0> -> -1 -1 }T   \ (4 a frame)
T{ 30 run-frames  pulse -> $80 }T

testing the passing part lasts: a fright's half held 30 frames, then down by the recovery (0.167 a frame)
: passing ( F: -- p )  game:panic enter  panic:passing f@  leave-actor ;
0 game:panic send panic-level!  game-tick
T{ 40e f>cell game:panic send fright  game-tick  passing 20e about -> -1 }T
T{ 25 run-frames  passing 20e about  level 35e f> -> -1 -1 }T
T{ 65 run-frames  passing 10e 1e f- f>  passing 10e 1e f+ f< -> -1 -1 }T
T{ 100 run-frames  passing f0= -> -1 }T

testing Hewie near her weighs the inputs: within 20 calming twice as fast (0.2 a frame, calm danger)
: near-frames ( near n -- )  0 ?do  dup broadcast hewie-near  game-tick  loop  drop ;
70 game:panic send panic-level!  game-tick
T{ level  1 10 near-frames  level f- 2e about -> -1 }T
T{ level  10 run-frames  level f- 1e about -> -1 }T
T{ level  3 10 near-frames  level f- 1.5e about -> -1 }T

testing no breath while the world is held - the beat, but not her breath nor the pad's (the screen fade's level 0: Panic_Update under flag 8)
: felt? ( -- flag )  rumble-now nip 0> ;
: breath-felt ( -- flag )  120 0 do  game-tick  felt? if  true unloop exit  then  loop  false ;
85 game:panic send panic-level!  world-held state-flag-set
T{ breath-felt -> 0 }T
T{ beat-seen -> -1 }T
world-held state-flag-clear  85 game:panic send panic-level!
T{ breath-felt -> -1 }T

testing panicking from the level: its first breath at once and the shake a step toward 60 (Panic_Stage's fall-through)
0 game:panic send panic-level!  40 run-frames
T{ 100 game:panic send panic-level!  game-tick  stage pulse grey -> 4 0 1 }T

game:panic send panic-reset  3 run-frames
testing her panic's start begun while the world is held (a scene just over: the story, waiting out her scream, hasn't let it go yet): the
testing models go on once it is let go (#144: before 0.3.6 they stood still for good)
: her-motion-runs? ( -- flag )   \ (her model's frame moving on)
    [: her-model @ ;] her@ actor {: m :}  m act.frame sf@  3 run-frames  m act.frame sf@  f= 0= ;
3 run-frames  T{ her-motion-runs? -> -1 }T
world-held state-flag-set  0 game:panic send panic-level!  game-tick  100 game:panic send panic-level!  40 run-frames
T{ panic-starting state-flag?  world-held state-flag-clear  3 run-frames  her-motion-runs? -> 0 -1 }T
game:panic send panic-reset  2 run-frames

test-summary
