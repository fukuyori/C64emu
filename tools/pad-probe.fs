\ Gamepad check: opens a window and prints what Sigma reads from the gamepads for 20 seconds.
\ sigma tools/pad-probe.fs   (keep the window focused; move the stick and press buttons)
REQUIRE-GRAPHICS ALSO GRAPHICS
: .PAD { n -- }
 ."  pad " n . ." mapped " n GAMEPAD-MAPPED? .
 ." axes " n GAMEPAD-AXES DUP . 4 MIN 0 ?DO I n GAMEPAD-AXIS . LOOP
 ." hats " n GAMEPAD-HATS DUP . IF ." hat0 " 0 n GAMEPAD-HAT . THEN
 ." buttons " n GAMEPAD-BUTTON-COUNT . ." bits " n GAMEPAD-BUTTONS HEX . DECIMAL ;
: PROBE ( -- ) { | count -- }
 DISPLAY-WINDOW SCREEN DRAW-TO 320 200 GFX-INIT 640 400 WINDOW-SIZE SHOW
 40 0 DO
  GAMEPAD-POLL TO count ." poll " count . ." focused " WINDOW-FOCUSED? .
  count 0> IF count 0 ?DO I .PAD LOOP THEN CR
  SHOW 500 MS
 LOOP ;
PROBE BYE
