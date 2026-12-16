\ Sprite DMA takes CPU cycles: a counting loop runs slower with sprites shown. sigma tests/dma.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: POKE ( byte address -- ) CYCLES @ IO-CYCLE ! WRITE ;
: RAM! ( byte address -- ) RAM + C! ;
: TEXT ( a n -- ) DUP ALLOCATE THROW SWAP 2DUP 2>R MOVE 2R> TYPE-TEXT ;
: RUN-FRAMES ( n -- ) 0 ?DO FRAME TYPE-FEED LOOP ;
: COUNTER ( -- n ) $FB RAM + C@ $FC RAM + C@ 8 LSHIFT OR ;
\ Cycles of the loop in one frame: 8 cycles an iteration (INC zp 5, BNE taken 3).
: LOOP-CYCLES ( -- n ) FRAME COUNTER FRAME COUNTER SWAP - $FFFF AND 8 * ;
BOOT
\ $C000: SEI / loop: INC $FB / BNE loop / INC $FC / JMP loop
CREATE CODE $78 C, $E6 C, $FB C, $D0 C, $FC C, $E6 C, $FC C, $4C C, $01 C, $C0 C,
CODE $C000 RAM + 10 MOVE
S\" SYS49152\n" TEXT 30 RUN-FRAMES
LOOP-CYCLES CONSTANT NONE
\ Sprite 0 alone, 21 lines: 5 cycles a line.
13 $07F8 RAM! 100 $D001 POKE 1 $D015 POKE FRAME
LOOP-CYCLES CONSTANT ONE
\ All eight, 21 lines: cycles 55-73, 19 a line.
: ALL ( -- ) 8 0 DO 13 $07F8 I + RAM! 100 $D001 I 2* + POKE LOOP $FF $D015 POKE ;
ALL FRAME
LOOP-CYCLES CONSTANT EIGHT
: NEAR ( n expected -- flag ) - ABS 12 <= ;
T{ NONE ONE - 105 NEAR -> TRUE }T
T{ NONE EIGHT - 399 NEAR -> TRUE }T
.( frame cycles without sprites, one, eight: ) NONE . ONE . EIGHT . CR
PREVIOUS
CHECK-DONE
