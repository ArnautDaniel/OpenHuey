\ fiona.fs - Fiona, the player (docs/subsystems/fiona.md). Phase F1: her body and model, the
\ controls, standing, walking, running and turning, her footsteps, going out by exits; F4: struck
\ and caught (fiona/hurt.fs).
IN: fiona
USING: engine vectors game-state facts actors messages common paths doors saves fiona.companion fiona.state fiona.anims fiona.model fiona.controls fiona.moving fiona.spots fiona.doors fiona.slam fiona.ladder fiona.push fiona.fear fiona.looks fiona.commands fiona.moves fiona.hurt fiona.seized fiona.defend fiona.voice fiona.letgo flag-names ;


\ ---- her own request here, for the story's prompt (Progress_CharRequests): an exit's door area she
\ stands in, else - not panicking - a ladder she faces, else straining at what won't move ----
: straining? ( -- flag )  her-doing @ push-doing =  anim@ strain-anim = and ;
: could ( -- what )
    usable dup 0< 0= if  exit  then  drop
    her-panic-stage @ panicking < if
        ladder-here dup 0< 0= if  drop ladder-could +  exit  then  drop   \ (the side: one door region)
    then
    straining? if  strain-could  else  -1  then ;

\ ---- arriving (by an exit: on its outside spot - Rooms_ExitPointOut - her heading kept from
\ going through, as the original's: Fiona_Vt34 saves it, the scripts' 0x04 places without
\ turning) ----
: put ( F: x y z yaw -- )   \ (Fiona_PlaceOn: her hanging parts settled there afresh)
    fdup her-yaw f!  her-heading f!
    her-at vec!
    her-model @ dup 0< if  drop  else  actor-settle  then
    her-at blocked-floor v-tri-placed her-tri !
    her-at her-was-at /vec move  her-tri @ her-was-tri !
    show-her ;
: camera-target ( F: -- x y z )   \ (the room's first camera's: where it looks)
    0 room-camera  {: F: ex ey ez fov tx ty tz :}  tx ty tz ;
: arrive-anywhere ( -- )   \ (no exit: by the room's first camera's target, else its middle)
    room-cameras if  camera-target  else  0e 0e 0e  then
    nav-tris if  nav-nearest  then  0e put ;
