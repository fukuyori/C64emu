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
\ Sprite DMA: sprite n uses the bus at cycles 58+2n and 59+2n and stops the CPU from three cycles
\ before (the CPU is stopped also for writes there, unlike the chip). Bit k: cycle 55+k is taken;
\ cycles past the end of the line are at the start of the next one. The instruction running when
\ the bus is taken goes on after it, so the whole span is added to the time.
VARIABLE DMA-BUSY
: DMA-MASK ( sprites -- mask ) 0 8 0 DO OVER I SPRITE-BIT AND IF %11111 I 2* LSHIFT OR THEN LOOP NIP ;
CREATE DMA-MASKS :NONAME 256 0 DO I DMA-MASK , LOOP ; EXECUTE
: DMA-CYCLES ( -- mask ) SPRITE-DMA @ CELLS DMA-MASKS + @ ;
: DMA-WAIT ( from until -- ) OVER RUN-UNTIL SWAP - STALL ;
: BUSY-SPANS { base mask k0 k1 | s -- } \ spans of taken cycles that start at base+k0 .. base+k1-1
 -1 TO s
 20 0 DO mask I RSHIFT 1 AND IF s 0< IF I TO s THEN
  ELSE s 0< 0= IF s k0 k1 WITHIN IF base s + base I + DMA-WAIT THEN -1 TO s THEN THEN LOOP ;
: LINE ( -- )
 FRAME-START @ RASTER @ CYCLES/LINE * + { start }
 start RASTER-CHECK
 start 14 + RUN-UNTIL LINE-START
 BADLINE? @ IF start 15 + start 55 + BUS-WAIT THEN
 start 55 + RUN-UNTIL SPRITE-CHECK DMA-CYCLES DMA-BUSY !
 DMA-BUSY @ IF start 55 + DMA-BUSY @ 0 3 BUSY-SPANS THEN
 start 58 + RUN-UNTIL LINE-END
 DMA-BUSY @ IF start 55 + DMA-BUSY @ 3 20 BUSY-SPANS THEN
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
