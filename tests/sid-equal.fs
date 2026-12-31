\ The ways to advance the SID model must give the same samples and state. The reference is
\ SI-SLOW 1, one cycle at a time; 0 takes SI-DIRECT where it can, 2 always SI-FAST. Run from the project root: sigma tests/sid-equal.fs
INCLUDE tests/check.fs
REQUIRE-EXTENSION ALSO EXTENSION ALSO C64
DECIMAL
VARIABLE SEED
: RND ( n -- 0..n-1 ) SEED @ 1103515245 * 12345 + $7FFFFFFF AND DUP SEED ! 8 RSHIFT SWAP MOD ;
VARIABLE SUM VARIABLE HCELL
: HASH ( addr n -- ) SUM @ -ROT CRC32 SUM ! ;
: HASH-CELL ( n -- ) HCELL ! HCELL 1 CELLS HASH ;
CREATE BUF 4096 2* ALLOT
VARIABLE AT       \ the cycle of the scenario
VARIABLE THE-MODE \ value of SI-SLOW
: START ( cycle -- ) DUP AT ! SID-RESET THE-MODE @ SI-SLOW ! 0 SUM ! 12345 SEED ! ;
\ SI-RISE is a work area of SI-PHASES and is not compared.
: STATE-HASH ( -- )
 SI-STATE 30 CELLS HASH SI-LOW @ HASH-CELL SI-BAND @ HASH-CELL SI-FRACTION @ HASH-CELL
 SI-CYCLE @ HASH-CELL SID-NEXT @ HASH-CELL SI-CLIPS @ HASH-CELL SI-FILTER-LIMITS @ HASH-CELL ;
: RENDER ( -- ) BUF AT @ SID-RENDER-TO DUP HASH-CELL BUF SWAP 2* HASH STATE-HASH ;
: W ( byte reg -- ) AT @ SID-WRITE-AT ;
: R ( reg -- ) AT @ SID-READ-AT HASH-CELL ;
: PASS-TIME ( cycles -- ) AT +! ;

\ ---- Random writes and reads at random cycles. CONTROL-MASK takes the sync bit away or leaves it.
VARIABLE CONTROL-MASK
: RANDOM-BYTE ( -- byte ) 6 RND CASE 0 OF 0 ENDOF 1 OF 255 ENDOF DROP 256 RND 0 ENDCASE ;
: RANDOM-WRITE ( -- )
 25 RND RANDOM-BYTE OVER 21 < IF OVER 7 MOD 4 = IF CONTROL-MASK @ AND THEN THEN SWAP W ;
: RANDOM-FRAME ( -- )
 12 RND 1+ 0 DO
  RANDOM-WRITE 3 RND 0= IF RANDOM-WRITE THEN \ sometimes two in the same cycle
  4 RND CASE 0 OF 0 ENDOF 1 OF 20 RND ENDOF DROP 3000 RND 0 ENDCASE PASS-TIME
  5 RND 0= IF 27 2 RND + R THEN
 LOOP RENDER ;
: RANDOM-SCENE ( -- hash ) 0 START 40 0 DO RANDOM-FRAME LOOP SUM @ ;

\ ---- Lengths, frequencies and phases around the edges
CREATE SHORT-RUNS 0 , 1 , 20 , 21 , 22 ,
CREATE LONG-RUNS 32767 , 32768 , 32769 , 65536 , 65537 ,
CREATE FREQUENCIES 0 , 1 , 32768 , 65535 ,
CREATE PHASES 524287 , 524288 , 524289 , 8388607 , 8388608 , 8388609 , 16777215 , 16777214 ,
: VOICE-AT { voice f p -- }
 FREQUENCIES f voice + 3 AND CELLS + @ voice 7 SI!
 PHASES p voice 3 * + 7 AND CELLS + @ voice 0 SI! ;
: EDGE-RUN { clocks f p -- } \ and once more, from where that ended
 3 0 DO I f p VOICE-AT LOOP clocks SI-RAW-RUN STATE-HASH clocks 22 MIN SI-RAW-RUN STATE-HASH ;
: EDGE-SCENE ( -- hash )
 0 START
 5 0 DO 4 0 DO 8 0 DO SHORT-RUNS K CELLS + @ J I EDGE-RUN LOOP LOOP LOOP
 5 0 DO 4 0 DO LONG-RUNS J CELLS + @ I I 2* EDGE-RUN LOOP LOOP SUM @ ;

\ ---- Envelope: every stage with levels and counters at, below and past the rate
CREATE LEVELS 0 , 1 , 2 , 93 , 255 ,
CREATE COUNTERS 0 , 8 , 9 , 10 , 500 , 32767 ,
: ENVELOPE { stage level counter adsr -- }
 3 0 DO
  adsr I 7 * 54277 + AT @ SI-WRITE  adsr I 7 * 54278 + AT @ SI-WRITE
  stage I 3 SI! level I 2 SI! counter I + I 4 SI! 0 I 5 SI! 1 I 9 SI! level 0= 1 AND I 6 SI!
 LOOP ;
