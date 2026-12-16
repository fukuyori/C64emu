\ Boot to BASIC without a window. Run from the project root: sigma tests/boot.fs [pal|ntsc]
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
VARIABLE BOOT-US
: BOOT ( -- frames ) \ frames until READY. is on the screen, at most 300
 POWER UTIME DROP
 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP
 UTIME DROP SWAP - BOOT-US ! FRAMES @ ;
: REPORT ( -- )
 ." frames " FRAMES @ . ." cycles " CYCLES @ . ." host ms " BOOT-US @ 1000 / .
 ." emulated ms " CYCLES @ 1000 CPU-HZ */ . CR TEXT-DUMP ;
PAL
T{ BOOT 300 < -> TRUE }T  REPORT
T{ S" **** COMMODORE 64 BASIC V2 ****" SCREEN-HAS? -> TRUE }T
T{ S" 38911 BASIC BYTES FREE" SCREEN-HAS? -> TRUE }T
\ Picture: light blue border, blue background; the R of READY. (text row 5, line 51 + 40) in light blue.
: PIXEL ( x line -- color ) FIRST-LINE - WIDTH * + PICTURE + C@ ;
FRAME \ the picture of the frame that wrote READY. was drawn before it
T{ 0 20 PIXEL 10 100 PIXEL 200 100 PIXEL -> 14 14 6 }T
T{ 33 92 PIXEL 39 92 PIXEL -> 14 6 }T
\ Raster interrupt through the KERNAL vector $0314: INC $FB, acknowledge, JMP $EA31.
: POKES ( bytes... n address -- ) SWAP 0 ?DO TUCK RAM + C! 1- LOOP DROP ;
: CODE! ( b1 .. bn n address -- ) OVER 1- + POKES ;
$E6 $FB $A9 $01 $8D $19 $D0 $4C $31 $EA 10 $C000 CODE!
: RASTER-IRQ ( -- count )
 0 $FB RAM + C! $00 $0314 RAM + C! $C0 $0315 RAM + C!
 100 $12 VIC-REGS + C! $11 VIC-REGS + DUP C@ $7F AND SWAP C! \ the KERNAL leaves $9B: line 311
 1 IRQ-MASK ! CYCLES @ IO-CYCLE ! $7F 13 CIA1-WRITE \ CIA1 off: only the VIC
 10 0 DO FRAME LOOP $FB RAM + C@ ;
T{ RASTER-IRQ -> 10 }T
NTSC
T{ BOOT 300 < -> TRUE }T  REPORT
T{ S" 38911 BASIC BYTES FREE" SCREEN-HAS? -> TRUE }T
PAL
PREVIOUS
CHECK-DONE
