\ Joysticks from the number pad and gamepads. Loaded by player.fs.
\ The number pad and the first gamepad are on the selected port (2 at the start, F9 swaps); the
\ second gamepad is on the other port. Bits: 1 up, 2 down, 4 left, 8 right, 16 fire.
VARIABLE JOY-PORT 2 JOY-PORT !  VARIABLE PADS-GONE  VARIABLE SHOW-PADS  VARIABLE PADS-SHOWN
: HELD-BITS ( scancode bits -- bits | 0 ) SWAP SCAN-HELD? AND ;
: NUMPAD-BITS ( -- bits )
 SC-KP-8 1 HELD-BITS SC-KP-2 2 HELD-BITS OR SC-KP-5 2 HELD-BITS OR
 SC-KP-4 4 HELD-BITS OR SC-KP-6 8 HELD-BITS OR
 SC-KP-7 5 HELD-BITS OR SC-KP-9 9 HELD-BITS OR SC-KP-1 6 HELD-BITS OR SC-KP-3 10 HELD-BITS OR
 SC-KP-0 16 HELD-BITS OR SC-KP-ENTER 16 HELD-BITS OR ;
: PADS ( -- n ) PADS-GONE @ IF 0 EXIT THEN GAMEPAD-POLL DUP 0< IF DROP 0 TRUE PADS-GONE ! THEN ;
\ Directions from the stick, the hat (1 up, 2 right, 4 down, 8 left) or, on a pad of the standard
\ layout, the buttons 11-14 (up, down, left, right); fire from buttons 0-3.
: PAD-BITS { n | x y hat buttons -- bits }
 0 n GAMEPAD-AXIS TO x 1 n GAMEPAD-AXIS TO y n GAMEPAD-HATS 0> IF 0 n GAMEPAD-HAT TO hat THEN
 n GAMEPAD-BUTTONS TO buttons
 n GAMEPAD-MAPPED? 0= IF \ an axis that was never moved reads -32768
  x -32768 = IF 0 TO x THEN y -32768 = IF 0 TO y THEN 0 TO buttons n GAMEPAD-BUTTONS 15 AND TO buttons
 THEN
 0 y -16384 < hat 1 AND OR IF 1 OR THEN y 16384 > hat 4 AND OR IF 2 OR THEN
 x -16384 < hat 8 AND OR IF 4 OR THEN x 16384 > hat 2 AND OR IF 8 OR THEN
 buttons 11 RSHIFT 15 AND OR buttons 15 AND IF 16 OR THEN
 DUP 3 AND 3 = IF 3 INVERT AND THEN DUP 12 AND 12 = IF 12 INVERT AND THEN ;
: JOYSTICKS-READ ( -- ) { | own other found -- }
 0 JOY1 ! 0 JOY2 ! WINDOW-FOCUSED? 0= IF EXIT THEN
 NUMPAD-BITS TO own PADS TO found
 found 0> IF 0 PAD-BITS own OR TO own THEN
 found 1 > IF 1 PAD-BITS TO other THEN
 JOY-PORT @ 2 = IF own JOY2 ! other JOY1 ! ELSE own JOY1 ! other JOY2 ! THEN
 SHOW-PADS @ IF \ --show-pads: what was read, when it changes
  found 0 MAX 16 LSHIFT JOY1 @ 8 LSHIFT OR JOY2 @ OR DUP PADS-SHOWN @ <> IF
   PADS-SHOWN ! ." Gamepads " found . ." port 1: " JOY1 @ . ." port 2: " JOY2 @ .
   found 0> IF ."  pad 0 hat " 0 GAMEPAD-HATS IF 0 0 GAMEPAD-HAT . THEN ." buttons " 0 GAMEPAD-BUTTONS . THEN CR
  ELSE DROP THEN THEN ;
: SWAP-PORTS ( -- ) 3 JOY-PORT @ - JOY-PORT ! ." Joystick on port " JOY-PORT @ . CR ;
