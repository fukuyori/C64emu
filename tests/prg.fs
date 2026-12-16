\ PRG loading: BASIC at $0801 (pointers set, RUN works) and machine code elsewhere. sigma tests/prg.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: RUN-FRAMES ( n -- ) 0 ?DO FRAME TYPE-FEED LOOP ;
: TEXT ( a n -- ) DUP ALLOCATE THROW SWAP 2DUP 2>R MOVE 2R> TYPE-TEXT ;
: RAM-W@ ( address -- n ) RAM + DUP C@ SWAP 1+ C@ 8 LSHIFT OR ;
: WRITE-BYTES ( a n name len -- ) W/O BIN CREATE-FILE THROW >R R@ WRITE-FILE THROW R> CLOSE-FILE THROW ;
\ 10 PRINT 6*7 : $0801 link $080A, line 10, PRINT token $99, 6, * token $AC, 7, end of line, end of program.
CREATE BASIC-PRG $01 C, $08 C, $0A C, $08 C, $0A C, $00 C, $99 C, CHAR 6 C, $AC C, CHAR 7 C, 0 C, 0 C, 0 C,
BASIC-PRG 13 S" build/test-basic.prg" WRITE-BYTES
CREATE CODE-PRG $00 C, $C0 C, $A9 C, $2A C, $60 C,
CODE-PRG 5 S" build/test-code.prg" WRITE-BYTES
BOOT
S" build/test-basic.prg" LOAD-PRG
T{ PRG-START @ PRG-END @ $2D RAM-W@ $2F RAM-W@ $31 RAM-W@ -> $0801 $080C $080C $080C $080C }T
S\" RUN\r" TEXT 60 RUN-FRAMES
T{ S"  42 " SCREEN-HAS? -> TRUE }T
S" build/test-code.prg" LOAD-PRG
T{ PRG-START @ PRG-END @ $C000 RAM + C@ $C002 RAM + C@ $2D RAM-W@ -> $C000 $C003 $A9 $60 $080C }T
\ Too short, and past $FFFF.
CREATE SHORT $00 C, $C0 C,  SHORT 2 S" build/test-short.prg" WRITE-BYTES
T{ S" build/test-short.prg" ['] LOAD-PRG CATCH NIP NIP -> BAD-FILE }T
CREATE HIGH $FF C, $FF C, 1 C, 2 C,  HIGH 4 S" build/test-high.prg" WRITE-BYTES
T{ S" build/test-high.prg" ['] LOAD-PRG CATCH NIP NIP -> BAD-FILE }T
PREVIOUS
CHECK-DONE