: arrive-at ( exit -- )   \ (the room scripts' char-to-exit: 4 inside its door, her heading kept;
    \ no such spot, Fiona_Vt38's: 12 inside)
    dup 0 exit-spot  dup 0< if
        drop fdrop fdrop fdrop  2 exit-spot  dup 0< if  drop fdrop fdrop fdrop  arrive-anywhere exit  then
    else  nip  then
    {: tri :}  her-yaw f@ put  tri her-tri !  tri her-was-tri ! ;   \ (on the exit's own triangle: over a storey, the search finds the one below)
: stand-free ( -- )   \ (Fiona_ToIdle but for the turn mode: free, standing, her moves her own)
    free-doing her-doing !  own-mode her-mode !  her-yaw f@ her-heading f!  0 her-rest !
    fiona-occupied state-flag-clear   \ (flag $2B: free again)
    her-scripted @ if  ['] idle-step her-act !  exit  then   \ (a script's: her idle step - standing, the move done)
    0 her-out-of-reach !  -1 idle-anim  ['] idle-move her-act ! ;
: idle ( -- )   \ Fiona_ToIdle: free, standing, the stick by the camera now (+0x1AD588 0)
    camera-relative her-turn-mode !  stand-free ;
' idle is to-idle
' fiona.ladder:knocked-off is fiona.hurt:knocked-off
' fiona.doors:scripted-door is fiona.moves:door-use
' fiona.doors:drop-door is fiona.hurt:drop-door
' try-push is fiona.moving:push-check
\ Fiona_Vt34: going out by a door - with the stick held, she faces where it points (by the camera
\ she leaves) if that is less than a quarter turn round from her heading, and that camera keeps
\ steering in the next room while the stick stays (turn mode 3: controls.fs after-cut)
: through-door ( -- )
    her-scripted @ if  exit  then
    camera-relative her-turn-mode !                                         \ (the old steering over)
    her-last v.x sf@ her-last v.z sf@  {: F: x z :}                          \ (the stick's direction last frame)
    x fabs 0.5e f> z fabs 0.5e f> or 0= if  exit  then
    cam-yaw  x z  turned  fatan2                                             ( F: heading )
    fdup her-yaw f@ f- angle-wrap pi f2/ f< if
        fdup her-yaw f!  her-heading f!  door-steered her-turn-mode !
    else  fdrop  then ;
: fresh ( -- )   \ standing, the controls as new
    free-doing her-doing !  own-mode her-mode !  0 her-sub !  6 her-still !  0 her-lock !  0 her-out-of-reach !  0 her-noclip !
    her-turn-mode @ door-steered <> if  camera-relative her-turn-mode !  then   \ (a door's held stick kept through the arrival)
    1e her-stick-k f!  -1 her-variant !  1e her-tired-w f!  0 her-rest !  0 her-run-t !
    -1 her-cmd !  0 her-busy-t !  0 her-scripted !  0 her-move !  -1 her-move-done !  1 her-step-l !  1 her-step-r !  -1 her-door-exit !  her-path path-clear  stand  stand-free ;   \ (the turn mode as set above)

\ arriving by an exit while walking or running on her own, she keeps on into the room: her
\ stride and the held stick carry over (Fiona_Vt34 stops her only when she was busy)
: going-on? ( -- flag )
    her-mode @ own-mode =  her-doing @ free-doing = and  her-scripted @ 0= and  her-sub @ walk-sub run-sub 1+ within and ;
: carry-on ( -- )
    -1 her-cmd !  0 her-busy-t !  0 her-move !  -1 her-move-done !  -1 her-door-exit !  her-path path-clear ;
: arrive ( exit -- )  arrive-at  -1 her-apart !   \ (Fiona_PlaceOn: out of contact till she is clear of both)
    going-on? if  carry-on  else  fresh  then ;
' put is put-her   ' fresh is fresh-her   \ (the run's companion places her too)

\ ---- walking to a point (go-to: the console's, later the story's moves): her way over the nav
\ mesh, arriving facing the way she walked ----
create goal /vec allot
: going ( -- )  walk-to-spot dup 0< if  drop idle exit  then  if  exit  then  idle ;
: go-to-point ( F: x y z -- )
    goal vec!  goal blocked-floor v-tri-in dup 0< if  drop exit  then
    goal vec@  her-at goal vec-heading  walk-spot
    led-mode her-mode !  run-to-doing her-doing !  ['] going her-act ! ;

\ ---- keeping out of the others (Fiona_KeepApart), whatever she is doing - her kick and her shove
\ too: she stops at whom she meets - but out of contact, or held by a script: overlapping the stalker
\ she is pushed out to their radii apart - along his way when he is stepping at her (his step
\ this frame 20 on, plus the way from him to her), else straight away from him; off the floor
\ she isn't moved and is out of contact (+0x2A: no more pushing till she stands clear of
\ both); nor while he is out of contact himself (his +0x2A: stalker-ties). Overlapping Hewie, out of him - beside him, as near straight away as the floor allows
\ (Actor_PushOut) - or, nowhere, back to where she was. None of it when she touched Hewie
\ (and not the stalker) as the frame began (Fiona_Update) ----
create ap-at /vec allot
variable stalker-apart   \ (the stalker out of contact, as he tells it - his +0x2A: through a door, on a ladder)
variable stalker-scripted   \ (a script or a scene has him - his +0xE0)
: touching ( -- n )   \ (Fiona_Touching: 2 the stalker, 1 Hewie, 0 neither)
    stalker-in-room touching? if  2 exit  then  dog-in-room touching? 1 and ;
: push-from ( id -- )
    {: him :}
    her-at v.x sf@ him body-at v.x sf@ f-  her-at v.z sf@ him body-at v.z sf@ f-  {: F: dx dz :}   \ (from him to her)
    self body-dims fdrop  him body-dims fdrop f+  dx dz vlen f-  {: F: gap :}
    her-st-dx f@ her-st-dz f@  {: F: sx sz :}   \ (his step this frame, as he told it)
    sx dx f*  sz dz f* f+ f0> if   \ (stepping at her: along it, 20 on, plus the way from him to her)
        sx 20e f* dx f+ to dx  sz 20e f* dz f+ to dz
    then
    dx dz vlen {: F: l :}  l f0= if  exit  then
    gap l f/ {: F: k :}
    dx k f* her-at v.x sf@ f+ ap-at v.x sf!
    dz k f* her-at v.z sf@ f+ ap-at v.z sf!  her-at v.y sf@ ap-at v.y sf!
    her-tri @ her-at ap-at blocked-floor v-walk dup 0< if  drop -1 her-apart ! exit  then   \ (Actor_TriTo: not over her floor)
    her-tri !  her-at ap-at vec-copy ;
: out-of-hewie ( -- )
    her-at her-tri @ dog-in-room blocked-floor push-out
    dup 0< if  drop  her-at her-was-at vec-copy  her-was-tri @  then  her-tri ! ;
\ what she does out of contact (the states that set +0x2A each frame; it stays set till she moves
\ on her own, clear of both - or a state ends it: landed, off a ladder, through a door, got up)
create apart-acts
    ' fiona.fear:fallen ,   ' fiona.fear:panic-fall ,                                   \ Fallen, PanicFall
    ' fiona.hurt:thrown ,   ' fiona.hurt:door-thrown ,   ' fiona.hurt:after-throw ,     \ Thrown, HitByDoor, AfterThrow
    ' fiona.seized:pulled-up ,   ' fiona.seized:led-walking ,   ' fiona.seized:led-by-hand ,   \ PulledFree, LedAway, LedHand
    ' fiona.seized:carried ,   ' fiona.seized:at-his-hand ,                             \ LedSpot, HandSpot
    ' fiona.seized:dragged ,   ' fiona.seized:dragged-off ,                             \ Dragged, DraggedOff
    ' fiona.ladder:crawl-drop ,   ' fiona.ladder:on-ladder ,                            \ CrawlDrop, OnLadder
    ' fiona.doors:swinging-in ,   ' fiona.doors:stepping-out ,                          \ DoorAnim, DoorStepOut
    0 ,
: act-listed? ( xt acts -- flag )   \ (acts: a list of them, 0 its end)
    swap {: xt :}  begin  dup @ while  dup @ xt = if  drop true exit  then  cell+  repeat  drop false ;
: apart-set ( -- )   \ (before her state runs)
    her-act @ apart-acts act-listed? if  -1 her-apart !  then ;
: keep-apart ( touched-hewie? -- )   \ (in the run, not out of Hewie)
    her-scripted @ if  drop exit  then  body-here
    her-apart @ or if   \ (moving on her own again and clear of both: in contact)
        her-mode @ own-mode =  touching 0= and if  0 her-apart !  then  exit
    then
    stalker-in-room dup touching?  stalker-apart @ 0= and if  push-from exit  then  drop
    hewie-played? if  exit  then
    dog-in-room touching? if  out-of-hewie  then ;

\ ---- her feet on the floor (Fiona_AnimUpdate: her model's +0x40 and +0x4C, the engine's legs-fit
\ - humanlegs.c): each frame she is on her feet (+0x1AD5BC) but in the states that clear it -
\ thrown, down and getting up, seized, led and dragged, on a ladder and falling off it, the
\ story's step while through blocked floor (Fiona_StateStep with +0x2B). On them, her body is set
\ by her feet: 11 back and 1 ahead along her step on a slope, 5 and 0.5 while running, stepping
\ back, shoving or out of breath (Fiona_AnimGroup 2, 9, 10, 3); then her feet are planted. Off
\ them, her model at her place, her feet as they are ----
create feet-off-acts   \ (the states that clear +0x1AD5BC)
    ' fiona.fear:getting-up ,   ' fiona.fear:fallen ,   ' fiona.fear:panic-fall ,          \ SpecialEntry, Fallen, PanicFall
    ' fiona.hurt:thrown ,   ' fiona.hurt:door-thrown ,   ' fiona.hurt:after-throw ,      \ Thrown, HitByDoor, AfterThrow
    ' fiona.hurt:got-up ,   ' fiona.seized:pulled-up ,                                  \ getting_up: GetUp, PulledFree
    ' fiona.seized:held ,   ' fiona.seized:led-walking ,   ' fiona.seized:led-by-hand , \ Held, LedAway, LedHand
    ' fiona.seized:carried ,   ' fiona.seized:at-his-hand ,                             \ LedSpot, HandSpot
    ' fiona.seized:dragged ,   ' fiona.seized:dragged-off ,                             \ Dragged, DraggedOff
    ' fiona.ladder:crawl-drop ,   ' fiona.ladder:crawl-fall ,   ' fiona.ladder:crawl-down ,   \ CrawlDrop, CrawlFall, CrawlDown
    ' fiona.ladder:crawl-up ,   ' fiona.ladder:ladder-off ,   ' fiona.ladder:on-ladder ,     \ CrawlPull, LadderOff, OnLadder
    0 ,
: feet-off-act? ( xt -- flag )  feet-off-acts act-listed? ;
: feet-set ( -- )   \ (before her state runs)
    her-act @ feet-off-act?  her-act @ ['] root-move = her-noclip @ and  or 0= her-feet ! ;
: feet-way ( F: -- back front )   \ (by the group of her animation)
    group dup running-group = over backstep-group = or over shoving-group = or swap breathless-group = or
    if  5e 0.5e  else  11e -1e  then ;
: fit-legs ( -- )
    her-model @ 0< if  exit  then
    her-feet @ if  feet-way  else  0e 0e  then
    her-model @ her-tri @ blocked-floor her-feet @ 1 and legs-fit ;

\ ---- a frame in the mini-game's run (Fiona_Update while Hewie is played): she goes with him by
\ herself (fiona/companion.fs) - out of sight, nothing else; her calls to him from her mind, the
\ pad not hers ----
: run-frame ( -- )
    mate-was-run @ 0= if  companion-start  -1 mate-was-run !  then
    her-at her-was-at /vec move  her-tri @ her-was-tri !  her-yaw f@ her-yaw-was f!
    fiona.companion:here? 0= if  companion-frame  fiona.companion:here? 0= if  0 her act.visible l!  then  exit  then
    look-cleared
    feel-the-panic
    companion-frame
    her-mode @ own-mode = if  panic-controls  else  false  then  0= hands-off? 0= and if  control-command  then
    her-st-cond @ down-cond =  stalker-in-room 0< 0= and if  -1 her-apart !  then   \ (he lies there: she steps over him)
    -1 her-cmd !
    \ (her point of interest before her state runs: the original's room scripts test it - phases 1 to 3 - ahead
    \ of Progress_CharsThink, so a kick that lands on a wall still shows its point that frame; told after, the
    \ wall's end had already changed her motion and the point was never seen - a wall's or a board's kick lost)
    tell-point
    touching 1 =  feet-set  apart-set  her-act @ execute  keep-apart
    looks
    command-sounds  motion-sounds
    footsteps
    show-her  weapon-shown  fit-legs ;

\ ---- each frame (Fiona_Update, the parts built so far) ----
: followed ( -- )
    her-at self body-at vec-copy  self body-tri dup 0< if  drop  else  her-tri !  then ;
: frame ( -- )
    hewie-played? if  run-frame exit  then  0 mate-was-run !
    her-offered @ offer-stood !  0 her-offered !
    her-at her-was-at /vec move  her-tri @ her-was-tri !  her-yaw f@ her-yaw-was f!
    look-cleared
    her-scripted @ 0= if   \ (a script's hold: Fiona_Think - no panic, no stick, no control command)
        feel-the-panic
        read-controls
        her-mode @ own-mode = if  panic-controls  else  false  then  0=  hands-off? 0= and if  control-command  then
    then
    hands-off? if  her-scripted @ if  read-command-scripted  else  -1 her-cmd !  then  else  read-command  try-backstep  try-defend  try-doors  try-ladders  try-let-go  then
    \ (her point of interest before her state runs: the original's room scripts test it - phases 1 to 3 - ahead
    \ of Progress_CharsThink, so a kick that lands on a wall still shows its point that frame; told after, the
    \ wall's end had already changed her motion and the point was never seen - a wall's or a board's kick lost)
    tell-point
    touching 1 =  feet-set  apart-set  her-act @ execute  keep-apart
    looks
    command-sounds  motion-sounds
    footsteps
    show-her  weapon-shown  fit-legs ;

\ her earrings and choker on the costumes that have them (Fiona_ShowEquipment, by the model's
\ ShowParts: EventHumanModel_ShowParts for her clothes, Costume2Model_ShowParts for O_FIH): the pair
\ of earrings she wears ($86..$89, the equipment's slot 1) shown and the others hidden; the choker's
\ parts ($8A..$8D, slot 3) the same - with none, her bare neck's. A look's parts: two, -1 none
create clothes-earrings  32 , 36 , 37 , 33 ,
create clothes-necks     3 , 4 ,   5 , -1 ,   22 , -1 ,   6 , 7 ,   23 , 24 ,
create fih-earrings      43 , 47 , 48 , 44 ,
create fih-necks         1 , 2 ,   3 , -1 ,   40 , -1 ,   4 , 5 ,   41 , 42 ,
: equipped-in ( slot -- id )  4 * progress pr.equipped + sl@ ;
: earrings-worn ( -- n )   \ (0 .. 4; 0 none)
    1 equipped-in  dup $86 $8A within if  $85 -  else  drop 0  then ;
: choker-worn ( -- n )   \ (0 .. 4; 0 none: the bare neck)
    3 equipped-in  dup $8A $8E within if  $89 -  else  drop 0  then ;
: costume-looks ( -- earrings necks | 0 0 )
    her-costume @ case  0 of  clothes-earrings clothes-necks  endof  2 of  fih-earrings fih-necks  endof  >r 0 0 r>  endcase ;
: look-parts ( model addr on -- )   \ (a look's two parts shown or hidden)
    {: m a on :}  2 0 do  a i cells + @  dup 0< if  drop  else  m swap on actor-part-show  then  loop ;
: show-equipment ( -- )
    her-model @  costume-looks  {: m ears necks :}
    m 0< ears 0= or if  exit  then
    4 0 do  m  ears i cells + @  i 1+ earrings-worn =  actor-part-show  loop
    5 0 do  m  necks i 2 * cells +  i choker-worn =  look-parts  loop ;

\ her model by costume (progress variable $26, the story's 0x97: event.c fiona_model) - 0 her
\ clothes (O_FIN), 1 the slip she wakes in (O_FIS), 2 O_FIH, 3 O_FIO, 6 O_FIB, 7 O_FIC, 8 O_FIF -
\ and by how far the story has gone, worn and torn (Fiona_LoadFiles: the last of story flags $41,
\ $6F, $82, $88, $94, $95 set - variants 1..6; the slip has none). A variant has no textures of its
\ own (its _000's); the markers are the costume's own or her clothes' (CharModel_MarkerFile)
: costume-dir ( n -- addr len )   \ (its files' names but the number)
    case
        1 of  s" O_FIS/FIS_"  endof   2 of  s" O_FIH/FIH_"  endof   3 of  s" O_FIO/FIO_"  endof
        6 of  s" O_FIB/FIB_"  endof   7 of  s" O_FIC/FIC_"  endof   8 of  s" O_FIF/FIF_"  endof
        >r s" O_FIN/FIN_" r>
    endcase ;
: own-markers? ( n -- flag )  dup 0= over 6 = or swap 7 = or ;
: wear-variant ( -- v )
    0  $41 story-flag? if  drop 1  then  $6F story-flag? if  drop 2  then  $82 story-flag? if  drop 3  then
    $88 story-flag? if  drop 4  then  $94 story-flag? if  drop 5  then  $95 story-flag? if  drop 6  then ;
create model-name 32 allot  create tex-name 32 allot  create marker-name 32 allot
: named ( buf costume v -- addr len )   \ ("O_FIN/FIN_003")
    {: buf c v | n :}
    c costume-dir dup to n  buf swap move
    [char] 0 buf n + c!  [char] 0 buf n + 1+ c!  v [char] 0 + buf n + 2 + c!
    buf n 3 + ;
: wear ( n -- )
    her-costume !
    her-model @ dup 0< 0= if  actor-free  else  drop  then   \ (-1: none yet)
    model-name her-costume @  her-costume @ 1 = if  0  else  wear-variant  then  named
    tex-name her-costume @ 0 named  actor-load-textured dup her-model !
    dup 0< 0= if  0 over actor act.doorway-fade l!  then   \ (she never fades in doorways: Fiona_LightChange keeps her layer)
    dup 0< 0= if  1 over actor act.alive l!  then   \ (she blinks, her hands posed by her motions: Fiona_AnimUpdate)
    dup 0< 0= if  dup 2 6 human-legs  then   \ (her legs: bones 2..5 and 6..9 - FionaModel_Loaded's +0x890..)
    0 over cast-as  s" motions-fiona" motion-table   \ (CharModel_SecondaryMotion: her fades and flags)
    her-costume @ own-markers? if  marker-name her-costume @  her-costume @ 1 = if  0  else  wear-variant  then  named
    else  marker-name 0 wear-variant named  then
    her-model @ -rot actor-markers
    show-equipment
    self body? 0<> 1 and her act.visible l!  0 -1 play-table ;   \ (shown once she is in a room)

\ out of sight (+0x1AD630): wearing item $89 in the equipment's slot 1 and still, after 60 frames she
\ can't be seen - the homunculi only circle her; any move, and she can be seen again (told when it
\ changes: fiona-unseen). Still: free and standing (Fiona_Panic's, from Fiona_Update), or held by a
\ script while crouched in a hiding place (Fiona_AreaFade, from Fiona_Think - a character held runs
\ its Think, not its Update: held otherwise, she is seen). On screen (Fiona_LightChange) she
\ fades out as she goes unseen, and once gone she shows softened (layer $1C: drawn at half size) -
\ only while she wears it; else her layer is the story's.
: unseen! ( flag -- )  dup her-unseen @ = if  drop exit  then  dup her-unseen !  broadcast fiona-unseen ;
$89 constant camouflage   \ (the item worn in the equipment's slot 1 that hides her)
$1C constant softened-layer
: camouflaged? ( -- flag )  progress pr.equipped 4 + l@ camouflage = ;
: fade-frame ( -- )   \ (FIONA_FADE: 8 a frame out while unseen, else back in)
    her-unseen @ if  -8  else  8  then  her-fade +!  her-fade @ 0 max $80 min her-fade !
    her-model @ dup 0< if  drop exit  then  actor  {: a :}
    camouflaged? 0= if  a act.layer l@ softened-layer = if  0 a act.layer l!  then  1e a act.alpha sf! exit  then
    her-fade @ 0= if  softened-layer a act.layer l!  1e a act.alpha sf! exit  then   \ (gone: softened)
    0 a act.layer l!  her-fade @ s>f 128e f/  a act.alpha sf! ;
\ faded from sight, the stalker walking into her (on his feet, not busy; she not held): he has
\ her (a hold, Fiona_Update's request 4 / 6, how 3)
: bumped ( -- )
    her-fade @ 0<>  her-st-cond @ 2 = or  stalker-scripted @ or  her-mode @ 4 = or if  exit  then
    stalker-in-room dup 0< if  drop exit  then
    self over 1e 0e bodies-touching? 0= if  drop exit  then
    0 her-still-t !  false unseen!  6 3 rot 0e struck drop ;
: still-for-it? ( -- flag )   \ (held: crouched - fiona-half-hidden, the hiding script's; free: standing)
    her-scripted @ if  fiona-half-hidden state-flag? exit  then  her-mode @ 0=  her-sub @ 0= and ;
: unseen-frame ( -- )
    fade-frame
    her-carried-t @ 0> if  -1 her-carried-t +!  then
    camouflaged?  still-for-it? and 0= if  0 her-still-t !  false unseen! exit  then
    her-unseen @ if  bumped exit  then
    1 her-still-t +!  her-still-t @ 60 >= if  true unseen!  then ;

\ a script letting go of her (its end, or cut off: the room left) - no longer crouched where she
\ was hiding (Fiona_FullStop: its flags 9 and $A cleared; only the crouch sets $A)
: crouch-over ( -- )  fiona-half-hidden state-flag-clear ;
\ ... and the camera back on her, the story's shot over (Fiona_FullStop: Progress_CameraOn 0,
\ CamDirector_HoldEffect1C 0), the world no longer frozen (its flag $17 cleared - a close look that
\ didn't clear it itself leaves no one hidden)
: script-over ( -- )
    crouch-over  world-frozen state-flag-clear
    hewie-played? 0= if  self cam-on  then  0 0 0 0 0 camera-id send event-shot ;   \ (in the run the camera his)

\ a script takes her (Fiona_Interrupted): met with Hewie - held ($C) - or in a command with him (rouse,
\ pat, tend, scold close by): he goes back to his default (Hewie_BackToIdle), unless a script has him
: with-him-interrupted ( -- )
    her-mode @ held-mode =
    her-mode @ command-mode =  her-sub @ dup rouse-cmd = over pat-cmd = or over tend-cmd = or swap scold-near-cmd = or  and  or
    if  hewie-id send partner-interrupted  then ;
behaviour free
  on spawned ( -- )  self cam-player!
      -1 her-model !  -1 her-hit-who !  -1 her-shake-count !  her-creatures #creatures cells -1 fill  progress pr.vars $26 + c@ wear  2e 15e body-size
      self subscribe tick  self subscribe leaving-room  self subscribe arrived  self subscribe camera-cut  self subscribe write-save  self subscribe creature-doing
      self subscribe danger  self subscribe panic  self subscribe hewie-doing  self subscribe frame-end  self subscribe text-shown  self subscribe scene  self subscribe stalker-doing  self subscribe stalker-stride  self subscribe stalker-ties
      self subscribe equipment  self subscribe exit-chosen ;
  on leaving-room ( room exit -- )  hewie-played? if  nip fiona.companion:he-left exit  then  2drop  through-door ;
  on arrived ( room exit -- )   \ (the story's scripts place her too; in the run, she comes with him or not)
      hewie-played? if  fiona.companion:room-came exit  then  nip arrive  1 her act.visible l! ;
  on to-exit ( exit -- )  hewie-played? if  mate-door ! exit  then  arrive ;
  on exit-chosen ( exit -- )  mate-door ! ;   \ (her exit set by a room - Character_ChooseExit: the one she makes for with him)   \ (in the run: Character_ChooseExit - the exit she came in by)
  on hewie-told ( what arg -- )  fiona.companion:told ;
  \ examining (Progress_PlayerButtons): an action offered here, taken with the action button
  \ while she is free; a script of the room has her, or lets go; a message on screen
  on offer ( scene arg -- )
      -1 her-offered !
      her-mode @ 0= her-doing @ 0= and  hands-off? 0= and  action-button? and
      sender alive? and  if  sender send take-offer  else  2drop  then ;   \ (its room gone meanwhile: nobody to answer)
  on scripted ( on -- )  dup if  with-him-interrupted  then  dup 0= her-scripted @ 0<> and if  script-over  then  her-scripted !  idle ;   \ (idle as she now is: a script's idle step, or free)
  on noclip ( on -- )  her-noclip ! ;   \ (the story's 0x20)
  on aside ( on -- )   \ (the story's 0x21: +0x2D, the same byte her own states set - let go of, her idle clears it.
      \ Set only while a script has her - the original's runs in her action: free, nothing would clear it)
      dup her-scripted @ 0= and if  drop exit  then  0<> her-out-of-reach ! ;
  on activate ( -- )  0 her-noclip !  0 her-out-of-reach !  0 her-apart !  idle ;   \ (the story's 0x15, Fiona_Activate: afresh, standing)
  on costume ( n -- )  wear  show-her  weapon-shown ;
  on fiona-request ( kind x y z threat -- )   \ (a creature's, Progress_Noise: $D a spirit - she falls; 3 a red one
      {: kind x y z threat :}  x y z cells>xyz from-pt vec!   \ going - grabbed; $C homunculi - held down)
      kind broadcast fiona-requested  kind 0 -1 threat cell>f struck drop ;   \ (its threat her fright: Fiona_React)
  on throw-down ( who recover -- )  thrown-down ;   \ (the story's 0xB2)
  on look-hold ( who frames -- )  her-look-hold !  her-look-who !  1 her-look-on ! ;   \ (the story's 0x96: Fiona_SetTarget)
  on creature-doing ( slot room mode up -- )   \ (a homunculus in her room holding her; each creature remembered)
      {: slot room mode up :}
      slot 0 #creatures within if  sender slot cells her-creatures + !  then
      mode creature-holding =  room self body-room = and  slot first-homunculus >= and if  2 her-carried-t !  then ;
  on write-save ( -- )   \ (saves.fs) her costume and place
      her-costume @ .  self body-pos .at  self body-yaw .f  ." fiona-was" cr
      self cam-setup-of swap . . ." fiona-camera" cr ;   \ (the new game; the story's 0x97)
  on text-shown ( on -- )  her-reading ! ;
  on equipment ( boots earrings costume choker -- )  2drop 2drop  show-equipment ;   \ (the sub screen: Fiona_ShowEquipment)
  on stalker-doing ( room mode sub cond hp hp-max kind alert came -- )  her-st-came !  2drop 2drop  her-st-cond !  drop her-st-mode !  drop ;
  on stalker-ties ( scripted apart linked -- )  drop  sender stalker-in-room = and stalker-apart !  sender stalker-in-room = and stalker-scripted ! ;
  on stalker-stride ( dx dz -- )   \ (the stalker in her room's step: Fiona_KeepApart)
      sender stalker-in-room = if  cell>f her-st-dz f!  cell>f her-st-dx f!  else  2drop  then ;
  on scene ( on -- )  her-in-scene ! ;   \ (a cutscene has her)
  on go-to ( x y z -- )  cells>xyz  go-to-point ;
  on on-triangle ( tri -- )  dup her-tri !  her-was-tri ! ;
  on place ( x y z yaw -- )  cells>xyzw  put  her-scripted @ {: kept :}  fresh  kept her-scripted ! ;   \ (the story puts her - its hold on her kept; the room's scripts: Rooms_ExitPointOut, facing in)
  on camera-cut ( -- )  -1 her-cut ! ;
  on meters? ( -- )  her-fear f@ f>s  her-fear-bits @ 1 and  her-panic-t @  sender send her-meters ;   \ (the debug overlay)
  \ struck or caught (F4: fiona.hurt)
  on hit ( kind how fright -- )
      {: kind how fright :}  fright cell>f  kind how sender struck if  kind sender send hit-taken  then ;
  on seize ( type -- )  sender swap seized if  sender send seize-taken  else  sender send seize-refused  then ;
  on unhand ( -- )  0 her-led ! ;
  on flinch ( -- )  flinch ;   \ (a room's command)
  on count-shakes ( on? -- )  if  0 her-shake-count !  -1 her-shake-rest !  else  -1 her-shake-count !  then ;
  on blow-taken ( -- )  struck-home ;   \ (her kick or shove struck home)
  on danger ( level -- )  her-danger ! ;
  on panic ( stage level -- )  cell>f her-panic-level f!  her-panic-stage ! ;
  on door-held ( room exit -- )  2drop  got-hold ;
  on door-refused ( room exit -- )  2drop  -1 her-move-done !  idle ;
  on tick ( -- )   \ (a scene having her - Character_Disable - her frame waits: where the scene moves her
      \ her place - Fiona_FollowAnim; her heading kept)
      self body? 0= if  exit  then
      panic-starting state-flag? if  exit  then   \ (her panic's start: the world held still - Progress_CharsThink skipped)
      her-model @ scene-has? if  followed  else  frame  then ;
  on frame-end ( -- )   \ what she is doing, as the frame left her; her move
      self body? 0= if  exit  then
      unseen-frame
      her-mode @ her-sub @ her-cond @ her-cmd @ her-doing @ broadcast fiona-doing
      her-hit-who @ broadcast fiona-struck-by
      straining? broadcast fiona-straining
      could broadcast fiona-could
      shook-from-rest broadcast fiona-shaking
      her-shake-count @ 0< 0= if  shakes-now her-shake-count +!  her-shake-count @ broadcast fiona-shakes  then   \ (a story counting them)
      plight  her-mode @ 3 = if  her-ladder @  else  -1  then  reach  broadcast fiona-plight
      tell-head
      her-move-done @  ended?  her-model @ 0 0 1 motion-events  broadcast moving ;
  \ the story's moves (fiona.moves)
  on scripted-move ( kind a b x y z yaw -- )
      cell>f her-move-yaw f!  cells>xyz her-move-at vec!
      her-move-b !  her-move-a !  dup her-move !  start-move ;
  on hold-anim ( anim flags blend -- )   \ (the scripts' 0x9D: in it, held - its flags hers)
      nip -1 play-blend  led-mode her-mode !  anim-doing her-doing !  ['] root-move her-act !  done ;
  on show ( on -- )  0<> 1 and her act.visible l! ;
  \ the story's (F5): calmer (Fiona_CalmDown: n / 30 off her fear), her recovery shorter
  \ (Fiona_LowerRecovery: 60 / n frames)
  on remedy ( fear recovery -- )   \ (the items': item_meters - her fear 0..100, her recovery's count 0..1800)
      her-recovery @ + 0 max 1800 min her-recovery !  s>f her-fear f@ f+ 0e fmax 100e fmin her-fear f! ;
  on calm-reset ( -- )  0e her-fear f!  0 her-recovery ! ;
  on recovery-reset ( -- )  reset-recovery ;
  on fear-to ( v -- )  0 max 100 min s>f her-fear f! ;
  on fear-less ( n -- )  s>f 30e f/ fnegate her-fear f@ f+ 0e fmax her-fear f! ;
  on recovery-less ( n -- )  1 max 60 swap / negate her-recovery +!  her-recovery @ 0 max her-recovery ! ;
  \ Hewie (F3)
  on hewie-doing ( here action mode sub cond mood group commandable near reachable breakable way trust -- )
      drop dog-way !  2drop 2drop  dog-group !  dog-mood !  dog-cond !  dog-sub !  dog-mode !  dog-action !  dog-here ! ;
  on meet-at ( tri x y z face -- )
      {: tri x y z face :}  asked? 0= if  hewie-id send meet-off exit  then
      tri  x cell>f y cell>f z cell>f face cell>f  meet-placed ;
  on meet-on ( -- )  her-act @ ['] meet-waiting = if  meet-started  else  hewie-id send meet-off  then ;
  on meet-refused ( -- )  her-act @ ['] meet-waiting = if  meet-failed  then ;
end-behaviour

: fiona-spawn ( -- id )  free fiona-state s" fiona" spawn ;
