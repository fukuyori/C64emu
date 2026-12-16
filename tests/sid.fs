\ SID adapter: clock, combined waveforms, emulator interface. Run from the project root: sigma tests/sid.fs
INCLUDE tests/check.fs
ALSO C64
[UNDEFINED] SID-RESET [IF] ALSO C64 DEFINITIONS INCLUDE src/sid/sid.fs PREVIOUS DEFINITIONS [THEN]
DECIMAL
CREATE BUF 2048 2 * ALLOT
: S@ ( index -- s16 ) 2 * BUF + DUP C@ SWAP 1+ C@ 8 LSHIFT OR DUP 32767 > IF 65536 - THEN ;
VARIABLE AT
: W ( byte reg -- ) AT @ SID-WRITE-AT ;
: RENDER ( cycle -- n ) BUF SWAP SID-RENDER-TO ;
\ Expected samples in d cycles after the reset: SI-CPU / 48000 cycles a sample.
: EXPECT ( d -- n ) 48000 SI-CPU */ ;
: NEAR? ( a b -- f ) - ABS 1 <= ;

\ A sawtooth at register value 4389 on voice 1: 4389 * 985248 / 2^24 = 257.7 Hz.
SID-PAL 1000 SID-RESET 1000 AT !
4389 255 AND 0 W 4389 8 RSHIFT 1 W
$00 5 W $F0 6 W 15 24 W $21 4 W
VARIABLE UPS VARIABLE PEAK VARIABLE PREV VARIABLE TOTAL
: SCAN-BUF ( n -- )               \ count upward zero crossings and the peak in BUF
 0 ?DO I S@ DUP ABS PEAK @ MAX PEAK ! DUP 0>= PREV @ 0< AND IF 1 UPS +! THEN PREV ! LOOP ;
: ONE-SECOND ( frame -- )      \ render 1 s from cycle 1000 in frames, scanning the samples
 0 UPS ! 0 PEAK ! -1 PREV ! 0 TOTAL !
 1000 BEGIN OVER + 1000 SI-CPU + MIN DUP RENDER DUP TOTAL +! SCAN-BUF
 DUP 1000 SI-CPU + >= UNTIL 2DROP ;
19656 ONE-SECOND
T{ TOTAL @ -> 48000 }T                          \ one second of cycles is exactly 48000 samples
T{ PEAK @ 5000 > -> TRUE }T                     \ not silent
T{ UPS @ 257 - ABS 2 <= -> TRUE }T              \ about 258 periods
.( saw 257.7 Hz: periods ) UPS @ . .( peak ) PEAK @ . CR

\ Sample counts per video frame. 50 PAL frames of 19656 cycles are 0.9975 s, not 1 s.
VARIABLE START
: RENDER-FRAMES ( frames cycles -- total )
 0 ROT 0 ?DO OVER I 1+ * START @ + RENDER + LOOP NIP ;
SID-PAL 5000 SID-RESET 5000 START !
T{ 50 19656 RENDER-FRAMES 50 19656 * EXPECT NEAR? -> TRUE }T
.( PAL 50 frames: ) 50 19656 * EXPECT . CR
T{ 5000 SI-CPU + RENDER  SI-CPU 50 19656 * - EXPECT NEAR? -> TRUE }T   \ the rest of the second
SID-NTSC 5000 SID-RESET
T{ 60 17095 RENDER-FRAMES 60 17095 * EXPECT NEAR? -> TRUE }T
.( NTSC 60 frames: ) 60 17095 * EXPECT . CR
SID-NTSC 0 SID-RESET 0 START !
\ One second in steps of 1/100 s (BUF holds 2048 samples).
: SECOND ( -- n ) 0 100 0 DO I 1+ SI-CPU * 100 / RENDER + LOOP ;
T{ SECOND -> 48000 }T
SID-PAL 0 SID-RESET
: PAL-10 ( -- n ) 0 500 0 DO BUF I 1+ SI-CPU * 50 / SID-RENDER-TO + LOOP ;
T{ PAL-10 -> 480000 }T                          \ ten seconds; the fraction is kept between calls
\ A frame size that does not divide the clock: 1000 frames of 19656 cycles.
SID-PAL 0 SID-RESET 0 START !
T{ 1000 19656 RENDER-FRAMES -> 1000 19656 * 48000 * 985248 / }T

