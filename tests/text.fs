\ Typing a text through the keyboard buffer, and the screen as text. sigma tests/text.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: RUN-FRAMES ( n -- ) 0 ?DO FRAME TYPE-FEED LOOP ;
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: TEXT ( a n -- ) DUP ALLOCATE THROW SWAP 2DUP 2>R MOVE 2R> TYPE-TEXT ;
T{ CHAR a >PETSCII CHAR Z >PETSCII CHAR \ >PETSCII CHAR _ >PETSCII CHAR { >PETSCII 10 >PETSCII 9 >PETSCII
 -> 65 90 92 95 -1 13 32 }T
BOOT
\ Two lines of more than 10 characters each, CR LF and LF, lower case.
CREATE PROGRAM-TEXT S\" 10 print \"hello, world\"\r\n20 print 6*7\nrun\n" DUP C, HERE SWAP DUP ALLOT MOVE
PROGRAM-TEXT COUNT TEXT 200 RUN-FRAMES
T{ S" HELLO, WORLD" SCREEN-HAS? S"  42 " SCREEN-HAS? TYPING? -> TRUE TRUE FALSE }T
\ The screen as text: the first line is empty, the third the banner; no spaces at the ends.
SCREEN>TEXT CONSTANT SCREEN# CONSTANT SCREEN-ADDR
T{ SCREEN-ADDR C@ -> 10 }T
T{ SCREEN-ADDR 1+ 4 S"     " COMPARE -> 0 }T
: HAS-TEXT? ( a n -- flag ) SCREEN-ADDR SCREEN# 2SWAP SEARCH NIP NIP ;
T{ S" **** COMMODORE 64 BASIC V2 ****" HAS-TEXT? S\" READY.\n" HAS-TEXT? S" READY. " HAS-TEXT? -> TRUE TRUE FALSE }T
T{ SCREEN-ADDR SCREEN# + 1- C@ -> 10 }T
\ Saved to a file and read back.
S" build/text-test.txt" SAVE-SCREEN-TEXT
T{ S" build/text-test.txt" 4096 SLURP NIP SCREEN# = -> TRUE }T
PREVIOUS
CHECK-DONE
