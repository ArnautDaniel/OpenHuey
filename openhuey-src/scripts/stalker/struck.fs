\ stalker/struck.fs - a stalker struck (src/game/pursuer.c Pursuer_Hit, Pursuer_StateFlinch,
\ Pursuer_StateKnockedDown / StateHurt, Pursuer_FrameUpdate; Debilitas_GivesUp): a `blow` (her
\ kick or shove) takes his health and adds to the damage he's had; he flinches by the side and
\ height it came from - in a move that leaves him unshaken a light blow only gets a grunt - or, out
\ of health, he falls and stays down a while (his setup's frames: Debilitas 1800, hard 1350); a
\ stumble hurts him a while (900 frames: his hurt walk). At his flinch's key he may strike back (his
\ tables for in front, behind). After it, enough damage (Debilitas 20, kind 6 80) and he gives up:
\ his cry, held off - he goes out of the room for a while.
IN: stalker.struck
USING: engine game-state actors messages common facts flag-names paths vectors stalker.state stalker.senses stalker.moving stalker.search stalker.travel stalker.doorway stalker.tables stalker.attack stalker.chase stalker.names stalker.anims stalker.sounds floor-flags ;

\ ---- in a doorway (PursuerGroup_Find 0x20: in an exit's door area): the short flinches; not
\ downed there ----
: at-door? ( -- flag )
    8 0 do  i door-here? if  i 0 my-at vec@ door-in-area? if  true unloop exit  then  then  loop  false ;

\ ---- each step he finishes (Pursuer_FrameUpdate) and after a blow's reaction: gives up, or on ----
: leave-by ( exit -- )   \ (out by the door he made for: stalker/doorway.fs)
    out-by 0= if  stand  then ;
: way-home ( -- found? )   \ (Debilitas_PickDestination: in one of his rooms, there; else the nearer of
    \ them he has a route to - its first door his way out, making-for; none: -1)
    own-a @ 0< if  false exit  then
    own-room? if  -1 making-for !  true exit  then
    head-home  route-over? 0= ;
\ on his way home he is unshaken (Debilitas_GoForFiona's +0x16F7): her light blow gets a grunt, no flinch
: heading-home ( -- )  my-mode @ held-off = if  -1 unshaken !  then ;
: give-up? ( -- flag )   \ (Debilitas_GivesUp: his damage to give up at, not held off already, not in a
    gives-up @ 0= if  false exit  then   \ doorway, and a way home - else on after her; the Pursuer's: never)
    hits @ give-up-hits @ <  my-mode @ held-off = or  at-door? or if  false exit  then
    avoid-clear  way-home ;   \ (afresh: the doors that let him down on his way home kept till then)
: give-up ( -- )   \ (out by the first door of his way home; in one of his rooms, to its spot)
    0 hits !  give-up-cry 7 sound  held-off mode!  no-search search-phase !
    making-for @ 0< if  to-own-spot  else  making-for @ leave-by  then  heading-home ;
:noname ( -- flag )  give-up? dup if  give-up  then ; is gave-up?
\ on as before by his stance (Pursuer_StanceByFiona, PickStep): held off, on home; seeing her,
\ his chase; else after her, or searching
:noname ( -- )   \ (held off: on home - no way there even with the doors that let him down forgotten, after
    \ her again: Debilitas_CarryOn's retry, his clock emptied - Pursuer_ModesSearching's mode 4 ends; in one
    \ of his own rooms to its spot - Pursuer_PickStep's mode 4, Debilitas_GoForFiona: action 4, then $25)
    way-home 0= if  avoid-clear  way-home 0= if  after-her mode!  chase-start exit  then  then
    making-for @ 0< if  to-own-spot  else  making-for @ leave-by  then  heading-home ; is off-home
: on-as-before ( -- )
    my-mode @ held-off = if  off-home exit  then   \ (held off already: on home)
    sees-fiona @ if  chase-begin  else  my-mode @ after-her = if  chase-start  else  search-again  then  then ;
: recovered ( -- )
    0 reeling !  0 apart !  0 in-attack !   \ (his step done: in contact again - Pursuer_FrameUpdate)
    hp @ 0> 0= if  hp-max @ hp !  then
    give-up? if  give-up exit  then
    growl-after @ my-mode @ held-off <> and if  stumble-growl 7 sound  then  0 growl-after !
    on-as-before ;

\ ---- flinching (Pursuer_StateFlinch: by the side and height - in front, behind, a low one; in
\ a doorway the short ones); her blow: at its key he may strike back ----
0 constant from-front   1 constant from-behind   2 constant low-blow   \ (a blow's direction: bits)
: flinch-key? ( -- flag )  my-model @ 0 0 0 motion-events 2 and 0<> ;   \ (his flinch's key, this frame: Pursuer_FrameUpdate)
: flinching ( -- )
    root-move
    flinch-key?  by-her @ and  my-mode @ held-off <> and  her-reach @ 3 and 0= and if
        0 by-her !
        fiona body-at heading-to yaw f- angle-wrap fabs pi f2/ f< if  strike-back-front  else  strike-back-behind  then  rolled-row
        over watch-act <> if  0 reeling !  ['] chase-run step!  0 chase-t !  -1 combo !  take-up exit  then  2drop   \ (nothing new: on with his flinch)
    then
    ended? if  recovered  then ;
: flinch ( dir -- )
    at-door? if  low-blow and if  flinch-door-low-anim  else  flinch-door-anim  then
    else  case
            from-front of  flinch-front-anim  endof
            from-behind of  flinch-behind-anim  endof
            low-blow of  flinch-low-anim  endof
            >r flinch-low-behind-anim r>
        endcase  then
    play-now  -1 reeling !  ['] flinching step! ;

\ ---- the powder's clouds (Pursuer_StateSpecialAnim's Effect79FF0): while he is powdered, of each
\ cloud's ten timers at most one a frame runs out - a strand of the powder (Effect726E0: purple,
\ orange, white by its loops 4 / 6 / 8) drips from his bones, and it waits 10..41 frames again. (A
\ powdered motion that doesn't loop would make a cloud of 30 frames: his loops) ----
4 constant #clouds   10 constant #cloud-timers
: below ( n -- r )  s>f rnd f* f>s ;   \ (0 .. n-1)
: cloud-timer ( cloud i -- addr )  swap #cloud-timers * + cells cloud-timers + ;
: clouds-gone ( -- )  #clouds 0 do  0 i cells cloud-left + !  loop ;
: cloud ( loops -- )   \ another one (its first timers 0..15)
    #clouds 0 do
        i cells cloud-left + @ 0= if
            -1 i cells cloud-left + !
            dup 4 - 2/ i cells cloud-kind + !
            #cloud-timers 0 do  16 below  j i cloud-timer !  loop
            drop unloop exit
        then
    loop  drop ;
: cloud-frame ( c -- )   \ (Effect79FF0_Update)
    {: c | spawned :}
    c cells cloud-left + @ 0= if  exit  then
    c cells cloud-left + @ 0> if  -1 c cells cloud-left + +!  c cells cloud-left + @ 0= if  exit  then  then
    #cloud-timers 0 do
        c i cloud-timer @ ?dup if  1-  c i cloud-timer !
        else  spawned 0= if
            true to spawned  32 below 10 +  c i cloud-timer !
            my-model @ my-kind @ c cells cloud-kind + @ strand-new
        then  then
    loop ;
: cloud-drips ( -- )  #clouds 0 do  i cloud-frame  loop ;

\ ---- powdered (a powder trodden on - Pursuer_StateSpecialAnim): his hands to his face for the
\ powder's loops (4 / 6 / 8, a loop a key $400), its cloud dripping from him; struck by one
\ again meanwhile, its loops and another cloud; done, on as after a blow ----
$400 constant loop-key   \ (the motion's key flag: at its last frame)
$7FFF constant loops-mask
: powdering ( -- )
    cloud-drips
    root-move
    model act.mflags l@ loop-key and 0= if  exit  then
    -1 powder-loops +!  powder-loops @ 0> if  exit  then
    recovered ;
: powdered? ( -- flag )  step @ ['] powdering = ;
: powdered ( loops -- )
    powdered? 0= if  clouds-gone  then
    dup powder-loops !  cloud
    powdered-anim play-now  -1 reeling !  ['] powdering step! ;

\ ---- knocked down (Pursuer_StateKnockedDown, StateHurt; out of health, down his setup's frames:
\ Pursuer_NoGiveUp): forward with floor ahead, else back;
\ Hewie letting go of his leg, on his front; lying while he's down for good, a blow then a
\ twitch (the lying's one before); up (the one after) ----
enum: down-stage#  falling lying twitching getting-up ;
\ a door of the room being used - held - while he is in its area (Pursuer_DoorNear, Npc_DoorOnWay)
: door-in-my-way ( -- exit | -1 )   \ (a door someone else holds, he in its area)
    8 0 do
        i door-here? if
            room-id i room-exit-door  dup 0< 0=  swap doors:door-held? and
            held-door @ i <> and  i 0 my-at vec@ door-in-area? and if  i unloop exit  then
        then
    loop  -1 ;
\ down, such a door (Pursuer_DoorNear's move part $A: action $11 - Pursuer_DoorWalk, DoorPushThrough,
\ Door214): where it leads out of the room it pushes him as it swings (3 a frame, away from her side),
\ and let go, he is through it lying as he was; between his room's halves he lies on
: door-leads-out? ( exit -- flag )  my-room swap room-exit-leads drop  my-room <> ;
: door-on-him? ( -- flag )   \ (each frame he is down: true while a door has him)
    push-exit @ 0< if
        here-played? 0= if  false exit  then
        door-in-my-way  dup 0< if  drop false exit  then
        dup door-leads-out? 0= if  drop false exit  then
        dup push-exit !  door-heading push-way f!
    then
    room-id push-exit @ room-exit-door doors:door-held? if
        push-exit @ door-animating? if  pushed  then  true exit
    then
    cond @ down-cond <> if  0 reeling !  then
    push-exit @ making-for !  -1 push-exit !  out  true ;
\ the floor he stands on free (Actor_TriFreeFor: not a step or a doorway, not in a door's area)
: floor-free? ( -- flag )
    self body-tri dup 0< if  drop false exit  then  nav-flags doorway-or-step and if  false exit  then
    8 0 do  i door-here? if  i 0 my-at vec@ door-in-area?  i 1 my-at vec@ door-in-area? or if  false unloop exit  then  then  loop
    true ;
\ forward only from such floor (Pursuer_StateKnockedDown)
create ahead-at /vec allot
: floor-ahead? ( -- flag )
    floor-free? 0= if  false exit  then
    yaw self body-dims fswap fdrop ahead-at my-at vec-ahead
    self body-tri my-at ahead-at self body-mask v-walk 0< 0= ;
\ (Pursuer_StateDownAndUp: each frame of his fall from the leg, $1709 - carried into a doorway with no health
\ left: 1 back, not down, the knock-out taken off)
: doorway-revive ( -- )
    anim @ leg-fall-anim <>  hp @ 0> or if  exit  then
    at-door? 0= if  exit  then
    1 hp !  cond @ down-cond = if  well-cond cond !  0 down-t !  -1 knockouts +!  up-after-all  then ;
: downed ( -- )
    down-stage @ getting-up <> if  door-on-him? if  exit  then  then
    root-move
    down-stage @ case
        falling of  doorway-revive  ended? if  lie-anim @ play-now  lying down-stage !  then  endof
        lying of
            twitch @ if  0 twitch !  lie-anim @ 1- play-now  twitching down-stage !  exit  then
            down-t @ if  -1 down-t +!  else  lie-anim @ 1+ play-now  getting-up down-stage !  then
        endof
        twitching of  ended? if  lie-anim @ play-now  lying down-stage !  then  endof
        getting-up of  ended? if  well-cond cond !  still-anim play-now  recovered  then  endof
    endcase ;
: fall ( anim lie -- )
    lie-anim !  play-now  falling down-stage !
    hp @ 0> 0= if
        down-frames @ down-t !  down-cond cond !  1 knockouts +!  down-for-good
    else  0 down-t !  then
    let-her-go  0 sees-fiona !  0 sees-hewie !  -1 reeling !  ['] downed step! ;
\ knocked out of health out of her sight (Pursuer_StateBargedThrough out of the room, Pursuer_HitOffscreen):
\ down for good where he is, on his back ($1802, +0xC4 2) - lying there if she comes in, else the
\ summoner takes him as beaten
:noname ( -- )  lie-anim @ play-now  lying down-stage !  -1 reeling !  ['] downed step! ; is lying-on
:noname ( -- )
    down-frames @ down-t !  down-cond cond !  1 knockouts +!  down-for-good  let-her-go
    lying-back-anim lie-anim !  0 sees-fiona !  0 sees-hewie !  lying-on ; is down-away
:noname ( -- )   \ (down only just as she comes in: his fall - forward if the floor ahead is his - then lying)
    floor-ahead? if  fall-front-anim lying-front-anim  else  fall-back-anim lying-back-anim  then
    lie-anim !  play-now  falling down-stage !  0 sees-fiona !  0 sees-hewie !  -1 reeling !  ['] downed step! ; is fell-in-view
: knock-down ( -- )  floor-ahead? if  fall-front-anim lying-front-anim  else  fall-back-anim lying-back-anim  then  fall ;
\ (Pursuer_StateDownAndUp: brought down by the leg in a doorway with no health left, he is left at 1 -
\ not down for good, no knock-out counted - and gets up)
: leg-down ( -- )  hp @ 0> 0=  at-door? and if  1 hp !  then  leg-fall-anim lying-front-anim fall ;

\ ---- a stumble by how worn he is (Fiona_ChaseRoll: his health over its most - over 0.8 none,
\ 0.6 2 in 100, 0.4 5, else 10) ----
: worn-roll ( -- flag )
    hp @ s>f hp-max @ 1 max s>f f/
    fdup 0.8e f> if  fdrop 0  else  fdup 0.6e f> if  fdrop 2  else  0.4e f> if  5  else  10  then  then  then
    rnd 100e f* f>s swap < ;

\ ---- Hewie's tackles (Pursuer_AddBiteDamage): his temper up by where it caught him - its table's
\ first four: in front, in front low, behind, behind low ----
create tackle-cells  0 , 2 , 1 , 3 ,     \ (by dir)
: tackled ( kind dir -- )
    striker @ hewie <>  rot dup hold-blow = swap bite-blow = or  or if  drop exit  then
    cells tackle-cells + @ cells temper-table + @  temper @ + 1000 min temper ! ;

\ ---- Pursuer_Hit ----
: blow-dir ( kind -- dir )   \ (where it came from, how low)
    striker @ dup -2 = if  drop strike-pt heading-to
    else dup 0< 0= if  dup body? if  body-at heading-to  else  drop yaw  then  else  drop yaw  then then
    yaw f- angle-wrap fabs pi f2/ f< if  from-front  else  from-behind  then
    swap dup heavy-blow = swap hard-blow = or if  low-blow or  then ;
: on-ladder? ( -- flag )  anim @ $FF00 and on-top-anim = ;
: struck ( kind damage how -- )
    {: kind damage how :}
    kind powder-blow = if  how loops-mask and powder-how !  then
    cond @ down-cond = if  kind door-blow <> if  -1 twitch !  then  exit  then   \ (down: a twitch)
    hp @ damage abs - 0 max hp !  hits @ damage + 999 min hits !     \ (his health, the damage he's had)
    kind killing-blow = if  0 hp !  then
    kind blow-dir {: dir :}
    kind dir tackled
    on-ladder? if  hp @ 1 max hp !  exit  then                     \ (on a ladder: hurt - Hewie's temper counted - but no fall)
    bitten @ if   \ (Hewie on him - Pursuer_Hit's move part 9: a cry, no more - he falls as Hewie lets go;
        kind bite-blow =  how stumbles and 0<> and if  hurt-cond cond !  900 hurt-t !  -1 growl-after !  then
        striker @ hewie = if  hurt-cry  else  grunt-sound  then  7 sound exit   \ a stumbling bite hurts him)
    then
    unshaken @  kind light-blow = and  hp @ 0> and if  grunt-sound 7 sound exit  then
    striker @ fiona = if  -1 by-her !  then
    kind door-blow = if  let-her-go combo-over 0 hold-off !  how door-struck exit  then   \ (a door slammed on him: how is its exit)
    leave-door   \ (struck in his door animation: the door let go - Npc_LeaveDoor)
    hp @ 0> 0= if  at-door? if  1 hp !  else  knock-down exit  then  then
    kind powder-blow = powdered? and if  how loops-mask and dup powder-loops !  cloud exit  then   \ (powdered again: another cloud)
    reeling @ if  exit  then                                       \ (already reeling: the damage only)
    at-dog @ if   \ (after Hewie, struck by her or powdered: the chance roll - Pursuer_Hit)
        striker @ fiona = if  0 struck-dog !  true chance-roll drop
        else  kind powder-blow = if  true chance-roll drop  then  then
    then
    kind killing-blow = if   \ (a killing blow kept from felling him - in a doorway: the low flinch, nothing else)
        let-her-go  combo-over  0 hold-off !  low-blow flinch exit
    then
    how stumbles and  how 1 and if  worn-roll or  then  if
        hurt-cond cond !  900 hurt-t !  -1 growl-after !
    then
    let-her-go  combo-over  0 hold-off !
    kind powder-blow = if  powder-how @ powdered exit  then
    kind dup light-blow = over heavy-blow = or swap hard-blow = or if  dir flinch  then ;
\ ---- a door of the room being used - held - while he stands in its way (each frame: Pursuer_DoorNear,
\ Npc_DoorOnWay; his action $10: Pursuer_DoorBackAway / DoorBackOff): he steps back from it ($404),
\ turned to it, away from the side she is on, till it is let go; after her from then (his lead 6 / 7) ----
: backing-from-door ( -- )
    push-way f@ pi f+ angle-wrap turn-rate body-turn-toward fdrop
    ended? 0= if  root-move  then
    room-id push-exit @ room-exit-door doors:door-held? if  exit  then
    ended? settled? or 0= if  exit  then
    -1 push-exit !  recovered ;
: door-watch ( -- )
    here-played? 0= if  exit  then
    reeling @  bitten @ or  leading @ or  cond @ down-cond = or  entering @ or  apart @ or  held-door @ 0< 0= or if  exit  then
    door-in-my-way dup 0< if  drop exit  then  {: e :}
    let-her-go  combo-over  0 hold-off !  out-over
    e push-exit !  e door-heading push-way f!
    after-her mode!  7 lead-alarm !
    step-back-anim play-now  -1 reeling !  ['] backing-from-door step! ;

\ each frame: his hurt worn off
: hurt-down ( -- )
    hurt-t @ 0= if  exit  then  -1 hurt-t +!  hurt-t @ 0= cond @ hurt-cond = and if  well-cond cond !  then ;
' recovered is door-recovered   ' recovered is door-done
