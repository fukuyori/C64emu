\ SID through the bus: writes at $D400 reach the samples of a frame. sigma tests/audio.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
CREATE BUF 4096 2* ALLOT
: RENDER ( -- n ) BUF CYCLES @ SID-RENDER-TO ;
: PEAK ( n -- peak ) 0 SWAP 0 ?DO BUF I 2* + W@ DUP $8000 AND IF $10000 - THEN ABS MAX LOOP ;
: POKE ( byte address -- ) CYCLES @ IO-CYCLE ! WRITE ;
: SILENT-FRAME ( -- n ) FRAME RENDER ;
PAL-MACHINE POWER
: BOOT ( -- ) 120 0 DO FRAME RENDER DROP LOOP ;
BOOT
T{ SILENT-FRAME PEAK -> 0 }T
\ Voice 1: frequency $1CD6 (about 440 Hz on PAL), attack 0 / sustain 15, sawtooth with gate, volume 15.
$D6 $D400 POKE $1C $D401 POKE $00 $D405 POKE $F0 $D406 POKE $21 $D404 POKE $0F $D418 POKE
T{ SILENT-FRAME DUP 950 970 WITHIN SWAP PEAK 1000 > -> TRUE TRUE }T
\ Mirror: $D420 is $D400 again; reading a write-only register gives 0, OSC3 moves.
T{ $D41B READ DROP $D400 READ -> 0 }T
\ NTSC: 802 or 803 samples a frame (17095 cycles at 1022727 Hz).
NTSC-MACHINE POWER BOOT
T{ SILENT-FRAME 802 804 WITHIN -> TRUE }T
\ Ten frames without taking the samples: at most 4096 are handed out, the rest are counted.
: TEN ( -- ) 10 0 DO FRAME LOOP ;
TEN 0 SID-DROPPED !
T{ RENDER SID-DROPPED @ 0> -> 4096 TRUE }T
PAL-MACHINE
PREVIOUS
CHECK-DONE
