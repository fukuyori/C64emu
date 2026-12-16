\ Sprites: position, height, expansion, multicolor, priority. sigma tests/sprites.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: POKE ( byte address -- ) CYCLES @ IO-CYCLE ! WRITE ;
: RAM! ( byte address -- ) RAM + C! ;
: PIXEL ( x y -- color ) WIDTH * + PICTURE + C@ ; \ picture coordinates
: SHOW ( -- ) FRAME FRAME ;
BOOT
\ A clear screen (blue background 6), sprite 0 from $0340 (pointer 13), color 1, at X 104, Y 60:
\ picture X 112, picture lines 61-81 (picture line = raster - 16).
$0400 RAM + 1000 32 FILL $0340 RAM + 63 $FF FILL
13 $07F8 RAM! 104 $D000 POKE 60 $D001 POKE 1 $D027 POKE 1 $D015 POKE SHOW
T{ 112 45 PIXEL 135 45 PIXEL 136 45 PIXEL 111 45 PIXEL -> 1 1 6 6 }T
T{ 112 44 PIXEL 112 65 PIXEL 112 66 PIXEL -> 6 1 6 }T
\ Expanded in X and Y: 48 pixels wide, 42 lines high.
3 $D017 POKE 1 $D01D POKE SHOW
T{ 159 45 PIXEL 160 45 PIXEL 112 86 PIXEL 112 87 PIXEL -> 1 6 1 6 }T
0 $D017 POKE 0 $D01D POKE
\ The first line %11110000 %00001111 %00000000: pixels 0-3 and 12-15.
$F0 $0340 RAM! $0F $0341 RAM! 0 $0342 RAM! SHOW
T{ 115 45 PIXEL 116 45 PIXEL 124 45 PIXEL 128 45 PIXEL -> 1 6 1 6 }T
\ Multicolor: %00011011 = transparent, $D025, sprite color, $D026; two pixels each.
$1B $0340 RAM! 0 $0341 RAM! 2 $D025 POKE 5 $D026 POKE 1 $D01C POKE SHOW
T{ 112 45 PIXEL 114 45 PIXEL 116 45 PIXEL 118 45 PIXEL 119 45 PIXEL -> 6 2 1 5 5 }T
0 $D01C POKE $FF $0340 RAM! $FF $0341 RAM!
\ X above 255 with the MSB ($D010); 504-511 are left of 0 on PAL.
1 $D010 POKE 4 $D000 POKE SHOW
T{ 268 45 PIXEL 267 45 PIXEL -> 1 6 }T
\ Priority: a reversed space (all foreground, color 2) at row 1, column 10 = picture X 112-119,
\ lines 59-66. In front by default, behind with $D01B.
0 $D010 POKE 104 $D000 POKE $A0 $0432 RAM! 2 COLOR-RAM 50 + C! SHOW
T{ 112 45 PIXEL 120 45 PIXEL -> 1 1 }T
1 $D01B POKE SHOW
T{ 112 45 PIXEL 120 45 PIXEL -> 2 1 }T
0 $D01B POKE
\ Sprite 0 is in front of sprite 1.
13 $07F9 RAM! 104 $D002 POKE 60 $D003 POKE 7 $D028 POKE 3 $D015 POKE SHOW
T{ 112 45 PIXEL -> 1 }T
\ Disabled: gone.
0 $D015 POKE SHOW
T{ 112 45 PIXEL -> 2 }T
PREVIOUS
CHECK-DONE
