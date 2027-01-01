\ stalker/chase.fs - a stalker after Fiona in her room, seeing her (src/game/debilitas.c
\ Debilitas_Behaviour / Debilitas_Chase, and the Pursuer's moves under them): he walks at her
\ or stalks her for a while by his chase table and whether she faces him, stops to watch her
\ when she is near and facing him, turns on the spot to keep her in front, now and then taunts
\ her (by the chance for how near she is), steps round her; within reach, facing her on her
\ floor, he attacks - his table for how she stands (`fiona-plight`): a combo (stalker/attack.fs),
\ a taunt, a step round her. Losing sight of her he goes to where she is.
IN: stalker.chase
USING: stalker-names engine game-state actors messages common facts flag-names paths vectors stalker.state stalker.senses stalker.moving stalker.search stalker.tables stalker.attack stalker.head stalker.names stalker.anims floor-flags ;

: close-reach ( F: -- d )  hard-mode? if  40e  else  50e  then ;   \ (+0x17E4)
\ his chase table: frames walking at her and stalking her by how he finds her - not facing him
\ far, near; facing him far; standing near - then frames watching her; and the chances to walk
\ (rather than stalk) for the first three
0 constant unseen-far   1 constant unseen-near   2 constant seen-far   3 constant seen-near
: walk-frames ( i -- n )  2* cells chase-frames + @ ;
: stalk-frames ( i -- n )  2* 1+ cells chase-frames + @ ;
: watch-frames ( -- n )  8 cells chase-frames + @ ;
: chance# ( i -- ) ( F: -- c )  floats chase-chances + f@ ;
: d-her ( F: -- d )  d-fiona f@ ;
\ she faces him (Debilitas_Seen: Eye_ActorSees - him within his sight's range of her, 90
\ degrees either side of her heading)
: faces-me? ( -- flag )
    fiona body-at my-at vec-dist view-range f@ f> if  false exit  then
    fiona body-at my-at vec-heading fiona body-yaw f- angle-wrap fabs pi f2/ f<= ;

\ ---- what he does (the actions) ----
: let-her-go ( -- )  leading @ if  0 leading !  fiona send unhand  then ;
: act! ( xt act -- )  let-her-go  dup action-look!  chase-act !  act-xt !  0 step-done !  0 step-t ! ;
: watching ( -- )  freeze-t @ 0= if  root-move  then ;      \ (Pursuer_Move180)
: stand-watch ( -- )  still-anim play  ['] watching watch-act act! ;   \ (Pursuer_Move17C)
' stand-watch is to-stand
\ walking or stalking at her (Pursuer_CloseIn + Debilitas_ChaseTarget): his way to her re-planned
\ every 15 frames; straight at her once nothing is in the way
: replan ( -- )  15 step-t !  fiona body-tri dup 0< if  drop  else  fiona body-at plan 0> 0= no-way !  then ;
\ Debilitas: her triangle one he can't stand on (Debilitas_ChaseTarget, Npc_TriBlocked): straight at her once the way's end
\ lies straight ahead and he is no more than 10 further from her than it is
: cut-to-her? ( -- flag )
    debilitas-class? 0= if  false exit  then
    fiona body-tri nav-flags self body-mask and 0= if  false exit  then
    my-path path-left? 0= if  false exit  then
    my-path dup path-n 1- path-point {: end :}
    end v-tri {: et :}  et 0< if  false exit  then
    self body-tri my-at end self body-mask v-walk et <> if  false exit  then
    my-at fiona body-at vec-dist  fiona body-at end vec-dist f-  10e f<= ;
: at-her ( -- )
    -1 step-t +!  step-t @ 0< {: set-off :}  step-t @ 0> 0= if  replan  then
    no-way @  set-off base-chase @ or  and if  out-of-reach if  exit  then  then   \ (no way to her: round by a ladder -
    \ Pursuer_CloseIn as he sets off, the Pursuer's ChaseTarget all the way)
    fiona self body-mask straight? if  fiona body-at step-toward exit  then
    cut-to-her? if  fiona body-at step-toward exit  then
    walk-stride drop ;
: walk-at ( act -- )   \ walking at her (fast) or stalking her (slow)
    0 no-way !  dup walk-at-act = if  walk-fast  else  walk-slow  then  play  ['] at-her swap act! ;
: hold-for ( act frames -- )  hold-t !  walk-at ;
\ a step back facing her, to its end (Pursuer_StateWalkThen404)
: backing ( -- )
    fiona body-at turn-rate turn-to fdrop  root-move
    ended? if  -1 step-done !  then ;
: step-back ( -- )  step-back-anim play-now  ['] backing back-off-act act! ;
\ turned on the spot toward her
: turning-to ( -- )  root-move  ended? if  -1 step-done !  then ;
: turn-to-her ( way -- )  turn-base + play-now  ['] turning-to turn-act act! ;
\ a gesture (a taunt: his gesture table's row n, its animation and a flag) played to its end, as
\ the row's act (Pursuer_PickFromTable $2, $17..$19: the row kept, +0x104)
: gesturing-at ( -- )  freeze-t @ 0= if  root-move  then  ended? if  -1 step-done !  then ;
: gesture-anim ( n -- anim )  2* cells gestures + @ ;
: gesture-flag? ( n -- flag )  2* 1+ cells gestures + @ 0<> ;
: gesture-as ( n act -- )
    {: n act :}  n gesture-anim  dup 1 = if  drop stand-watch exit  then
    play-now  ['] gesturing-at act act!  n taunt-gesture ! ;
\ round her (Pursuer_StateSidestepRoom / StateSidestep): at his distance, 5 degrees a step the
\ way she isn't facing; the other way when it's blocked, and after each 30 of it - to and fro
\ for 120 frames; blocked both ways, done
create rd-at /vec allot
: round-point ( -- )
    my-at fiona body-at vec-dist-xz
    fiona body-at my-at vec-heading  round-dir @ s>f 5e deg>rad f* f+  fswap
    rd-at fiona body-at vec-ahead ;
: round-ok? ( -- flag )
    rd-at self body-mask v-tri-in dup 0< if  drop false exit  then
    rd-at fiona body-at 0 v-walk fiona body-tri = ;
create rd-was /vec allot
: rounding ( -- )
    1 step-t +!  step-t @ 120 > if  -1 step-done !  exit  then
    round-point  round-ok? 0= if
        0e round-gone f!  round-dir @ negate round-dir !  round-point  round-ok? 0= if  -1 step-done !  exit  then
    then
    rd-was my-at vec-copy  rd-at step-toward
    rd-was my-at vec-dist-xz round-gone f@ f+ fdup round-gone f!
    30e f> if  0e round-gone f!  round-dir @ negate round-dir !  then ;   \ (30 of it: back the other way)
: round-her ( -- )
    fiona body-at my-at vec-heading fiona body-yaw f- angle-wrap f0> if  1  else  -1  then  round-dir !
    0e round-gone f!  walk-fast play  ['] rounding round-act act! ;

\ ---- his tables (Pursuer_PickFromTable): a roll against the rows' running percentages ----
defer pick-attack ( -- )
defer take-her ( type -- )   defer lunge ( -- )   defer grab-dog ( -- )   \ (stalker.grab)
: row ( table -- addr )   \ (the row the roll falls in)
    rnd 100e f*  begin  dup r.upto f@ fover f< while  /row +  repeat  fdrop ;
\ ---- Debilitas's own: his wander and his turn to her ----
\ touching whom (Npc_WhoSeen: within 1 of his body)
1 constant touched-her   2 constant touched-him
: touching-bits ( -- bits )
    0  fiona here? if  self fiona 1e 0e bodies-touching? touched-her and or  then
       hewie here? if  self hewie 1e 0e bodies-touching? touched-him and or  then ;
\ Debilitas_StartWander / StateLookWalk: a triangle at random on his own floor's level (not
\ blocked to him; not both sides of a divider) at least 20 away on foot, walked to in his slow
\ walk for at most 60 frames; whom he bumps into on the way a light blow (Pursuer_RaiseThreat:
\ kind 4, damage 5, threat 10). None to go to: nothing new
create wd-at /vec allot
: my-level ( -- bits )  self body-tri nav-flags both-halves and ;
: wander-tri ( -- tri | -1 )
    {: | t :}
    nav-tris 0 ?do
        rnd nav-tris s>f f* f>s  nav-tris 1- min  to t
        t nav-flags  dup self body-mask and 0=  over both-halves and my-level = and
        swap both-halves and both-halves <> and if
            t tri-center wd-at vec!  t wd-at plan 0> if
                my-path my-at path-rest 20e f< 0= if  t unloop exit  then
            then
        then
    loop  -1 ;
: bump-whom ( mask -- )   \ (Pursuer_RaiseThreat: not with the stalkers blind)
    stalkers-blind state-flag? if  drop exit  then
    touching-bits and  dup sent @ invert and  swap sent @ or sent !
    dup touched-her and if  throw-request 0 10e f>cell fiona send hit  then
    touched-him and if  hard-blow 5 0 hewie send blow  then ;
: bump ( -- )  touched-her touched-him or bump-whom ;
: wandering ( -- )
    bump  -1 step-t +!
    walk-stride  step-t @ 0> 0= or if  -1 step-done !  then ;
: wander-about ( -- )
    wander-tri dup 0< if  drop stand-watch exit  then
    goal-tri !  0 sent !  walk-slow play  ['] wandering own-act-1 act!  60 step-t ! ;
\ Debilitas_StartTurnToFiona / StateTurnToFiona / StateBlow / StateStun: unshaken, turned to her
\ at his rate; at its end his charge - his move 4's bone: into a wall, a stun; whom it reaches
\ (move 4's reach) or touches struck by move 4 (a stumble by its chance); then the stun to its end
$1304 constant turn-in-anim   $205 constant charge-anim   $1004 constant stun-anim   \ (Debilitas's)
: move4 ( -- addr )  4 move-of ;
: stunned ( -- )   \ (Debilitas_StateStun)
    freeze-t @ 0= if  root-move  then  ended? if  0 unshaken !  -1 step-done !  then ;
: stun ( -- )  stun-anim play-now  ['] stunned act-xt ! ;
: charge-hits ( -- bits )   \ (whom it reaches or touches, not struck yet)
    0  blow-at move4 m.reach f@ reaches? touched-her and or  blow-at move4 m.reach f@ reaches-dog? touched-him and or
    touching-bits or  sent @ invert and ;
: charging ( -- )
    my-model @ move4 m.bone @ bone-pos blow-at vec!
    blow-at walled? if  stun exit  then
    charge-hits ?dup 0= if  root-move exit  then
    move4 m.stumble f@ stumble-roll {: bits how :}
    12 cry !   \ (his cry as it strikes home: Debilitas_StateBlow's +0x1764)
    bits touched-her and if  move4 m.kind @ how move4 m.threat f@ f>cell fiona send hit  then
    bits touched-him and if  move4 m.kind @ move4 m.damage @ how hewie send blow  then
    -1 sent !  stun ;
\ his charge's point (Pursuer_AttackPoint: moveMode 8, sub $1C, no combo - +0x1770, set each frame
\ by Debilitas_StateBlow) all through it - the story's zones see it there
: charge-point? ( -- flag )  act-xt @ ['] charging = ;
: turning-in ( -- )
    root-move  fiona body-at turn-rate turn-to fdrop
    ended? if  charge-anim play-now  ['] charging act-xt !  charging  then ;   \ (the charge at once: Debilitas3_TurnToFiona's blow(p))
: turn-at-her ( -- )  turn-in-anim play-now  -1 unshaken !  0 sent !  ['] turning-in own-act-2 act! ;
\ his own actions (own-act-1 .. of his tables): his `own-acts` table, else the family's
\ (Debilitas's: his wander, his turn to her, his lunge, his grab at Hewie)
create family-acts  ' wander-about , ' turn-at-her , ' lunge , ' grab-dog ,
: own-act ( arg act -- )
    nip own-act-1 -  own-acts @ ?dup 0= if  family-acts  then  swap cells + @ execute ;
: own? ( act -- flag )  own-act-1 own-act-1 $10 + within ;
\ her floor free for him to take her on (Actor_TriFreeFor: not where nothing may stand)
: her-floor-free? ( -- flag )
    fiona body-tri dup 0< if  drop false exit  then  nav-flags doorway-or-step and 0= ;
: takes-her? ( act -- flag )  dup take-by-hand-act =  swap take-walking-act = or ;
: do-row ( act arg -- )
    over own? if  swap own-act exit  then
    over takes-her? if  her-floor-free? 0= if  2drop pick-attack exit  then  then
    swap case
        watch-act of  drop  endof                                    \ (nothing new)
        combo-act of  combo-start  endof
        taunt-act of  taunt-act gesture-as  endof   taunt-2-act of  taunt-2-act gesture-as  endof
        taunt-3-act of  taunt-3-act gesture-as  endof   gesture-act of  gesture-act gesture-as  endof
        round-act of  drop round-her  endof   round-2-act of  drop round-her  endof
        take-by-hand-act of  drop by-the-hand take-her  endof   take-walking-act of  drop walked-off take-her  endof
        >r drop stand-watch r>
    endcase ;
\ (Pursuer_PickFromTable: most rows begin his attack - Pursuer_Behaviour288, his BehaviourAttack has him till it
\ is over; nothing new, his second and third taunts and the way round leave him in what he was at: his chase, or
\ the attack already under way)
: begins-attack? ( act -- flag )
    dup watch-act =  over taunt-2-act = or  over taunt-3-act = or  swap round-act = or 0= ;
: rolled-row ( situation -- act arg )  hard-mode? table row  dup r.act @ swap r.arg @ ;
: take-up ( act arg -- )  over begins-attack? {: begins :}  do-row  begins if  -1 in-attack !  then ;
: choose ( situation -- )  rolled-row take-up ;
defer look-about-her ( -- )   ' noop is look-about-her   \ (his look round: stalker/grab.fs)
\ Pursuer_PickAttack: by the panic's stage
:noname ( -- )  her-stage @ panicking >= if  attack-panic  else  attack-calm  then  choose ; is pick-attack

\ ---- his chase's choices (Debilitas_BackOrHold, Debilitas_StrikeOrWait) ----
: back-or-hold ( i -- ) ( F: roll -- )   \ walk at her or stalk her, for his table's frames
    dup chance# f<= if  walk-at-act swap walk-frames hold-for  else  stalk-act swap stalk-frames hold-for  then ;
: lunge-chance ( -- n )   \ (Pursuer_ThresholdEntry: by how near she is)
    3 0 do  d-her  i 2* cells lunge-chances + f@ f<= if  i 2* 1+ cells lunge-chances + @ unloop exit  then  loop  0 ;
: strike-or-wait ( -- )
    rnd 100e f*  lunge-chance s>f f< if  lunge-situation choose exit  then
    rnd 100e f*  faces-me? 0= if  d-her close-reach f<= if  unseen-near  else  unseen-far  then  else  seen-far  then  back-or-hold ;

\ ---- the chase's step each frame (Debilitas_Chase) by what he is doing ----
: standing-choice ( -- )
    chase-t @ 90 mod 0= chase-t @ 0> and if
        rnd 100e f* lunge-chance s>f f<= if  lunge-situation choose exit  then
    then
    settled? if  fiona body-at 60e deg>rad 150e deg>rad way-past dup no-turn <> if  turn-to-her  else  drop  then  then
    rnd 100e f*
    d-her f0< if  fdrop  out-of-reach 0= if  search-again  then  exit  then   \ (no way to her: Pursuer_ChaseFionaHere)
    faces-me? 0= if  unseen-near back-or-hold exit  then
    d-her close-reach 20e f+ f> if  seen-far back-or-hold exit  then
    fdrop  watch-t @ if  -1 watch-t +!  else  walk-at-act seen-near walk-frames hold-for  then ;
: near-and-facing? ( -- flag )  d-her close-reach f<= faces-me? and ;
: watch-her ( -- )  stand-watch  watch-frames watch-t !  0 hold-t ! ;
: stalking-choice ( -- )
    near-and-facing? if
        watch-t @ if  watch-her  else  walk-at-act seen-near walk-frames hold-for  then  exit
    then
    hold-t @ 0>  d-her 100e f< 0= or if  -1 hold-t +!  exit  then
    strike-or-wait ;
: walking-choice ( -- )
    near-and-facing? watch-t @ 0> and if  watch-her exit  then
    hold-t @ 0> if
        d-her 100e f<= if  -1 hold-t +!  else  stalk-act seen-near stalk-frames hold-for  then  exit
    then
    strike-or-wait ;
\ within reach, facing her on her floor: his attack (his table for how she stands)
: same-floor? ( -- flag )
    fiona body-at v.y sf@  my-at v.y sf@  {: F: hy my :}  hy my 15e f+ f<=  hy my 10e f- f>= and ;
: strike-range ( F: -- r )  attack-range f@ fdup f0= if  fdrop 24e  then ;   \ (vtable +0x2F4)
: in-reach? ( -- flag )
    hold-off @ if  false exit  then
    d-her fdup strike-range f< 0=  fdup f0< or if  fdrop false exit  then
    fdup ground-gained f<  10e f< or 0= if  false exit  then
    fiona body-at heading-to yaw f- angle-wrap fabs 20e deg>rad f<  same-floor? and ;
: attack! ( -- )
    her-plight @   \ (out of reach - thrown, down, aside - too: his table for being by her, taunts and a way round)
    dup free-plight calming-plight 1+ within 0= if  drop free-plight  then  choose ;
\ round her, or his third taunt with its gesture's flag (Debilitas_Chase $1A / $19): her more than
\ 100 off, stalking her (his chase table's eighth: seen near); else, over, standing
: far-stalk ( far-stalks? -- )
    d-her 100e f> and if  stalk-act seen-near stalk-frames hold-for exit  then
    step-done @ if  stand-watch  then ;
: moving-act? ( -- flag )   \ (his steps that leave his next free - PURSUER_STEP_NEXT: his attack may come)
    chase-act @ dup watch-act =  over walk-at-act = or  over stalk-act = or  swap look-around-act = or ;
\ ---- what he picked from his tables, to its end (Pursuer_BehaviourAttack): by what it is - standing,
\ his wait out, again from the table for how it went (after a blow that struck her or missed); a
\ gesture, a taunt, his way round, over (a taunt with its flag: her out of his sight, or 60 off);
\ a turn or his way round over - her free and his wait out, or 40 off: over; else turned to her,
\ or standing 30, or a step back when she is within 20 and there's floor behind him; a step back -
\ her free and his wait out: over, else (her past 20, or nowhere to step) the table again; his look
\ round over - turned to her, or her past 20 over, else his rest and a step back; anything else (a
\ combo, a take) over - his wait out or her past 100: over, within 20 a step back, else the table
\ again. Over: in front of him within reach on her floor, at her at once; else his behaviour picks
\ anew (Pursuer_PickStep: Debilitas_ChaseDecision) ----
create side-pt /vec allot
: room-behind? ( -- flag )   \ (floor 2 off him, behind or 110 either side, from her: Npc_TargetSideWalkable)
    3 0 do
        fiona body-at heading-to  i case  0 of  pi  endof  1 of  110e deg>rad  endof  >r -110e deg>rad r>  endcase  f+
        2e side-pt my-at vec-ahead
        side-pt self body-mask body-tri-to  dup 0< if  drop  else  nav-flags self body-mask and 0= if  true unloop exit  then  then
    loop  false ;
: may-go? ( -- flag )   \ (Pursuer_MayGo: the target - Hewie, after him - not set aside (+0x2D), the stalkers
    \ not blind, she not grabbed (her moveSub $10, whoever the target); her reach bit 1 has all three for her)
    at-dog @ 0= if  her-reach @ 1 and 0= exit  then
    dog-aside @ 0=  stalkers-blind state-flag? 0= and  her-reach @ 32 and 0= and ;
: her-up? ( -- flag )  her-reach @ 2 and 0= ;   \ (not thrown: her mode isn't 4)
: turn-way ( -- way )  fiona body-at 60e deg>rad 150e deg>rad way-past ;   \ (Pursuer_TurnDir; no-turn: none)
: attack-again ( -- )  took @ if  struck-her  else  missed-her  then  choose ;   \ (Pursuer_AttackAgain)
: attack-over ( -- )
    0 in-attack !  0 took !  0 hold-off !  0 hold-t !
    sees-fiona @ if
        d-her fdup ground-gained f<  fdup 10e f< or  f0> and
        fiona body-at heading-to yaw f- angle-wrap fabs 20e deg>rad f<  same-floor? and  and if  attack! exit  then
    then
    sees-fiona @ if  chase-begin  else  chase-start  then ;
: turn-or-stand ( -- )   \ (a turn or his way round over: Pursuer_BehaviourAttack 3 / $1A)
    may-go? her-up? and hold-off @ 0= and  d-her 40e f>  d-her f0< or  or if  attack-over exit  then
    turn-way dup no-turn <> if  turn-to-her exit  then  drop
    d-her 20e f>  room-behind? 0= or if  30 hold-t !  stand-watch exit  then
    step-back ;
: attack-run ( -- )
    chase-act @ case
        watch-act of  hold-off @ 0= if  attack-over exit  then
            hold-t @  -1 hold-t +!  0> 0= if  attack-again  then  endof
        gesture-act of  step-done @ if  attack-over  then  endof
        taunt-act of  step-done @ if  attack-over exit  then
            taunt-gesture @ gesture-flag? if  sees-fiona @ 0=  d-her 60e f< 0=  or  d-her f0< or if  attack-over  then  then  endof
        round-2-act of  step-done @ if  attack-over exit  then   \ (his second way round: over sooner too - her out of his sight, or 60 off)
            sees-fiona @ 0=  d-her 60e f< 0=  or  d-her f0< or if  attack-over  then  endof
        back-off-act of  may-go? her-up? and  hold-off @ 0= and if  attack-over exit  then
            d-her 20e f>  room-behind? 0= or if  attack-again  then  endof
        taunt-2-act of
            taunt-gesture @ gesture-flag? if  turn-way dup no-turn <> if  0 hold-off !  turn-to-her exit  then  drop  then
            step-done @ if  turn-or-stand  then  endof
        turn-act of  step-done @ if  turn-or-stand  then  endof
        round-act of  step-done @ if  turn-or-stand  then  endof
        look-around-act of  step-done @ 0= if  exit  then
            turn-way dup no-turn <> if  turn-to-her exit  then  drop
            d-her 20e f> if  attack-over exit  then
            rest-missed hold-off !  step-back  endof
        >r  step-done @ if
            at-dog @ if  false chance-roll drop  then
            hold-off @ 0=  d-her 100e f>  or if  attack-over
            else  d-her 20e f<= if  step-back  else  attack-again  then  then
        then  r>
    endcase ;
\ (Pursuer_FrameUpdate: each step he finishes, first whether he gives up - stalker/struck.fs)
defer gave-up? ( -- flag )   ' false is gave-up?
: chase-run ( -- )
    1 chase-t +!
    hold-off @ if  -1 hold-off +!  then
    act-xt @ execute
    step-done @ if  gave-up? if  exit  then  then
    in-attack @ if  attack-run exit  then   \ (what he picked from his tables: its own rules)
    chase-act @ case
        watch-act of  standing-choice  endof
        walk-at-act of  walking-choice  endof
        stalk-act of  stalking-choice  endof
        combo-act of  step-done @ if  took @ if  struck-her  else  missed-her  then  choose  0 took !  exit  then  endof
        round-act of  true far-stalk  endof
        taunt-3-act of  taunt-gesture @ gesture-flag? far-stalk  endof
        >r  step-done @ if  stand-watch  then  r>
    endcase
    moving-act? 0= if  exit  then
    her-stage @ calming-down = if  chase-begin exit  then   \ (her panic calming down: the Pursuer's chase - Debilitas_ChaseDecision)
    in-reach? if  attack!  then ;

\ ---- the chase begins (Debilitas_Behaviour): she facing him or not, near or far ----
: chase-now ( -- )
    no-search search-phase !  ['] chase-run step!  0 chase-t !  0 hold-off !  -1 combo !  0 in-attack !
    watch-frames watch-t !
    rnd 100e f*
    faces-me? 0= if
        d-her close-reach f> if  unseen-far chance# f<= if  walk-at-act unseen-far walk-frames hold-for  else  stalk-act unseen-far stalk-frames hold-for  then
        else   \ (the original takes the walking frames here for the chance)
            unseen-near walk-frames s>f f<= if  walk-at-act unseen-near walk-frames hold-for  else  stalk-act unseen-near stalk-frames hold-for  then
        then
    else
        d-her close-reach f> if  seen-far chance# f<= if  walk-at-act seen-far walk-frames hold-for  else  stalk-act seen-far stalk-frames hold-for  then
        else  fdrop stand-watch  0 hold-t !  then
    then ;
' chase-now is chase-begin
:noname ( -- flag )  step @ ['] chase-run = ; is chasing?
\ he may turn from what he is doing (PURSUER_STEP_NEXT): not from a combo, nor what he picked from his tables (his
\ charge, a taunt: Pursuer_BehaviourAttack sees to its end whether he sees her or not), nor a turn or his third taunt
: may-break-off? ( -- flag )
    chase-act @ dup turn-act =  over taunt-3-act = or  swap combo-act = combo @ 0< 0= and or
    step-done @ 0= and  in-attack @ or 0= ;
:noname ( -- )  may-break-off? if  chase-start  then ; is lost-her   \ (lost sight of her)