: GATES ( byte -- ) 3 0 DO DUP I 7 * 54276 + AT @ SI-WRITE LOOP DROP ;
: ENVELOPE-RUN ( stage level counter adsr -- )
 ENVELOPE 700 PASS-TIME AT @ SI-TO STATE-HASH $20 GATES 33 PASS-TIME AT @ SI-TO STATE-HASH
 $21 GATES 700 PASS-TIME AT @ SI-TO STATE-HASH $20 GATES 300 PASS-TIME AT @ SI-TO STATE-HASH ;
: ENVELOPE-SCENE ( -- hash )
 0 START
 3 0 DO 5 0 DO 6 0 DO
  K LEVELS J CELLS + @ COUNTERS I CELLS + @ I 1 AND IF $10 ELSE 0 THEN ENVELOPE-RUN
 LOOP LOOP LOOP SUM @ ;

\ ---- Each voice through sync on and off, ring modulation, noise combinations and the test bit
CREATE CONTROLS $21 C, $23 C, $21 C, $15 C, $17 C, $15 C, $81 C, $91 C, $83 C, $F1 C, $49 C, $88 C, $41 C, $80 C,
14 CONSTANT CONTROLS#
: CONTROL-SCENE ( -- hash )
 0 START
 3 0 DO $37 I 40 * + I 7 * W  $90 I 25 * + I 7 * 1+ W  8 I 7 * 3 + W  $F0 I 7 * 6 + W  $21 I 7 * 4 + W LOOP
 $7F 24 W $F3 23 W 40 22 W
 3 0 DO CONTROLS# 0 DO
  CONTROLS I + C@ J 7 * 4 + W  I 255 AND J 7 * 1+ W  4000 PASS-TIME 27 R RENDER
 LOOP $21 I 7 * 4 + W LOOP SUM @ ;

\ ---- More writes than the queue holds, many in one cycle
: QUEUE-SCENE ( -- hash )
 0 START 15 24 W
 2500 0 DO RANDOM-BYTE 21 RND W I 3 AND 0= IF 5 PASS-TIME THEN LOOP RENDER SUM @ ;

\ ---- Sync in every combination of voices, also in a ring, with equal and unequal frequencies: rises
\ in the same cycle, at the end of a run and just after it, and voices held by the test bit
CREATE SYNC-FREQUENCIES 65535 , 65535 , 65535 ,  65535 , 32768 , 1 ,  4000 , 60000 , 0 ,  32768 , 65535 , 21845 ,
: SYNC-CONTROLS { mask test -- } \ straight into the registers; no gates
 3 0 DO mask I RSHIFT 1 AND 2* test I = IF 8 OR THEN $80 OR I 7 * 4 + CELLS SI-REGS + ! LOOP ;
: SYNC-RUN { mask f p test -- }
 mask test SYNC-CONTROLS
 3 0 DO SYNC-FREQUENCIES f 3 * I + CELLS + @ I 7 SI!  PHASES p I f 1 AND * + 7 AND CELLS + @ I 0 SI! LOOP
 test 3 < IF 0 test 0 SI! THEN
 1 SI-RAW-RUN STATE-HASH 21 SI-RAW-RUN STATE-HASH 107 SI-RAW-RUN STATE-HASH 128 SI-RAW-RUN STATE-HASH 1500 SI-RAW-RUN STATE-HASH ;
: SYNC-SCENE ( -- hash )
 0 START 8 1 DO 4 0 DO 8 0 DO K J I 3 SYNC-RUN I 3 AND 3 < IF K J I I 3 AND SYNC-RUN THEN LOOP LOOP LOOP SUM @ ;

: IN-MODE ( xt mode -- hash ) THE-MODE ! EXECUTE ;
: SAME? ( xt -- ... ) >R T{ R@ 0 IN-MODE -> R@ 1 IN-MODE }T T{ R@ 2 IN-MODE -> R@ 1 IN-MODE }T R> DROP ;
SID-PAL
253 CONTROL-MASK ! ' RANDOM-SCENE SAME?
255 CONTROL-MASK ! ' RANDOM-SCENE SAME?
' SYNC-SCENE SAME?  ' EDGE-SCENE SAME?  ' ENVELOPE-SCENE SAME?  ' CONTROL-SCENE SAME?  ' QUEUE-SCENE SAME?
SID-NTSC
253 CONTROL-MASK ! ' RANDOM-SCENE SAME?
255 CONTROL-MASK ! ' RANDOM-SCENE SAME?
' CONTROL-SCENE SAME?
SID-PAL
CHECK-DONE
