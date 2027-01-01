\ creatures/spirit.fs - a spirit (src/game/creature.c CreatureA_*; docs/subsystems/creatures.md):
\ a glow that waits until Fiona comes within its reach, then comes after her - straight at her
\ when it can, along a path when not, through the doors off screen when she leaves. Touching her
\ it vanishes in a burst of light and she falls; its time out first, it fades away. Its look -
\ bobbing, the trail, the burst - is the engine's (`spirit-new`: game/particles.c).
IN: creatures.spirit
USING: engine game-state actors messages common facts flag-names paths vectors creatures.trip creatures.state creatures.her floor-flags ;

$8B constant burst-sound   $8C constant fade-sound   \ (its sounds: bank 5)
$80 constant vanish-noise   \ (a blue one's going: how loud, in its room)

: held? ( -- flag )  her-reach @ 16 and 0<> ;                    \ (Character_Held: led off, grabbed)
: kept-away? ( -- flag )  her-reach @ 4 and 0<> ;                 \ (her +0x2D: stepping back, at a door, struck, aside)
: scripted? ( -- flag )  her-reach @ 8 and 0<> ;                  \ (a script has her)
: out-of-reach? ( -- flag )  fiona-hidden? her-mode @ ladder-mode = or ;

\ ---- where it is ----
: in-play? ( -- flag )  my-room @ room-id = ;
: my-at ( -- v )  self body-at ;
: x-z ( v -- ) ( F: -- x z )  dup v.x sf@  v.z sf@ ;
: measure-her ( -- )  in-play? if  my-at her-at vec-dist-xz her-dist f!  then ;
: path-mask ( -- mask )  creature-path-floor ;   \ (its paths keep off these; it may stand and float anywhere)
: may-stand? ( tri -- flag )   \ put somewhere at random: on its floor of a split room (level 0 / 1:
    dup 0< if  drop false exit  then  nav-flags                   \ not on the other's half; else
    dup solid-floor and if  drop false exit  then                \ not where both halves meet)
    both-halves and  level @ case
        0 of  one-half and 0=  endof
        1 of  other-half and 0=  endof
        >r both-halves <> r>
    endcase ;
: anywhere ( -- tri )   \ a random triangle it may stand on, off the doors' spots (CreatureA_PlaceRandom)
    nav-tris 0= if  -1 exit  then
    1000 0 do  nav-tris random  dup may-stand? over off-the-doors? and if  unloop exit  then  drop  loop  -1 ;
: onto ( tri -- )  dup my-tri !  dup 0< if  drop exit  then  room-id swap dup tri-center body-place ;
: on-the-floor ( -- )   \ in the room being played: on its triangle, or (none) somewhere at random
    0 body-mask!  my-tri @ dup 0< if  drop anywhere  then  onto ;

\ ---- kept in the progress, as the original keeps each slot (CreatureA_Save) ----
: my-record ( -- addr )  slot @ /kept-creature *  progress pr.creatures + ;
: store-record ( -- )
    in-play? if  self body-tri my-tri !  then
    1 my-record kc.used l!  kind @ my-record kc.kind l!  reach @ my-record kc.reach l!  level @ my-record kc.level l!
    my-room @ my-record kc.room l!  my-tri @ my-record kc.tri l!  time @ my-record kc.time l!
    out @ my-record kc.out l!  come @ my-record kc.come l! ;
: unkeep ( -- )  my-record /kept-creature 0 fill ;
: from-record ( -- )
    my-record kc.kind l@ kind !  my-record kc.reach l@ reach !  my-record kc.level l@ level !
    my-record kc.room l@ my-room !  my-record kc.tri l@ my-tri !  my-record kc.time l@ time !
    my-record kc.out l@ 0<> out !  my-record kc.come l@ 0<> come !
    out @ if  4 random 1+ minutes rest !  then ;   \ (out, a rest again: CreatureA_SetupKind)

\ ---- coming for her (CreatureA_FionaDistance) ----
: reaches-her? ( mask -- flag )   \ straight from it onto her triangle, kept off the mask's floor
    in-play? 0= if  drop false exit  then  >r  self body-tri my-at her-at r> v-walk  her-tri = ;
: comes? ( -- flag )
    out @ if   \ (sent after her off screen: its rest first)
        rest @ if  -1 rest +!  false exit  then  in-play? 0=  exit
    then
    reach @ 0= if  true exit  then
    odd-one? if  1 waited +!  waited @ 61 >=  exit  then
    0 reaches-her?  her-dist f@ reach @ s>f f<= and ;   \ (its own mask: none)

\ ---- after her (_StateAfterFiona, _StraightAtFiona) ----
: advance ( v -- there? )  x-z speed body-advance ;
: follow-path ( -- )   \ a step on to the next point; there, the one after
    my-path path-left? 0= if  exit  then
    my-path dup path-i path-point advance if  my-path dup path-i 1+ swap path-i!  then ;
: path-to ( tri v -- )   \ a new path, if the old one is done
    my-path path-left? if  2drop exit  then
    >r >r  my-path self body-tri my-at r> r> path-mask path-plan drop ;
: another-level? ( -- flag )  my-at v.y sf@  her-at v.y sf@ f= 0= ;
: giving-up? ( -- flag )   \ straight at her on another level: too many tries while close
    straight-only? another-level? 0= or if  false exit  then
    her-dist f@ 2e f< if  1 tries +!  then
    tries @ most-tries >=  self body-tri her-tri <> and dup if  0 tries !  true gave-up !  then ;
: way-straight? ( -- flag )   \ (over its paths' mask: the straight-only kinds' must end on her triangle, the others'
    straight-only? if  path-mask reaches-her? exit  then   \ anywhere under her - another level's: `giving-up?` ends that)
    in-play? 0= if  false exit  then  self body-tri my-at her-at path-mask v-walk 0< 0= ;
: straight-at-her ( -- went? )
    way-straight? 0= if  false exit  then
    my-path path-clear
    giving-up? if  false exit  then
    her-dist f@ 1e f<= her-mode @ thrown-mode = and 0= if  her-at advance drop  then  true ;
: after-her ( -- )
    her-mode @ ladder-mode = if  exit  then
    gave-up @ 0= if
        straight-at-her if  exit  then
        self body-tri nav-flags barred-floor and if  lifetime time !  then   \ (a triangle it can't cross: it gives up)
    then
    her-tri her-at path-to  follow-path ;

\ ---- hanging about her while she can't be reached (_StateHangAbout): a spot 10..25 before or
\ behind her, turned at random, on a triangle not its own nor blocked; there, another ----
create spot /vec allot   fvariable turn   fvariable off
: spot-at ( F: dx dz -- )   \ her place moved by (dx, dz)
    her-at v.z sf@ f+  spot v.z sf!   her-at v.x sf@ f+  spot v.x sf!   her-at v.y sf@ spot v.y sf! ;
: spot-try ( i -- found? )
    2 mod if  -1e  else  1e  then  16 random 10 + s>f f*  off f!    \ 10..25 before her, or behind
    0e off f@ turn f@ rotate-by spot-at                             \ turned by the try before's turn
    16 random turn-of turn f!
    spot v-tri  dup hang-tri !
    dup 0< over self body-tri = or if  drop false exit  then
    nav-flags creature-floor and 0= ;
: find-spot ( -- )  0e turn f!  -1 hang-tri !  17 0 do  i spot-try if  hang-at spot vec-copy  unloop exit  then  loop  -1 hang-tri ! ;
: hang-about ( -- )
    hang-again @ if  0 hang-again !  my-path path-clear  find-spot  then
    hang-tri @ 0< if  -1 hang-again !  exit  then
    hang-tri @ hang-at path-to
    my-path path-left? 0= if  -1 hang-again !  exit  then
    follow-path ;

\ ---- she leaves by `exit` (CreatureA_FionaLeft): on its side of the room (its level; 2 both) with a
\ path to the exit's far spot, it walks that off screen and goes through the door at the end - or,
\ nearer her exit than she is, the door it last made for. No way to hers: its trip from here, door by
\ door (the original's carries on with what it was counting down). Before 0.2.50 it went to her exit
\ by the straight distance ----
: on-my-side? ( exit -- flag )  level @ 2 = if  drop true exit  then  my-room @ swap 0 exit-way  level @ = ;
: way-to-far? ( exit -- ok? )   \ (creature_exit_reachable: CreatureA_Path)
    dup on-my-side? 0= if  drop false exit  then
    far-spot dup 0< if  drop false exit  then
    dup self body-tri across-divider? if  drop false exit  then
    >r  my-path self body-tri my-at r> far path-mask path-plan 0> ;
: head-out ( exit -- )
    {: ex :}
    trip trip-out  my-path trip t.path !  my-path path-clear
    ex 0< if  exit  then
    ex way-to-far? 0= if  exit  then
    true trip t.walking !
    ex her-at nearer-than? if  exit  then
    trip ex path-mask straight-out ;

\ ---- off screen (creatures/trip.fs): its path walked at half its speed, its legs at its speed
\ (2/3 with company: the first leg only); not while the story keeps the stalkers where they are ----
: pace ( F: -- s )  speed company @ if  1.5e f/  then ;
: leg-ends? ( -- flag )   \ (a leg counted down this frame)
    trip t.walking @ 0=  trip route-over? 0= and  trip t.leg sf@ pace f<= and ;
: travel ( -- )
    stalkers-stay state-flag? if  exit  then
    speed f2/  pace  leg-ends? if  false company !  then
    trip trip-step 0= if  exit  then
    0 body-mask!  my-tri @ 0< if  on-the-floor  then ;   \ (in by a door: on its spot)

\ ---- its end: touching her, or its time out ----
: sound ( id -- )  in-play? 0= if  drop exit  then  5 0 0  my-at vec@ sound-at ;
: touched ( -- )   \ (_Seen) she falls; it bursts and sinks away
    spirit-request my-at vec@ xyz>cells 0  her send fiona-request
    glow @ true spirit-vanish  cutscene-active? 0= if  burst-sound sound  then
    true vanishing !  true seen ! ;
: fade-away ( -- )  fade-sound sound  glow @ false spirit-vanish  true vanishing ! ;
: gone ( -- )   \ (_StateVanish's end) a red one shakes her; a blue one is heard in its room
    seen @ if
        red? if  grab-request my-at vec@ xyz>cells 0  her send fiona-request
        else  vanish-noise my-room @ my-tri @ -1 world-noise  acoustics-id send noise  then
    then
    unkeep  slot @ creatures-id send creature-gone  self kill ;
: put-away ( -- )   \ (a room's: put away at its spot - Room4F / Room5C: the vanishing above it, blue
    \ or red, its burst's sound; out of play, unseen)
    red? if  $80 $30 $30  else  $30 $30 $80  then  $60
    my-at vec@ fswap  odd-one? if  -9e  else  0e  then  f+ 12e f+  fswap  vanish-new drop
    burst-sound sound  unkeep  slot @ creatures-id send creature-gone  self kill ;
: touching-her? ( -- flag )  in-play? 0= if  false exit  then  self her 0e 0e bodies-touching? ;

\ ---- a frame (CreatureA_Frame, _Think) ----
: wait-t ( -- )   \ idle: on its triangle's centre the first time
    creature-free move-mode !  centred @ 0= in-play? and if  -1 centred !  self body-tri dup 0< if  drop exit  then  onto  then ;
: in-her-room ( -- )
    come @ 0= if  wait-t exit  then
    1 time +!
    another-level? 0= if  0 gave-up !  then
    out-of-reach? charmed? 0= and if
        move-mode @ creature-about <> if  creature-about move-mode !  -1 hang-again !  then  hang-about exit
    then
    creature-free move-mode !
    kept-away? scripted? and if  exit  then   \ (left be: CreatureA_Think's StateNone)
    trip my-at door-watch if   \ (by a swinging door: waiting; left shut, through it)
        trip gone-through? if  my-path path-clear  body-off  then  exit
    then
    charmed? her-dist f@ 40e f> and if  my-path path-clear exit  then
    after-her ;
: elsewhere ( -- )
    creature-free move-mode !  0 gave-up !
    come @ 0= if  exit  then
    1 time +!  time @ lifetime >= if  gone exit  then
    travel ;
: shown? ( -- flag )  in-play? 0= if  false exit  then  out @ if  come @  else  rest @ 0=  then ;
: show ( -- )
    glow @  shown?  in-play? if  my-at vec@  else  0e 0e 0e  then  spirit-at
    slot @ my-room @ move-mode @ come @ 0<> broadcast creature-doing ;
: frame ( -- )
    vanishing @ if  show  glow @ particles-alive? 0= if  gone  then  exit  then
    measure-her
    come @ 0= if  comes? if  -1 come !  then  then
    in-play? if  in-her-room  else  elsewhere  then
    vanishing @ if  exit  then
    stalkers-stay state-flag? scripted? and  kept-away? or  held? or 0=   \ (CreatureA_Frame / _Seen: left be)
    come @ touching-her? and and if  touched  show exit  then
    in-play? come @ and time @ lifetime >= and if  fade-away  then
    show store-record ;

: start ( -- )   \ its look, and on the floor if in the room being played
    in-play? if  on-the-floor  else  body-off  then
    red? 0<>  my-room @ room-id = if  my-at vec@  else  0e 0e 0e  then  odd-one? if  -9e  else  0e  then  spirit-new  glow !
    trip trip-reset  my-path path-clear  store-record ;

behaviour spirit
  on spawned ( -- )
      -1 glow !  trip trip-reset  1.5e 16e body-size  body-off
      self subscribe tick  self subscribe arrived  self subscribe leaving-room  self subscribe fiona-doing
      self subscribe fiona-plight ;
  on spirit-setup ( slot room level tri kind reach -- )
      10 * reach !  kind !  my-tri !  level !  my-room !  slot !  start ;
  on spirit-kept ( slot -- )  slot !  from-record  start ;
  on spirit-sent ( slot room company -- )   \ (CreatureA_Setup, _ComeAfterFiona) any kind, on level 2, out and resting
      0<> company !  my-room !  slot !  -1 my-tri !  16 random kind !  0 reach !  2 level !
      true out !  false come !  4 random 1+ minutes rest !  start ;
  \ (the world frozen - a room's close look - or a cutscene with the camera: not updated nor drawn,
  \ Creatures_Update / Creatures_Draw; before 0.2.42 it went on)
  on tick ( -- )  glow @ 0< if  exit  then
      panic-starting state-flag? if  exit  then   \ (her panic's start: held still, as it is)
      world-frozen state-flag? cam-scene? or if  glow @ false 0e 0e 0e spirit-at  exit  then  frame ;
  on fiona-doing ( mode sub cond cmd doing -- )  her-doing !  2drop drop  her-mode ! ;
  on fiona-plight ( state ladder reach -- )  her-reach !  2drop ;
  on leaving-room ( room exit -- )   \ she leaves: in her room and after her, it follows
      over my-room @ = come @ and vanishing @ 0= and if  nip head-out exit  then  2drop ;
  on arrived ( room exit -- )   \ a room in: back on its floor if it's there, else out of play (its body
      \ kept while it walks its way out there)
      2drop  in-play? if  on-the-floor  else  trip t.walking @ 0= if  body-off  then  then  0 centred ! ;
  on killed ( -- )  glow @ particles-free ;
  on put-away ( -- )  in-play? if  put-away  then ;
  on set-level ( level -- )  level ! ;   \ (its floor of a split room: a room's command - Room48)
end-behaviour

: spirit-spawn ( -- id )  spirit spirit-state s" spirit" spawn ;
