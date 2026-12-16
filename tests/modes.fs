\ The VIC display modes, drawn from registers and memory set directly. sigma tests/modes.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: POKE ( byte address -- ) CYCLES @ IO-CYCLE ! WRITE ;
: RAM! ( byte address -- ) RAM + C! ;
\ Pixel px of the first line of the character cell at row 0, column 0 (raster 51).
: PIXEL ( px -- color ) 51 FIRST-LINE - WIDTH * 32 + + PICTURE + C@ ;
: PIXELS ( -- c0 .. c7 ) 8 0 DO I PIXEL LOOP ;
: SHOW ( -- ) FRAME FRAME ;
BOOT
\ Characters at $2000, screen at $0400; character 1 is %00011011 on its first line.
$18 $D018 POKE $1B $2008 RAM! 1 $0400 RAM!
6 $D021 POKE 2 $D022 POKE 3 $D023 POKE 4 $D024 POKE
\ Standard text: foreground color 5 where the bits are set.
5 COLOR-RAM C! SHOW
T{ PIXELS -> 6 6 6 5 5 6 5 5 }T
\ Multicolor text: color 8+7 gives pairs 00 01 10 11 = background 0, 1, 2 and color 7.
$D8 $D016 POKE 15 COLOR-RAM C! SHOW
T{ PIXELS -> 6 6 2 2 3 3 7 7 }T
\ ... and a color below 8 is drawn as standard text.
5 COLOR-RAM C! SHOW
T{ PIXELS -> 6 6 6 5 5 6 5 5 }T
\ Extended background: character 1+64 has the glyph of 1 on background 1 ($D022).
$C8 $D016 POKE $5B $D011 POKE $41 $0400 RAM! SHOW
T{ PIXELS -> 2 2 2 5 5 2 5 5 }T
$C1 $0400 RAM! SHOW
T{ 0 PIXEL -> 4 }T
\ Hires bitmap at $2000: the screen byte gives foreground (high nybble) and background.
$3B $D011 POKE $F0 $2000 RAM! $52 $0400 RAM! SHOW
T{ PIXELS -> 5 5 5 5 2 2 2 2 }T
\ Multicolor bitmap: 00 background 0, 01 screen high, 10 screen low, 11 color RAM.
$D8 $D016 POKE $1B $2000 RAM! 7 COLOR-RAM C! SHOW
T{ PIXELS -> 6 6 5 5 2 2 7 7 }T
\ Invalid mode (ECM and BMM): black.
$C8 $D016 POKE $7B $D011 POKE SHOW
T{ PIXELS -> 0 0 0 0 0 0 0 0 }T
\ Back to text.
$1B $D011 POKE $15 $D018 POKE SHOW
T{ S" READY." SCREEN-HAS? -> TRUE }T
PREVIOUS
CHECK-DONE