\ Combined waveforms are accepted and are the AND of the parts.
SID-PAL 0 SID-RESET 0 AT !
$00 7 W $40 8 W $00 9 W $08 10 W $00 12 W $F0 13 W
T{ $31 11 W $51 11 W $61 11 W $71 11 W $91 11 W $F1 11 W -> }T
100 AT ! T{ $61 11 W 20000 RENDER 0> -> TRUE }T
: PART ( bit -- w12 ) >R 1 1 0 SI@ 1 SI-CONTROL R> SI-WAVE1 ;   \ voice 2 alone as that waveform
T{ 1 SI-WAVE -> 32 PART 64 PART AND }T
20500 AT ! $31 11 W 21000 RENDER DROP
T{ 1 SI-WAVE -> 16 PART 32 PART AND }T
T{ 1 SI-WAVE 16 PART 32 PART = = -> FALSE }T     \ not just one of the parts

\ Reads: OSC3 follows a sawtooth on voice 3, write-only registers read 0, paddles $FF.
SID-PAL 0 SID-RESET 0 AT !
$00 14 W $10 15 W $20 18 W                      \ voice 3: frequency $1000, sawtooth, no gate
: OSC3-SEQ ( -- a b c ) 27 1000 SID-READ-AT 27 2000 SID-READ-AT 27 3000 SID-READ-AT ;
T{ OSC3-SEQ ROT OVER < >R < R> AND -> TRUE }T   \ rising: period 4096 cycles
T{ 28 3000 SID-READ-AT -> 0 }T                     \ no gate: envelope 0
T{ 25 3000 SID-READ-AT 26 3000 SID-READ-AT -> 255 255 }T
: WRITE-ONLY ( -- ok ) TRUE 25 0 DO I 3000 SID-READ-AT 0= AND LOOP 32 29 DO I 3000 SID-READ-AT 0= AND LOOP ;
T{ WRITE-ONLY -> TRUE }T
T{ 99 25 3000 SID-WRITE-AT 99 31 3000 SID-WRITE-AT -> }T   \ ignored
T{ 4000 RENDER 4000 EXPECT NEAR? -> TRUE }T      \ the samples of the reads are not lost

\ More than 1024 writes in one frame, and at one cycle, never throw and lose no samples.
SID-PAL 0 SID-RESET
: FLOOD ( -- ) 3000 0 DO I 255 AND 0 I 6 * SID-WRITE-AT LOOP 2000 0 DO I 1 20000 SID-WRITE-AT LOOP ;
T{ ' FLOOD CATCH -> 0 }T
T{ 20000 RENDER 20000 EXPECT NEAR? -> TRUE }T  \ the samples up to the flood come first
T{ SID-DROPPED @ -> 0 }T

\ Host time for 1 s of sound: three voices, filter on.
SID-PAL 0 SID-RESET 0 AT !
4389 255 AND 0 W 4389 8 RSHIFT 1 W $41 4 W $08 3 W $09 5 W $F0 6 W
5000 255 AND 7 W 5000 8 RSHIFT 8 W $21 11 W $09 12 W $F0 13 W
7000 255 AND 14 W 7000 8 RSHIFT 15 W $11 18 W $09 19 W $F0 20 W
$00 21 W $40 22 W $F7 23 W $1F 24 W
VARIABLE T0 VARIABLE COUNTED
: TIMED ( -- ) 0 52 1 DO I 19656 * 985248 MIN RENDER + LOOP COUNTED ! ;
UTIME DROP T0 ! TIMED UTIME DROP T0 @ - T0 !
T{ COUNTED @ -> 48000 }T
.( render 1 s, 3 voices + filter: ) T0 @ . .( us) CR
CHECK-DONE
