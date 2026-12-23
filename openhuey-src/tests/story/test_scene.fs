\ The story, S4: fades, music, a scene (its movie and cutscene) and skipping it from the movie
\ pause (docs/subsystems/story.md, screen.md, music.md, pause.md). Headless:
\   build/openhuey-src/openhuey --test openhuey-src/tests/story/test_scene.fs
IN: test-scene
USING: tester engine game-state actors messages keys room-names game debug flag-names story-names fiona.state facts screen music pause ;

: room-actor ( -- id )  room-id room-name actor-named ;
: in-room ( xt -- x )  room-actor enter  execute  leave-actor ;
: screen-level ( -- n )  game:screen enter  screen:level @  leave-actor ;
: bgm-playing ( -- track )  game:music enter  bgm-cur @  leave-actor ;
: pause-stage ( -- n )  game:pause enter  pause:stage @  leave-actor ;
: in-scene? ( -- flag )  game:fiona enter  her-in-scene @  leave-actor ;
: msg? ( -- flag )  game:window enter  window:shown @  leave-actor  0< 0= ;
: play ( n -- )  0 ?do  msg? if  cross press  then  game-tick  loop ;   \ (the messages read on)
: within ( n xt -- flag )   \ (within n frames xt says so)
    swap 0 ?do  msg? if  cross press  then  game-tick  dup execute if  drop true unloop exit  then  loop  drop false ;

60 run-frames
testing a new game: the cage room's opening - its stage music made, the background music, faded in
T{ bgm-playing  game:music enter sm-stage @ sm-step @ leave-actor -> $16 0 4 }T
T{ screen-level [: story.kit:fading @ ;] in-room -> 0 0 }T   \ (front-garden-3: a place)

\ ---- a place's fades (the kit's fade: front-garden-2's place) ----
front-garden-2 -1 rooms send go-to-room  30 run-frames
testing a fade out from a place: black after its frames, the room told it is over (kind 4: 15 frames later, $BC)
[: 20 4 story.kit:fade ;] in-room
T{ 10 run-frames  screen-level dup 0> swap 1000 < and  [: story.kit:fading @ ;] in-room -> -1 -1 }T
T{ 15 run-frames  screen-level [: story.kit:fading @ ;] in-room -> 1000 -1 }T
T{ 15 run-frames  [: story.kit:fading @ ;] in-room -> 0 }T
[: 0 1 story.kit:fade ;] in-room  2 run-frames
T{ screen-level -> 0 }T
testing drawn as the original's colour: its whole-number rate x the steps - 30 frames out end at 120 of 128 (ScreenFade_Step)
T{ [: 30 0 story.kit:fade ;] in-room  40 run-frames  screen-level -> 937 }T
[: 0 1 story.kit:fade ;] in-room  2 run-frames
testing the other kinds: 0 out (to black), 6 to half dark and 7 back (the instructions' pages)
T{ [: 0 0 story.kit:fade ;] in-room  2 run-frames  screen-level -> 1000 }T
[: 0 1 story.kit:fade ;] in-room
T{ [: 10 6 story.kit:fade ;] in-room  15 run-frames  screen-level -> 500 }T
T{ [: 10 7 story.kit:fade ;] in-room  15 run-frames  screen-level -> 0 }T
testing a scene's own activity (along-scene): whatever frame it waits for, it ends with the scene; another started with it goes on
: waits-for-cue ( -- )  begin  cutscene-frame $7FFF < while  yield  repeat ;   \ (a cue never reached: the scene skipped before it)
: goes-on ( -- )  begin  yield  again ;
[: ['] waits-for-cue story.kit:along-scene  ['] goes-on story.kit:start drop ;] in-room  3 run-frames
T{ [: ['] waits-for-cue story.kit:running?  ['] goes-on story.kit:running?  story.kit:scene-acts @ 0<> ;] in-room -> -1 -1 -1 }T
[: story.kit:scene-acts-end ;] in-room  2 run-frames   \ (run-scene's end)
T{ [: ['] waits-for-cue story.kit:running?  ['] goes-on story.kit:running?  story.kit:scene-acts @ ;] in-room -> 0 -1 0 }T
testing ... one that ends by itself is no longer the scene's: a later activity in its slot is left alone
: done-at-once ( -- ) ;
[: ['] goes-on story.kit:stop-doing  ['] done-at-once story.kit:along-scene ;] in-room  3 run-frames
[: ['] goes-on story.kit:start drop ;] in-room  2 run-frames
T{ [: story.kit:scene-acts @  story.kit:scene-acts-end  ['] goes-on story.kit:running? ;] in-room -> 0 -1 }T
[: ['] goes-on story.kit:stop-doing ;] in-room

testing the subtitles: as big as the message window's letters for this screen, about y 363 of 448, always on it
: scene-place ( xt -- x )  s" scenes" actor-named enter  execute  leave-actor ;
: high ( n -- y )  screen-size nip * 448 / ;   \ (of the original's 448 lines)
T{ [: 0 scenes:subtitle-scale ;] scene-place -> screen-size nip 224 / 1 max }T
T{ 24 scenes:subtitle-top -> 363 high 12 - }T
T{ screen-size nip 100 - scenes:subtitle-top 100 <= -> -1 }T

testing a movie filmed wide: its picture (the frame's middle 3/4) as big as the window lets it be, in the middle
: wide-picture ( -- w h )  wide-frame 3 * 4 / 2swap 2drop ;
: window-wide ( -- w h )  screen-size {: w h :}  h 16 * 9 / w min  dup 9 * 16 / ;
T{ wide-picture -> window-wide }T
T{ letterbox?  scenes:frame-now -> 0 ps2-screen:middle-4:3 }T
: middle ( x y w h -- x y )  {: x y w h :}  x w 2/ +  y h 2/ + ;
T{ wide-frame middle -> 0 0 screen-size middle }T
T{ 1 gfx gfx.aspect l!  wide-frame  0 gfx gfx.aspect l! -> ps2-screen:middle-4:3 }T

testing a long scene's subtitles: every page its own (the last held all those past 16, one over another)
castle-1f-4 room!  5 run-frames
T{ 0 message-layout  dup 16 >  swap 1- message-lines -> -1 1 }T

full-suite   \ (on: waits, scenes, walks - the full run's)

testing the scene (Hewie freed from the wire, at night): the movie, the cutscene, Fiona in it, its subtitles
c2f-3-flag1 story-flag-set  0 game:fiona send costume  castle-2f-3 room!  30 run-frames
front-garden-3 room!  60 run-frames
228.1e 0e 72e 0e tp-facing  10 run-frames   \ (by Hewie in the wire, facing him)
: subtitles ( -- msg )  s" scenes" actor-named enter  scenes:subtitles @  leave-actor ;
circle press
T{ 600 [: cutscene-active? ;] within  movie-status  in-scene?  subtitles -> -1 1 -1 0 }T
T{ letterbox?  scenes:frame-now -> -1 wide-frame }T   \ (its camera, movie and subtitles in the original's frame)
T{ 90 [: bgm-playing $FF = ;] within -> -1 }T   \ (faded out with the scene's fade)

testing the movie pause: Start opens it, Cancel skips - the scene's script ends it
T{ start-button press  10 run-frames  pause-stage -> 2 }T
T{ triangle press  10 run-frames  movie-skipped state-flag? -> -1 }T   \ (Cancel skips)
T{ 30 [: cutscene-active? 0= ;] within  movie-status  pause-stage -> -1 0 0 }T
T{ 300 [: in-scene? 0= ;] within  200 [: bgm-playing $16 = ;] within -> -1 -1 }T

test-summary
