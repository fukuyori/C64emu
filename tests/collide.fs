\ Sprite collisions and their interrupt bits. sigma tests/collide.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
PAL-MACHINE POWER
: BOOT ( -- ) 300 0 DO FRAME S" READY." SCREEN-HAS? IF LEAVE THEN LOOP ;
: POKE ( byte address -- ) CYCLES @ IO-CYCLE ! WRITE ;
: PEEK ( address -- byte ) CYCLES @ IO-CYCLE ! READ ;
: RAM! ( byte address -- ) RAM + C! ;
BOOT
\ A clear screen; sprites 0 and 1 from $0340 (all set) at Y 60, sprite 0 at X 104.
$0400 RAM + 1000 32 FILL $0340 RAM + 63 $FF FILL
13 $07F8 RAM! 13 $07F9 RAM! 104 $D000 POKE 60 $D001 POKE 60 $D003 POKE
\ Apart: no collision.
200 $D002 POKE 3 $D015 POKE FRAME FRAME $D01E PEEK DROP $D01F PEEK DROP $0F $D019 POKE FRAME
T{ $D01E PEEK $D01F PEEK $D019 PEEK 6 AND -> 0 0 0 }T
\ Overlapping: both bits, interrupt bit 2; the read clears the register.
120 $D002 POKE FRAME
T{ $D01E PEEK $D01E PEEK $D019 PEEK 6 AND -> 3 0 4 }T
\ On a character (a reversed space at row 1, column 10): sprite 0 only, interrupt bit 1.
200 $D002 POKE FRAME $D01E PEEK DROP $0F $D019 POKE $A0 $0432 RAM! FRAME
T{ $D01F PEEK $D019 PEEK 6 AND -> 1 2 }T
\ Behind the character: still a collision.
1 $D01B POKE FRAME
T{ $D01F PEEK -> 1 }T
\ In the bottom border (Y 252, lines 253-273): sprites collide with each other, not with graphics.
0 $D01B POKE 252 $D001 POKE 252 $D003 POKE 120 $D002 POKE FRAME $D01E PEEK DROP $D01F PEEK DROP FRAME
T{ $D01E PEEK $D01F PEEK -> 3 0 }T
PREVIOUS
CHECK-DONE
