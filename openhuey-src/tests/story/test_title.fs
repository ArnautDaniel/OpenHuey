\ The title's entries (opening.fs; src/game/scene_title.c SceneTitle_SeqMenu): a hard game's new
\ game (story flag $AF, what the stalkers' and Hewie's hard ways read), the extras room straight,
\ the options alone (the sub screen's mode 5: no turning to the other pages). Headless (the
\ title itself needs a window: its words are run here):
\   build/openhuey-src/openhuey --test openhuey-src/tests/story/test_title.fs
IN: test-title
USING: tester engine game-state actors messages keys facts flag-names room-names game opening subscreen.state debug ;

: tap ( key -- )  dup true key-hold  game-tick  false key-hold  game-tick ;
: menu@ ( xt -- x )  game:subscreen enter  execute  leave-actor ;
\ (a European disc's library: LANGUAGE too, after PC SETTINGS - scripts/languages.fs)
: lang ( -- n )  languages:languages? 1 and ;
20 run-frames

testing the entries: four, and quit; with the first clear three more (hard mode, extras, the mini-game)
T{ entries!  #items lang -  3 entry  4 lang + entry  -> 5 e-settings e-quit }T
T{ 4 entry e-language =  languages:languages? = -> -1 }T
0 resident-flag-set
T{ entries!  #items lang -  4 lang + entry  5 lang + entry  6 lang + entry  7 lang + entry -> 8 e-hard e-extras e-mini e-quit }T
testing no MODS entry without mods (the tests see none in mods/)
T{ mods-menu-count -> 0 }T

testing the options alone: the options page, no turning to the others; closed, the pages as before
5 game:subscreen send menu-mode  subscreen-wanted state-flag-set  deliver  20 run-frames
T{ [: page @  options-only @ ;] menu@ -> pg-options -1 }T
key: E tap
T{ [: page @ ;] menu@ -> pg-options }T
key: V tap  30 run-frames
T{ subscreen-wanted state-flag?  [: options-only @  page @ ;] menu@ -> 0 0 0 }T

testing OpenHuey's settings from the options page: the circle opens them, the keys theirs - the page
testing stays as it was under them, the triangle that closes them not its own too
: row@ ( -- n )  [: opt-row @ ;] menu@ ;
: at-row ( -- n )  graphics:selected @ ;
5 game:subscreen send menu-mode  subscreen-wanted state-flag-set  deliver  20 run-frames
0 graphics:selected !
T{ key: C tap  graphics:menu-open @ 0<>  row@ -> -1 0 }T
T{ key: Down tap  key: Down tap  at-row  row@ -> 2 0 }T
T{ key: Up tap  at-row -> 1 }T
testing R1 and L1: by ten, not past the ends
T{ key: E tap  at-row  key: Q tap  key: Q tap  at-row -> 11 0 }T
testing an arrow held goes on
T{ key: Down true key-hold  20 run-frames  key: Down false key-hold  game-tick  at-row 3 > -> -1 }T
testing the cross and the left arrow change what is chosen (Fullscreen, the fourth)
: full? ( -- n )  gfx gfx.fullscreen l@ ;
3 graphics:selected !  0 gfx gfx.fullscreen l!
T{ key: X tap  full?  key: Left tap  full? -> 1 0 }T
testing a control waiting for its key: the triangle lets it go, the settings still up
: control-row ( -- i )  graphics.private:#items @ 0 do  i graphics.private:rec graphics.private:kind graphics.private:control = if  i unloop exit  then  loop  -1 ;
control-row graphics:selected !
T{ key: X tap  control-waiting 0< 0=  key: V tap  control-waiting  graphics:menu-open @ 0<> -> -1 -1 -1 }T
testing the triangle: the settings closed, the page still there; again, the page
T{ key: V tap  graphics:menu-open @  subscreen-wanted state-flag?  [: page @ ;] menu@ -> 0 -1 pg-options }T
key: V tap  30 run-frames
T{ subscreen-wanted state-flag? -> 0 }T
testing over the play (F1) the buttons are the game's: the triangle leaves them open
T{ key: F1 tap  key: V tap  graphics:menu-open @ 0<>  key: F1 tap  graphics:menu-open @ -> -1 0 }T

testing a hard game's new game: hard mode set (the stalkers' hard ways), in the first room
-1 hard !  new-game  30 run-frames
T{ hard-mode?  progress pr.vars $26 + c@ -> -1 1 }T

testing the extras: straight into their room, in her clothes
extras  30 run-frames
T{ room-id off-map-37 =  progress pr.vars $26 + c@ -> -1 0 }T
full-suite   \ (on: waits, scenes, walks - the full run's)
test-summary
