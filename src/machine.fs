\ The machine: power on, reset, and one frame of raster lines with the CPU run between events.
VARIABLE FRAMES
\ Run the CPU to a cycle, stopping at CIA underflows that can interrupt.
: CIA-DUE ( -- ) \ bring a chip up to date when its event has come
 CIA1 CIA-NEXT CYCLES @ > 0= IF CIA1 CYCLES @ CIA-SYNC THEN
 CIA2 CIA-NEXT CYCLES @ > 0= IF CIA2 CYCLES @ CIA-SYNC THEN ;
: RUN-UNTIL ( cycle -- )
 BEGIN DUP CYCLES @ > WHILE
  DUP CIA1 CIA-NEXT MIN CIA2 CIA-NEXT MIN RUN CIA-DUE
 REPEAT DROP ;
\ The CPU waits while the VIC uses the bus, from the cycle it would read until the cycle given.
: BUS-WAIT ( from until -- ) SWAP RUN-UNTIL CYCLES @ - DUP 0> IF STALL ELSE DROP THEN ;
: LINE ( -- )
 FRAME-START @ RASTER @ CYCLES/LINE * + { start }
 start RASTER-CHECK
 start 14 + RUN-UNTIL LINE-START
 BADLINE? @ IF start 15 + start 55 + BUS-WAIT THEN
 start 55 + RUN-UNTIL SPRITE-CHECK
 start 58 + RUN-UNTIL LINE-END
 start CYCLES/LINE + RUN-UNTIL NEXT-LINE ;
: FRAME ( -- )
 LINES/FRAME 0 DO LINE LOOP
 CIA1 CYCLES @ CIA-TOD-TICK CIA2 CYCLES @ CIA-TOD-TICK 1 FRAMES +! ;
:NONAME ( reg -- byte ) IO-CYCLE @ SID-READ-AT ; IS SID-READ
:NONAME ( byte reg -- ) IO-CYCLE @ SID-WRITE-AT ; IS SID-WRITE
: RESET-C64 ( -- ) \ the reset line: CPU, CIAs, VIC and SID; RAM stays
 IRQ-RESET 0 PORT-DDR ! $3F PORT-DATA ! -1 BANKING ! PORT-UPDATE
 CIAS-RESET VIC-RESET CYCLES @ SID-RESET RESET ;
: POWER ( -- ) MEMORY-RESET IRQ-RESET 0 CYCLES ! 0 FRAMES ! CIAS-RESET VIC-RESET VIDEO-RESET 0 SID-RESET POWER-ON ;
: PAL-MACHINE ( -- ) PAL PAL-PICTURE SID-PAL ;  : NTSC-MACHINE ( -- ) NTSC NTSC-PICTURE SID-NTSC ;
\ Screen text for headless tests: screen codes at the video matrix as ASCII.
: SCREEN-CHAR ( code -- char ) 127 AND DUP 32 < IF 64 + THEN DUP 96 >= IF DROP [CHAR] ? THEN ;
: TEXT-DUMP ( -- )
 VIC-BANK MATRIX-BASE + RAM +
 25 0 DO 40 0 DO DUP J 40 * I + + C@ SCREEN-CHAR EMIT LOOP CR LOOP DROP ;
: SCREEN-HAS? ( c-addr u -- flag ) \ ASCII text in screen codes anywhere on the screen
 { a n } VIC-BANK MATRIX-BASE + RAM + { s }
 1000 n - 0 MAX 0 ?DO
  TRUE n 0 ?DO s J I + + C@ 63 AND a I + C@ 63 AND <> IF DROP FALSE LEAVE THEN LOOP
  IF TRUE UNLOOP EXIT THEN
 LOOP FALSE ;
