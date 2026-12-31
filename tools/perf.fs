\ Time per frame, split into SID samples, drawing and the rest (CPU, CIAs, VIC lines). Headless.
\   sigma tools/perf.fs [--ntsc] [--scene idle|voices|filter|sprites|spread] [--frames N] [--total] [FILE.prg]
\ One scene a run. Each measurement starts again from power-on and times the same frames.
\ With a PRG, it is loaded and run at READY. and the scene is set 600 frames later.
\ --total leaves out the second measurement, without drawing.
INCLUDE src/c64.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
CREATE SBUF 4096 2* ALLOT
CREATE PRG-NAME 4096 ALLOT VARIABLE PRG-LEN
2000 CONSTANT MAX-FRAMES CREATE TIMES MAX-FRAMES CELLS ALLOT
VARIABLE MEASURED 200 MEASURED !
VARIABLE SOUND-US VARIABLE TOTAL-ONLY

\ ---- Scenes
: SID-POKE ( byte reg -- ) CYCLES @ SID-WRITE-AT ;
: IDLE ( -- ) ;
: VOICES ( -- ) \ three pulse voices of different pitch, held
 3 0 DO
  $25 I 7 * SID-POKE  $11 I 5 * + I 7 * 1+ SID-POKE  8 I 7 * 3 + SID-POKE
  $09 I 7 * 5 + SID-POKE  $F0 I 7 * 6 + SID-POKE  $41 I 7 * 4 + SID-POKE
 LOOP 15 24 SID-POKE ;
: FILTERED ( -- ) VOICES 64 22 SID-POKE $F7 23 SID-POKE $1F 24 SID-POKE ;
: SPRITES ( -- ) \ and eight sprites side by side, expanded both ways
 FILTERED 1024 0 DO $AA RAM $3000 + I + C! LOOP
 8 0 DO
  $C0 RAM $7F8 + I + C!  30 I 28 * + VIC-REGS I 2* + C!  120 VIC-REGS I 2* 1+ + C!
  7 VIC-REGS $27 + I + C!
 LOOP 255 VIC-REGS $15 + C! 255 VIC-REGS $17 + C! 255 VIC-REGS $1D + C! ;
: SPREAD ( -- ) \ eight sprites of normal size, one below the other, as in many games
 SPRITES 0 VIC-REGS $17 + C! 0 VIC-REGS $1D + C!
 8 0 DO 60 I 22 * + VIC-REGS I 2* 1+ + C! LOOP ;
VARIABLE SCENE ' IDLE SCENE !
: SCENE! ( c-addr u -- )
 2DUP S" idle" COMPARE 0= IF 2DROP ['] IDLE SCENE ! EXIT THEN
 2DUP S" voices" COMPARE 0= IF 2DROP ['] VOICES SCENE ! EXIT THEN
 2DUP S" filter" COMPARE 0= IF 2DROP ['] FILTERED SCENE ! EXIT THEN
 2DUP S" sprites" COMPARE 0= IF 2DROP ['] SPRITES SCENE ! EXIT THEN
 2DUP S" spread" COMPARE 0= IF 2DROP ['] SPREAD SCENE ! EXIT THEN
 ." Unknown scene: " TYPE CR 1 ABORT" bad argument" ;
: ARG-NUMBER ( c-addr u -- n ) 0. 2SWAP >NUMBER 2DROP DROP ;
: ARGS ( -- ) PAL-MACHINE BEGIN NEXT-ARG DUP WHILE
  2DUP S" --ntsc" COMPARE 0= IF 2DROP NTSC-MACHINE ELSE
  2DUP S" --scene" COMPARE 0= IF 2DROP NEXT-ARG SCENE! ELSE
  2DUP S" --frames" COMPARE 0= IF 2DROP NEXT-ARG ARG-NUMBER 1 MAX MAX-FRAMES MIN MEASURED ! ELSE
  2DUP S" --total" COMPARE 0= IF 2DROP TRUE TOTAL-ONLY ! ELSE
   DUP PRG-LEN ! PRG-NAME SWAP MOVE THEN THEN THEN THEN REPEAT 2DROP ;

\ ---- Measurement
: STEP ( -- ) FRAME TYPE-FEED SBUF CYCLES @ SID-RENDER-TO DROP ;
: RUN-FRAMES ( n -- ) 0 ?DO STEP LOOP ;
: PREPARE ( -- ) \ power-on to the first frame that is timed
 POWER 300 0 DO STEP S" READY." SCREEN-HAS? IF LEAVE THEN LOOP
 PRG-LEN @ IF PRG-NAME PRG-LEN @ LOAD-PRG
  S\" RUN\r" DUP ALLOCATE THROW SWAP 2DUP 2>R MOVE 2R> TYPE-TEXT 600 RUN-FRAMES
 ELSE 60 RUN-FRAMES THEN
 SCENE @ EXECUTE 50 RUN-FRAMES ;
: US ( -- us ) UTIME DROP ;
: TIMED-FRAME ( -- us )
 US FRAME TYPE-FEED US SBUF CYCLES @ SID-RENDER-TO DROP US ( start middle end )
 DUP ROT - SOUND-US +! SWAP - ;
: MEASURE ( -- ) PREPARE 0 SOUND-US ! MEASURED @ 0 DO TIMED-FRAME TIMES I CELLS + ! LOOP ;
: AVERAGE ( -- us ) 0 MEASURED @ 0 DO TIMES I CELLS + @ + LOOP MEASURED @ / ;
: SORT-TIMES ( -- ) \ insertion sort
 MEASURED @ 1 ?DO
  TIMES I CELLS + @ I ( value place )
  BEGIN DUP 0> IF 2DUP 1- CELLS TIMES + @ < ELSE FALSE THEN WHILE
   DUP 1- CELLS TIMES + @ OVER CELLS TIMES + ! 1-
  REPEAT CELLS TIMES + !
 LOOP ;
: PERCENTILE ( p -- us ) MEASURED @ 1- 100 */ CELLS TIMES + @ ;
: REPORT ( -- )
 ARGS MEASURE
 ." budget us " 1000000 LINES/FRAME CYCLES/LINE * CPU-HZ */ .
 ." frame us " AVERAGE . ." SID us " SOUND-US @ MEASURED @ / .
 SORT-TIMES ." median " 50 PERCENTILE . ." p95 " 95 PERCENTILE . ." p99 " 99 PERCENTILE .
 TOTAL-ONLY @ IF CR EXIT THEN
 ['] RENDER-LINE >BODY @ ['] NOOP IS RENDER-LINE MEASURE IS RENDER-LINE
 ." without drawing us " AVERAGE . CR ;
REPORT BYE
