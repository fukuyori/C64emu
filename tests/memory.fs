\ Memory map and 6510 port. Run from the project root: sigma tests/memory.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
MEMORY-RESET
\ After reset the port is all input: all ROMs and I/O visible.
T{ RAM C@ -> 0 }T
T{ 1 RAM + C@ -> $17 }T
T{ $A000 READ -> BASIC-ROM C@ }T
T{ $E000 READ -> KERNAL-ROM C@ }T
T{ $FFFC READ -> $E2 }T  T{ $FFFD READ -> $FC }T   \ reset vector of 901227-03
\ The KERNAL sets DDR $2F and data $37.
T{ $2F 0 WRITE $37 1 WRITE 1 RAM + C@ -> $37 }T
\ Writes under ROM go to RAM.
T{ $55 $A123 WRITE $A123 READ -> BASIC-ROM $123 + C@ }T
T{ RAM $A123 + C@ -> $55 }T
\ $36: BASIC out, KERNAL in.
T{ $36 1 WRITE $A123 READ -> $55 }T
T{ $E000 READ -> KERNAL-ROM C@ }T
\ $35: RAM at $A000 and $E000, I/O at $D000.
T{ $35 1 WRITE $E000 READ -> RAM $E000 + C@ }T
\ $33: CHARGEN at $D000.
T{ $33 1 WRITE $D000 READ -> CHAR-ROM C@ }T
T{ $D800 READ -> CHAR-ROM $800 + C@ }T
\ $34: all RAM.
T{ $AA $D000 WRITE $34 1 WRITE $D000 READ -> $AA }T
\ Color RAM at $D800 with I/O in.
T{ $37 1 WRITE 7 $D800 WRITE COLOR-RAM C@ -> 7 }T
\ Inputs read as pull-ups: DDR 0 gives $17 for bits 0-2 and 4, whatever the data.
T{ 0 0 WRITE 1 RAM + C@ -> $17 }T
T{ $2F 0 WRITE 0 1 WRITE 1 RAM + C@ -> $10 }T
\ VIC view: CHARGEN in banks 0 and 2 only.
T{ 0 $1000 VIC-BYTE -> CHAR-ROM C@ }T
T{ $8000 $1000 VIC-BYTE -> CHAR-ROM C@ }T
T{ $55 $5000 RAM + C! $4000 $1000 VIC-BYTE -> $55 }T
\ Wrong images are refused.
T{ S" roms/c-64-basic.rom" ' LOAD-KERNAL CATCH NIP NIP -> UNSUPPORTED }T
T{ S" roms/c-64-chargen.rom" ' LOAD-KERNAL CATCH NIP NIP -> BAD-FILE }T
PREVIOUS
CHECK-DONE
