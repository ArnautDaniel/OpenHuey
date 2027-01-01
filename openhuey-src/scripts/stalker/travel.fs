\ stalker/travel.fs - a stalker out of sight, from room to room (src/game/pursuer.c): his route
\ through the doors to the room he heads for (Character_Route), each stretch to the next door
\ counted down at his pace (Pursuer_TravelOffscreen), the doors as he finds them (Npc_ExitKind:
\ held, not for him, a way through, shut), a knock at a shut door into Fiona's room
\ (Pursuer_KnockAtDoor), going through (Pursuer_ThroughDoor), his modes out there
\ (Pursuer_ModesSearching off screen, Pursuer_SearchRouteIn) and coming into the room being
\ played (Pursuer_EnterRoom; Pursuer_BackOnMesh when she comes into his).
IN: stalker.travel
USING: engine game-state actors messages common facts flag-names paths vectors doors stalker-names stalker.state stalker.senses stalker.moving stalker.search stalker.tables stalker.anims stalker.spots ;

: my-room ( -- room )  self body-room ;
: away? ( -- flag )  in-game @ if  my-room room-id <>  else  false  then ;
\ his own rooms (vtable +0x314: Debilitas $20 and $02 - his lair; Daniella none)
: own-room? ( -- flag )  my-room dup own-a @ =  swap own-b @ =  or  own-a @ 0< 0= and ;
: own-tri ( -- tri )  my-room own-a @ = if  own-a-tri  else  own-b-tri  then  @ ;
: held-home? ( -- flag )  my-mode @ held-off =  own-room? and ;   \ held off, in one of his own rooms
: her-room ( -- room )  fiona dup 0< if  drop -1 exit  then  dup body? if  body-room  else  drop -1  then ;

\ ---- the doors that let him down: not that way again until a fresh route ----
: avoid-clear ( -- )  avoid 13 cells 0 fill ;
: avoid-door ( door -- )   \ (a bit a door)
    dup 0< if  drop exit  then  {: door :}
    avoid door 5 rshift cells + {: a :}  a @  1 door 31 and lshift or  a ! ;

