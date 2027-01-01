\ The things lying about (things.fs, game/things.c): Fiona lets go of what is in her equipment's
\ slot 2 - thrown, aimed, set down - and what becomes of each. Headless:
\   build/openhuey-src/openhuey --test openhuey-src/tests/things/test_things.fs
IN: test-things
USING: tester engine game-state actors messages room-names game debug keys facts items fiona.state fiona.model flag-names ;

: hers ( xt -- x )  game:fiona enter  execute  leave-actor ;
: soon ( xt n -- flag )  0 ?do  dup execute if  drop true unloop exit  then  game-tick  loop  drop false ;
: have ( item n -- )  game:items send give-item  deliver ;
: equip ( item -- )  progress pr.equipped 8 + l! ;   \ (slot 2)
: count-of ( item -- n )  game:items enter  items:items-of  leave-actor ;
: things-count ( -- n )  0  128 0 do  i thing-used? if  1+  then  loop ;
: first ( -- i | -1 )  128 0 do  i thing-used? if  i unloop exit  then  loop  -1 ;
: kind@ ( i -- k )  thing-kind ;
: state@ ( i -- s )  thing-state ;
: free? ( -- flag )  [: her-mode @ 0= ;] hers ;
: let-go ( -- )   \ (the triangle, once she is free)
    ['] free? 200 soon drop  key: V true key-hold  game-tick  key: V false key-hold ;

free-play  10 run-frames  0 game:fiona send costume  front-garden-2 room!  10 run-frames
140.64e  game:fiona body-pos fdrop fswap fdrop  -217.33e 0e debug:tp-facing  5 run-frames
testing the ball (slot 2): thrown - her animation ($D00), a ball on its way, hers used up
$90 1 have  $90 equip
T{ things-count  let-go  [: [: anim@ ;] hers $D00 = ;] 20 soon -> 0 -1 }T
T{ ' things-count 60 soon drop  things-count  first kind@  $90 count-of -> 1 0 0 }T
testing it lands and rolls to rest on the floor, a thing of her room
T{ [: first state@ 1 = ;] 200 soon  first thing-room  room-id = -> -1 -1 }T
testing her ball gone (its 3 minutes): hers again
first 5399 swap thing-age!  3 run-frames
T{ things-count  $90 count-of -> 0 1 }T
: lay ( kind -- i )  room-id game:fiona body-tri game:fiona body-pos 0e 0e 0e thing-new ;
testing the story's clear ($D2, PlacedThings_Clear): each gone as it ends - a ball lying, hers back if she has none (Ball_dtor)
$90 game:items send take-item  deliver
0 lay drop  0 lay drop   \ (two lying: one back, not two)
T{ things-count  $90 count-of -> 2 0 }T
T{ game:things send clear-things  deliver  things-count  $90 count-of -> 0 1 }T
testing ten of a kind at most: the oldest set off, not freed - a magnesia goes off where it lies (PlacedThings_AnotherCame)
: kind-count ( k -- n )  0  128 0 do  i thing-used? if  i thing-kind 2 pick = if  1+  then  then  loop  nip ;
traps-off state-flag-set   \ (no blows: only their going off)
: ten-magnesias ( -- )  10 0 do  2 lay drop  loop ;
ten-magnesias  [: 2 0 0 0 0 0 0 0 game:things send thing-made ;] execute  deliver
T{ 2 kind-count -> 11 }T
T{ 2 run-frames  2 kind-count -> 10 }T
game:things send clear-things  deliver  traps-off state-flag-clear  1 run-frames
testing a stone in another room: armed, it goes off there all the same (Thing08_Frame - no room gate)
8 front-garden-3 0 0e 0e 0e 0e 0e 0e thing-new constant stone
449 stone thing-age!  3 run-frames
T{ stone thing-used? -> 0 }T
testing ... in her room, it goes in its own burst (ThingPuff): brown puffs rising, no pieces - ended by themselves
: part-rgb ( p i -- r g b )  particles-part fdrop fdrop fdrop drop ;
: part-alpha ( p i -- a )  particles-part fdrop fdrop fdrop nip nip nip ;
8 lay 449 swap thing-age!  2 run-frames
particles-last constant stone-burst
T{ stone-burst 16 part-rgb -> $48 $30 $10 }T
T{ stone-burst 0 part-alpha  stone-burst 16 part-alpha 0> -> 0 -1 }T
T{ 200 run-frames  stone-burst 16 part-alpha -> 0 }T

testing a powder (antimony, aimed): it bursts on what it hits, and is gone
-1 equip  $91 2 have  $91 equip  20 run-frames
T{ let-go  ' things-count 60 soon  first kind@ -> -1 1 }T
T{ [: things-count 0= ;] 300 soon  $91 count-of -> -1 1 }T
testing a powder flying into a stalker: its splash, and he is held - hands to his face ($1006) for its loops
: his ( xt -- x )  game:debilitas enter  execute  leave-actor ;
stalkers-blind state-flag-set  game:fiona body-tri debug:debilitas-tri  10 run-frames
: at-him ( -- tri ) ( F: -- x y z )  game:debilitas body-tri  game:debilitas body-pos  fswap 5e f+ fswap ;   \ (5 above his feet)
1 room-id  at-him  0e 0e 0e  thing-new drop  5 run-frames
T{ [: stalker.state:anim @ ;] his  things-count -> $1006 0 }T
testing ... his cloud (Effect79FF0) of the antimony's purple strands, lasting while he is powdered
T{ [: stalker.state:cloud-left @  stalker.state:cloud-kind @  stalker.state:cloud-left cell+ @ ;] his -> -1 0 0 }T
full-suite   \ (on: waits, scenes, walks - the full run's)
T{ [: particles-strands 0> ;] 30 soon -> -1 }T   \ (its timers 0..15: a strand drips from him)
T{ [: [: stalker.state:anim @ ;] his $1006 <> ;] 600 soon -> -1 }T   \ (four loops, then on)
T{ [: particles-strands 0= ;] 120 soon -> -1 }T   \ (no longer powdered: no more, the last faded)
debug:debilitas-out  stalkers-blind state-flag-clear  5 run-frames
testing a magnesia (set down): there till armed (30 s), then it goes off
-1 equip  $92 1 have  $92 equip  20 run-frames
T{ let-go  ' things-count 60 soon  first kind@ -> -1 2 }T
T{ 60 run-frames  things-count -> 1 }T
first 899 swap thing-age!
T{ [: things-count 0= ;] 10 soon -> -1 }T

testing a doll (thrown) is kept in a save: its line written, and back as it lay
-1 equip  $93 1 have  $93 equip  20 run-frames
T{ let-go  ' things-count 60 soon  first kind@ -> -1 3 }T
120 run-frames
: lies ( -- x z )  first thing-at dup sf@ f>s swap 8 + sf@ f>s ;
variable lay-x  variable lay-z  lies lay-z ! lay-x !
game:saves enter  saves:quick-save  leave-actor  deliver  3 run-frames
things-clear  T{ things-count -> 0 }T   \ (the engine's: a save read back, nothing gone through)
game:saves enter  saves:quick-load  leave-actor  60 run-frames
T{ things-count  first kind@  lies lay-z @ = swap lay-x @ = -> 1 3 -1 -1 }T

test-summary