\ ---- his route to a room (> 0 doors, 0 there, -1 none); the next door, its exit here ----
: next-door ( -- door )  door-i @ doors-n @ < if  door-i @ cells doors + @  else  -1  then ;
: door-exit ( door -- exit )  dup 0< if  exit  then  my-room door-exit-in ;
\ Npc_NodeDistance: from the door he came in by to the next one (each its triangle's number)
: came-door ( -- door )  came-by @ dup 0< if  exit  then  my-room swap room-exit-door ;
: stretch ( -- ) ( F: -- d )
    next-door my-room door-tri 0 max s>f
    came-door dup 0< 0= over next-door <> and if  my-room door-tri 0 max s>f f+  else  drop  then ;
\ the half of his room he is on: the one the exit he came in by opens onto, where the door marks
\ it (Character_Route with no side: Rooms_ExitSideFlag of his door, checked); -1 either
: my-way ( -- way )  came-by @ dup 0< if  exit  then  my-room swap 1 exit-way ;
\ to a half of the goal room (`want`; -1 either: Fiona's half when she is across his own room -
\ stalker/doorway.fs)
: route-way! ( room want -- n )   \ (planned: the first stretch set)
    {: room want :}  room goal-room !  want goal-way !
    my-room my-way room want stalker-kind -1 avoid route-sides
    dup 0> if
        dup 16 min 0 do  i route-door  i cells doors + !  loop
        dup 16 min doors-n !  0 door-i !
        next-door door-exit making-for !  stretch to-door f!
    else  0 doors-n !  0 door-i !  -1 making-for !  then ;
: route! ( room -- n )  -1 route-way! ;
: route-over? ( -- flag )  door-i @ doors-n @ < 0= ;

\ ---- a door as he finds it (Npc_ExitKind): held, not for him (locked against him, locked,
\ stuck), a way through (a doorway, open), shut ----
enum: door-way  2 held-way barred-way open-way shut-way ;
: door-kind ( door -- way )
    dup 0< if  drop barred-way exit  then
    dup fixed? if  drop open-way exit  then
    dup door-held? if  drop held-way exit  then
    dup against stalker-kind kind-bit and if  drop barred-way exit  then
    dup door-locked? if  drop barred-way exit  then
    dup state@ stuck-bit and if  drop barred-way exit  then
    state@ opened-bit and if  open-way  else  shut-way  then ;
: usable-kind? ( way -- flag )  dup open-way =  swap shut-way = or ;

\ ---- his pace out of sight (a stretch's length a frame): after her 1.6..1.8, searching or
\ waiting 0.6, heading for her room or held off 1; while she hides 2 ----
: pace ( F: -- p )
    fiona-hidden state-flag? if  2e exit  then
    my-mode @ case
        after-her of  rnd 0.2e f* 1.6e f+  endof
        searching of  0.6e  endof  waiting-about of  0.6e  endof
        >r 1e r>
    endcase ;

\ ---- coming into the room being played by an exit: 12 inside it (Rooms_ExitTriThrough: the
\ exit's spots are 4 inside, 12 beyond, 12 inside), facing in - or, by the door he made for,
\ facing it (Pursuer_BackOnMesh); after her and not seeing her, or come to her room, he
\ searches it ----
create out-at /vec allot
: settle ( -- )  my-model @ dup 0< if  drop  else  actor-settle  then ;   \ (put somewhere: his hanging parts afresh - Pursuer_Place's +0x850)
: place-at-exit ( exit facing-in? -- ok? )
    {: e facing-in :}
    e 2 exit-spot dup 0< if  drop fdrop fdrop fdrop false exit  then  {: tri :}
    in-at vec!  e 0 exit-spot drop out-at vec!
    room-id tri in-at vec@ body-place  settle
    facing-in if  out-at in-at  else  in-at out-at  then  vec-heading body-turn  true ;
\ through a door into her room he comes from its doorway - the exit's spot 12 beyond it - turned
\ in, and walks in (Pursuer_EnterRoom: Rooms_ExitTriIn, the exit's heading turned round)
: come-through ( exit -- ok? )
    {: e :}  e 1 exit-spot dup 0< if  drop fdrop fdrop fdrop false exit  then  {: tri :}
    out-at vec!  e 2 exit-spot in-tri !  in-at vec!
    room-id tri out-at vec@ body-place  settle
    out-at in-at vec-heading body-turn  true ;
: placed-anywhere ( -- )   \ (Actor_TeleportRandom: no exit to stand at)
    random-tri dup 0< if  drop fiona body-tri  then
    dup 0< if  drop exit  then  room-id swap dup tri-center body-place  settle ;
defer down-away ( -- )   ' noop is down-away   \ knocked out of health out of her sight (stalker/struck.fs)
defer lying-on ( -- )   ' noop is lying-on   \ down, coming into view: lying, his time down running (stalker/struck.fs)
defer fell-in-view ( -- )   ' noop is fell-in-view   \ down only just: his fall shown (stalker/struck.fs)
defer bite-let-go ( anim -- )   ' drop is bite-let-go   \ Hewie on him as she left: his letting go (stalker/bitten.fs)
defer off-home ( -- )   ' noop is off-home   \ (held off: on out by his way home - stalker/struck.fs)
defer on-to-next-exit ( -- )   ' noop is on-to-next-exit   \ (held off into his own room by a door - stalker/doorway.fs)
\ in one of his own rooms, on screen: to its spot (Debilitas_PickDestination there - his giving up
\ in it, on home there, she coming in: Debilitas_GoTo; Pursuer_ShowUp's action 4 on to it)
: to-own-spot ( -- )
    my-path path-clear
    own-tri dup goal-tri !  dup tri-center goal-at vec!  goal-at plan 0> if  walk-slow play  ['] walking step!  else  stand  then ;
: come-into-play ( -- )   \ in the room being played now: his search there, or after her (in the run he waits 150 first);
    \ down (knocked out of health out of her sight): lying there, his time down running
    \ held off, on home - she coming into his room doesn't turn him back (Pursuer_StanceByFiona's held off)
    \ (Pursuer_ShowUp: down only just - his time away not run out - his fall shown, else lying; Hewie on him
    \ as she left, his letting go from where the bite was - the leg: down on his front, getting up)
    0 left-bitten !
    cond @ down-cond = if  0 left-bite !  -1 anim !  stun-t @ if  0 stun-t !  fell-in-view  else  lying-on  then  exit  then
    left-bite @ ?dup if  0 left-bite !  -1 anim !  bite-let-go exit  then
    away-search @ {: left :}
    0 hunting-dog !  0 away-search !  0 out-going !  -1 anim !  still-anim play-now  my-path path-clear
    hewie-played? my-mode @ dup after-her = swap heading-for-her = or and if  150 run-pause !  then
    my-mode @ held-off = if  off-home exit  then   \ (in his own room: to its spot)
    my-mode @ after-her = if  chase-start exit  then
    my-mode @ searching waiting-about 1+ within if  left search-left exit  then
    my-mode @ heading-for-her = if  searching mode!  then
    search-again ;

\ come in by an open door to search or wait about, following no lead of his own (Pursuer_EnterRoom's action
\ $28): Daniella and her kinds shut it behind them (their $28: Exit1F0, the door animation that shuts it); the
\ others go to their spot by it, stand (their table $E) and go on (Pursuer_GoToDoor). Before 0.2.42 all left
\ it open at once; before 0.2.45 the others didn't go to it
defer shut-on-entry ( exit -- )   ' drop is shut-on-entry   \ (stalker/doorway.fs)
defer to-door-on-entry ( exit -- )   ' drop is to-door-on-entry
: daniella-kind? ( -- flag )  my-kind @ dup daniella-kind =  swap kind34-kind kind36-kind 1+ within or ;
: by-open-door? ( -- flag )   \ (Pursuer_EnterRoom's action $28: searching or waiting about, following no lead of his own, by an open door)
    my-mode @ searching waiting-about 1+ within 0= if  false exit  then
    lead @ dup 4 =  over 1 = or  swap 5 = or if  false exit  then
    came-by @ dup 0< if  drop false exit  then  room-id swap room-exit-door
    dup 0< if  drop false exit  then  dup fixed? if  drop false exit  then  door-open? ;
: shuts-coming-in? ( -- flag )  daniella-kind?  by-open-door? and ;
\ from the doorway on in to the spot 12 inside (Pursuer_SearchRouteIn), then as in-play has it
: walking-in ( -- )   \ (his mode as he came in: heading for her he's searching once in - not one for action $28)
    walking  step-done @ 0= if  exit  then  0 step-done !  by-open-door?  come-into-play
    0= if  exit  then  no-search search-phase !
    daniella-kind? if  came-by @ shut-on-entry  else  came-by @ to-door-on-entry  then ;
: on-exit-spot? ( -- flag )   \ (standing on one of the room's exits' door spots - its area)
    8 0 do  i exit-area dup 0 area-count within if  my-at vec@ area-in? if  true unloop exit  then  else  drop  then  loop  false ;
: walk-in ( -- )   \ (come in: marked if onto an exit's spot - Pursuer_EnterRoom's Character_MarkObjects)
    0 entering !  on-exit-spot? if  -1 exit-marked !  then
    held-home? if   \ (held off into his own room: no walk in - on to the next exit, his route past it the room's
        come-into-play  came-by @ my-room exit-goal  dup 0< if  drop  else  route! drop  then  on-to-next-exit exit   \ Table3C)
    then
    in-tri @ 0< if  come-into-play exit  then
    goal-at in-at vec-copy  in-tri @ dup goal-tri !  goal-at plan 0> 0= if   \ (no way in yet - the door still
        room-id in-tri @ in-at vec@ body-place  come-into-play exit   \ swinging open: inside at once)
    then
    mode-walk play  ['] walking-in step! ;

\ ---- through the next door (Pursuer_ThroughDoor) into the room beyond: into hers he comes
\ in; elsewhere on to the next door, or - the route over - his search there out of sight ----
: open-for-me ( exit -- )   \ (the shut door into her room taken - DoorHold_Take - and swung open: `door-held`)
    room-id swap stalker-kind doors-id send hold-door ;
: swing-open ( exit -- )  true stalker-noise doors-id send swing-door ;   \ (heard as his: its source his kind's - before 0.2.42 his actor id)
\ by a shut door into her room he waits in its doorway, beyond it, for the doors' answer: his to
\ open, it swings open and he walks in once it stands open; refused, he barges it open
\ (stalker/doorway.fs's barge-in) - never in past it shut (Pursuer_EnterRoom)
: in-doorway ( -- )
    barging @ if  exit  then
    room-id came-by @ room-exit-door door-open? if  walk-in  then ;
\ ---- the door he came into her room by, shut behind him once he is clear of it and it stands
\ open (Riccardo_DoorBreak, Daniella_DoorBreak, TintStalker_BreakDoor: DoorHold_Take then
\ DoorHold_Shut); Daniella in her rage leaves it open (Daniella_ExitArg). Debilitas, Lorenzo and
\ the rest leave doors as they are ----
0 constant leaves-doors   1 constant shuts-doors   2 constant shuts-doors-calm
: shuts? ( -- flag )   \ (in the mini-game's run they leave them open: Kind34_ExitArg, TintStalker_EndingDoor)
    hewie-played? if  false exit  then
    door-manner @ case
        shuts-doors of  true  endof
        shuts-doors-calm of  raging @ 0=  endof
        >r false r>
    endcase ;
: came-in-by ( exit -- )  shuts? if  to-shut !  else  drop  then ;
: clear-of? ( exit -- flag )  0 my-at vec@ door-in-area? 0= ;
: shut-behind ( -- )
    to-shut @ dup 0< if  drop exit  then
    my-room room-id <> if  drop -1 to-shut !  exit  then
    dup clear-of? 0= if  drop exit  then
    room-id over room-exit-door door-open? 0= if  drop exit  then
    stalker-noise doors-id send pull-shut  -1 to-shut ! ;   \ (heard as his)

: enter-her-room ( -- )   \ (into her room by the exit came-by: Pursuer_EnterRoom)
    came-by @ came-in-by
    came-by @ come-through 0= if  placed-anywhere  come-into-play exit  then
    room-id came-by @ room-exit-door door-kind open-way <> if   \ (a door not standing open: shut, held, locked)
        came-by @ open-for-me  -1 entering !  still-anim play-now  ['] in-doorway step!  exit
    then
    walk-in ;
\ what he was about in the room he leaves let go (Pursuer_ThroughDoor): whom he struck (+0x1760)
\ and who struck him (+0x1761), the wait before his next attack (+0x178C), his cry (+0x1764), his
\ blow's hold (+0x14D0), the growl after a stumble (+0x16F5), unshaken (+0x16F7), a stop's wait (+0x1798)
: door-passed ( -- )
    0 took !  0 by-her !  0 hold-off !  -1 cry !  0 growl-after !  0 unshaken !  0 stop-wait !
    freeze-t @ if  0 freeze-t !  unfrozen  then ;
: through ( exit -- )
    {: e :}  my-room e room-exit-leads {: room' exit' :}
    room' 0< if  my-room e room-exit-door avoid-door  goal-room @ route! drop  exit  then
    door-passed  exit' came-by !  room' body-room!  -1 body-tri!
    1 door-i +!  -1 making-for !  0 knock-t !
    my-room room-id = if  enter-her-room exit  then
    route-over? if
        my-mode @ heading-for-her = my-room goal-room @ = and if  searching mode!  then
        my-mode @ searching held-off within if  search-stops 150 * away-search !  then
        hewie-played? my-mode @ searching = and if  1 away-search !  then   \ (the run: Pursuer_Timer15s, 1)
        exit
    then
    next-door door-exit making-for !  stretch to-door f! ;

\ ---- a knock at a shut door into her room (Pursuer_KnockAtDoor: a sound by his kit's knocks -
\ Debilitas $28 or $23 -, bank 7, at the door on her side), then 60..120 frames' wait - longer
\ while she holds it ----
begin-structure /knock  field: kn.sound  ffield: kn.upto  end-structure
: knock-sound ( -- n )   \ (a roll against the knocks' running chances)
    rnd 100e f*  knocks  begin  dup kn.upto f@ fover f< while  /knock +  repeat  fdrop kn.sound @ ;
: knock ( exit -- )
    my-room swap room-exit-leads nip                                 ( exit' )
    dup 0< if  drop exit  then
    0 exit-spot drop  knock-sound 7 bank-sound-at
    rnd 60e f* 60e f+ f>s knock-t ! ;

\ ---- a door he goes through out of sight, into a room not hers, as his kind leaves it
\ (Npc_ExitWhatToDo: vtable +0xF0 for a door, open or shut - not a doorway): most take hold of it
\ and let it go open (NPC_ExitArg); Daniella shuts it unless in her rage (Daniella_ExitArg), her
\ kind 34 too - but leaves it open in the run or on the hard setting (Kind34_ExitArg); Riccardo
\ leaves it be (Riccardo_ExitArg); the TintStalker opens it only in the run (TintStalker_EndingDoor).
\ Heard where it is (DoorHold_Open / DoorHold_Shut) ----
0 constant leaves-it   1 constant opens-it   2 constant shuts-it
: afar-manner ( -- how )
    my-kind @ case
        riccardo-kind of  leaves-it  endof
        tintstalker-kind of  hewie-played? if  opens-it  else  leaves-it  then  endof
        daniella-kind of  raging @ if  opens-it  else  shuts-it  then  endof
        kind34-kind of  raging @ hewie-played? or hard-mode? or if  opens-it  else  shuts-it  then  endof
        >r opens-it r>
    endcase ;
: passed-afar ( exit -- )
    {: e :}  my-room e room-exit-door  dup 0< if  drop exit  then  fixed? if  exit  then
    my-room e stalker-kind stalker-noise
    afar-manner case
        opens-it of  doors-id send open-from-afar  endof
        shuts-it of  doors-id send shut-from-afar  endof
        >r 2drop 2drop r>
    endcase ;

\ ---- each frame out of sight on his route (Pursuer_TravelOffscreen) ----
: onward ( exit -- )   \ (Pursuer_MayUseExit: into a room not hers, the door left as his kind leaves it)
    dup my-room swap room-exit-leads drop room-id <> if  dup passed-afar  then  through ;
: at-door ( -- )
    next-door dup door-exit {: door e :}
    e 0< if  goal-room @ route! drop  exit  then
    door door-kind case
        barred-way of  door avoid-door  goal-room @ route! drop  endof   \ (not for him: another way)
        held-way of  endof                                               \ (held shut: he waits)
        shut-way of
            my-room e room-exit-leads drop room-id =  my-mode @ held-off <> and if
                knock-t @ 0= if  e knock exit  then
                -1 knock-t +!  knock-t @ 1 > if  exit  then
            then  e onward  endof
        >r e onward r>
    endcase ;
\ ---- his footsteps heard through the walls (Pursuer_FootstepsThroughWalls): making for a door of
\ her room, within 80 of it, each 10 he closes in a step (his sounds 0 / 1 in turn, bank 7) out
\ beyond that door at his way left further off (100 more; a shut door 150: Character_RouteExitPoint) ----
create fs-a /vec allot  create fs-b /vec allot
: step-at ( exit -- )   \ (beyond its spot 1 along spot 2 -> 1, his way left + 100 / 150 out)
    {: e :}
    e 1 exit-spot drop fs-a vec!  e 2 exit-spot drop fs-b vec!
    room-id e room-exit-door door-open? if  100e  else  150e  then  to-door f@ f+  {: F: d :}
    fs-a v.x sf@ fs-b v.x sf@ f-  fs-a v.z sf@ fs-b v.z sf@ f-  {: F: dx dz :}
    dx dx f* dz dz f* f+ fsqrt {: F: len :}  len f0= if  exit  then
    d len f/ {: F: k :}
    world-held state-flag? hushed @ or if  exit  then
    step-foot @ 1 and 7 10 2  fs-a v.x sf@ dx k f* f+  fs-a v.y sf@  fs-a v.z sf@ dz k f* f+  sound-at
    1 step-foot +! ;   \ (always at its fullest: the original takes the step as 15)
: door-footsteps ( -- )
    next-door dup 0< if  drop exit  then  room-id door-exit-in              ( exit | -1 )
    dup 0< if  drop  -1e step-last f!  exit  then
    to-door f@ 80e f> if  drop  to-door f@ step-last f!  exit  then
    step-last f@ f0> if  step-last f@ to-door f@ f- step-acc f@ f+  else  0e  then  step-acc f!
    to-door f@ step-last f!
    step-acc f@ 10e f> 0= if  drop exit  then
    step-acc f@ 15e f- step-acc f!  step-at ;
: travel ( -- )
    route-over? if  exit  then
    to-door f@ f0> if  pace fnegate to-door f@ f+ to-door f!  door-footsteps  then
    to-door f@ f0> if  exit  then
    at-door ;

\ ---- his modes out of sight (Pursuer_ModesSearching, Pursuer_PlanToGoal): after her he
\ heads for her room, his route anew as she moves on; his clock out, heading there; at the
\ room he searches it (its stops x 150 frames), then waits about (900); his wait over, he
\ heads for her room unless she is in his or one next to it - then out by a door at random; held
\ off, home and away till the summoner takes him ----
: next-to-hers? ( -- flag )
    her-room dup 0< if  drop false exit  then
    dup my-room = if  drop true exit  then
    8 0 do  my-room i room-exit-leads drop over = if  drop true unloop exit  then  loop  drop false ;
: her-half ( -- way )   \ (Npc_CharSideBehind: the half of her room the exit she came in by opens onto -
    \ Pursuer_PlanWhere's +0x1598; -1 either. Before 0.2.42 either: in a split room he came in on the far one)
    her-came @ dup 0< if  exit  then  her-room swap 1 exit-way ;
: head-for ( room want -- )   \ (NPC_HeadFor: routed there; none, on as he was - else that room his goal, no way)
    goal-room @ goal-way @ {: room want old-room old-way :}
    room want route-way! 0> if  exit  then
    old-room 0<  old-room room = or  old-room my-room = or if  exit  then
    old-room old-way route-way! 0> if  exit  then
    room goal-room !  want goal-way ! ;
: head-for-her ( -- )   \ (in the run, after Hewie: his room)
    \ (NPC_HeadForFiona: no way to her room, on to the room and half he was heading for before -
    \ Pursuer_PickExit finds no way from there in turn; with none there either, her room his goal
    \ and no way: the no-way search, `no-way-to-her?`)
    hunting-dog @ if  room-id  else  her-room  then  dup 0< if  drop exit  then
    dup goal-room @ = route-over? 0= and if  drop exit  then
    avoid-clear  hunting-dog @ if  -1  else  her-half  then  head-for ;
: wander ( -- )   \ (Pursuer_Plan170: an exit at random he can go by)
    8 0 do
        8 s>f rnd f* f>s 7 min  my-room over room-exit-door              ( e door )
        dup 0< 0= if  door-kind usable-kind? if
            my-room swap room-exit-leads drop  route! drop  unloop exit
        then  else  drop  then  drop
    loop ;
\ held off: to the nearer of his own rooms (Debilitas_PickDestination: the shorter route); none
\ of his own (Daniella, Riccardo, ...: NPC_PickDestination's Npc_HeadRandomRoom - a room at
\ random, not hers), on by a random way out
: usable? ( exit -- flag )  my-room swap room-exit-door  dup 0< if  drop false exit  then  door-kind usable-kind? ;
: wander-off ( -- )   \ (a way out at random he can go by, not into hers)
    8 0 do
        8 s>f rnd f* f>s 7 min                                         ( e )
        dup usable?  my-room 2 pick room-exit-leads drop  room-id <> and if
            my-room swap room-exit-leads drop  route! drop  unloop exit
        then  drop
    loop ;
: no-way-to-her? ( -- flag )  route-over?  goal-room @ my-room <> and ;   \ (routed, none there: -1)
\ heading for her room - with no way there (Pursuer_PickExit: +0x16F4, Pursuer_ModesSearching then
\ waits about, its clock 900) out by a way at random meanwhile; before 0.2.42 he sat routing every
\ frame, heading for her for ever (her room's doors locked against stalkers, say)
: heading ( -- )   \ (after her so: his lead trailing - ModesSearching's mode 0)
    head-for-her  no-way-to-her? if  my-mode @ after-her = if  lead-trailing  then  waiting-about mode!  wander  then ;
: head-home ( -- )
    own-a @ 0< if  wander-off exit  then
    own-a @ route! {: na :}
    own-b @ 0< if  na 0> if  own-a @ route! drop  then  exit  then
    own-b @ route! {: nb :}   \ (his route there now: the shorter kept)
    na 0> if  nb 0> 0=  nb na > or if  own-a @ route! drop  then  then ;
\ heading for her out of sight, the summoner's countdown run out: he gives her up and waits about -
\ kept away from her so, the summoner takes him (Pursuer_ModesSearching's mode 1; not in the run)
: time-up? ( -- flag )  cool-left @ 0=  hewie-played? 0= and ;
: modes-away ( -- )
    down-waits? if  exit  then
    my-mode @ case
        after-her of  heading  my-mode @ after-her = if  tick-down if  heading-for-her mode!  lead-trailing  then  then  endof
        heading-for-her of  time-up? if  waiting-about mode!  else  heading  then  endof
        searching of  route-over? if  away-search @ if  -1 away-search +!
                  else  hewie-played? if  next-to-hers? 0= if  -1 hunting-dog !  heading-for-her mode!  heading  then   \ (the run: nothing
                  else  waiting-about mode!  then  then  then  endof   \ near her - after Hewie instead)
        waiting-about of  route-over? if
                  tick-down if  next-to-hers? if  wander  else  heading-for-her mode!  heading  then  900 mode-t !  then
              then  endof
        held-off of  own-room? 0= route-over? and if  head-home  then  endof   \ (held off he stays away: the summoner
    endcase ;                                                                    \ takes him out, and brings him in afresh)
: away ( -- )   \ (stunned a while once knocked out of her room by a door: stalker/doorway.fs; held
    \ off in his own room he stays there - Pursuer_TravelOffscreen)
    stun-t @ if  -1 stun-t +!  exit  then
    cond @ down-cond = if  exit  then   \ (down: where he fell, till she comes or the summoner takes him)
    my-mode @ searching <  away-search @ 0<> and if  -1 away-search +!  exit  then   \ (his wait to follow her: idle)
    modes-away
    my-mode @ held-off = own-room? and if  exit  then  travel ;

\ ---- the room being played changes (Fiona went through a door): his room no longer it - out
\ of sight, his walk stopped; she came into his - put on its floor (Pursuer_BackOnMesh: near
\ the door he made for - within 80 of it - there, facing it; else by the door he came in by,
\ facing in; else anywhere) ----
\ as she leaves: Hewie still on him, held there a while by Hewie's trust - (trust+1) x 15 and 30, 60
\ at his head or leg; out of health, down there (Pursuer_HewieDelay). Powdered, its loops' while
: held-as-she-goes ( -- )
    bitten @ if
        anim @  dup bitten-arm-anim =  over bitten-flank-anim = or  over bitten-head-on-anim = or  over bitten-leg-anim = or
        0= if  drop 0  then  left-bite !   \ (held by him: the holds alone - Pursuer_ShowUp's cases)
        hp @ 0> if  dog-trust @ 1+ 15 *  bitten @ head-on-attack < if  30  else  60  then  +  stun-t !
        else  cond @ down-cond <> if  down-away  dog-trust @ 1+ 15 * 60 + stun-t !  then  then   \ (out of health: down - his fall a while yet: Pursuer_LeaveScreen's +0x17B4)
    else  anim @ powdered-anim = if  powder-how @ 30 * stun-t !  then  then
    bitten @ left-bitten !  0 bitten !  cond @ down-cond <> if  0 reeling !  then ;   \ (the bite and the powder over with the room)
\ a cutscene starting while so (Pursuer_LeftBehind, from the scripts' 0x61): let go - standing, his health
\ back if gone, not down (Pursuer_GiveUp; the knock-out still counted)
: left-behind ( -- )
    in-game @ 0=  away? 0= or  left-bitten @ 0= or if  exit  then
    0 left-bitten !  0 stun-t !  0 left-bite !  0 reeling !  -1 anim !
    cond @ down-cond = if  well-cond cond !  0 down-t !  then
    hp @ 0> 0= if  hp-max @ hp !  then ;
\ she gone, after her he follows on a while later (Pursuer_RandomWait over the Pursuer's table: at
\ once 60 in 100, 90 frames 20, 150 10, 240 10); searching on her lead he heads for her room so too
\ (Pursuer_LeaveScreen's mode 0 and lead 5 - its mode 1), a lead of hers, a noise's or Hewie's
\ dropped to 2 / 3 (2 / 3 too from 3). Before 0.2.50 he set off at once
: follow-wait ( -- frames )
    rnd 100e f* {: F: r :}
    r 60e f<= if  0 exit  then  r 80e f<= if  90 exit  then  r 90e f<= if  150 exit  then  240 ;
: lead-dropped ( -- )
    lead @  dup pull-hewie =  over 3 = or  over pull-noise = or  swap pull-fiona = or if  lead-trailing  then ;
: after-her-gone ( -- )   \ (in the run Hewie gone: no wait - Pursuer_LeaveScreenEnding)
    my-mode @ after-her = if  avoid-clear  her-room route! drop  hewie-played? 0= if  follow-wait away-search !  then  exit  then
    my-mode @ held-off =  hewie-played? or if  exit  then
    lead @ pull-fiona = if  heading-for-her mode!  follow-wait away-search !  then
    lead-dropped ;
: gone-from-view ( -- )   \ (Pursuer_LeaveScreen: the room's doings forgotten - Pursuer_ResetForRoom)
    held-as-she-goes  door-passed  -1 combo !  0 combo-step !
    0 out-going !  -1 body-tri!  my-path path-clear  ['] noop step !  no-search search-phase !  -1 anim !
    \ (a door he was in the middle of - Pursuer_FinishCrossing: the doors let it go as the room is left,
    \ Doors_SaveAll - is his no more, nor is he coming in by one)
    0 apart !  -1 held-door !  -1 asked !  -1 door-use !  0 entering !  0 barging !  0 wandering-out !  0 for-her !
    after-her-gone ;
: back-on-floor ( -- )
    making-for @ 0< 0=  to-door f@ 80e f<= and if
        making-for @ false place-at-exit if  come-into-play exit  then
    then
    came-by @ 0< 0= if  came-by @ true place-at-exit if  come-into-play exit  then  then
    placed-anywhere  come-into-play ;
: room-changed ( room -- )
    in-game @ 0= if  drop exit  then
    my-room = if  back-on-floor  else  gone-from-view  then ;
