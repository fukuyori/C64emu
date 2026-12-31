\ CIA-NEXT keeps the cycle it found until the chip changes; it must always equal CIA-NEXT-CALC.
\ Needs no ROM. Run from the project root: sigma tests/cia-next.fs
INCLUDE tests/check.fs
ALSO C64
DECIMAL
VARIABLE SEED 99 SEED !
: RND ( n -- 0..n-1 ) SEED @ 1103515245 * 12345 + $7FFFFFFF AND DUP SEED ! 8 RSHIFT SWAP MOD ;
VARIABLE DIFFERENT VARIABLE FINITE
: COMPARE-NEXT ( cia -- )
 DUP CIA-NEXT SWAP CIA-NEXT-CALC OVER <> IF 1 DIFFERENT +! THEN NEVER <> IF 1 FINITE +! THEN ;
: COMPARE-BOTH ( -- ) CIA1 COMPARE-NEXT CIA2 COMPARE-NEXT ;

\ ---- An interrupt that no register access announces. CIA-RESCHEDULE at the end of an access would
\ hide a missing update, so there is none between the steps.
: SET-TIMER ( base -- ) \ timer A every 101 cycles, interrupts of timer A and the alarm
 DUP 4 + 100 SWAP 1 IO-WRITE  DUP 5 + 0 SWAP 1 IO-WRITE
 DUP 13 + $85 SWAP 1 IO-WRITE  14 + $11 SWAP 1 IO-WRITE ;
: STEPS { cia base xt -- n1 n2 n3 n4 }
 base SET-TIMER cia CIA-NEXT cia CIA-NEXT-CALC =          \ the cycle is kept now
 4 cia CYCLES @ CIA-FLAG cia CIA-NEXT NEVER =             \ the output is active: nothing to wait for
 base 13 + 1 IO-READ DROP cia CIA-NEXT NEVER <>           \ and after the flags are read
 cia xt CIA-RESET cia CIA-NEXT NEVER = ;
POWER 1000 CYCLES !
T{ CIA1 $DC00 ' CIA1-SIGNAL STEPS -> TRUE TRUE TRUE TRUE }T
T{ CIA2 $DD00 ' CIA2-SIGNAL STEPS -> TRUE TRUE TRUE TRUE }T
\ The same with the time of day alarm: 0.1 s after 1:00:00.0
: ALARM-STEPS ( -- n1 n2 )
 $DC00 SET-TIMER
 $80 $DC0F 1 IO-WRITE 1 $DC0B 1 IO-WRITE 0 $DC0A 1 IO-WRITE 0 $DC09 1 IO-WRITE 1 $DC08 1 IO-WRITE
 CIA1 CIA-NEXT NEVER <> 6 0 DO CIA1 CYCLES @ CIA-TOD-TICK LOOP CIA1 CIA-NEXT NEVER = ;
POWER 1000 CYCLES !
T{ ALARM-STEPS -> TRUE TRUE }T
\ A new latch of timer A moves the underflows of timer B that counts them.
: CASCADE ( -- flag )
 9 $DC04 1 IO-WRITE 0 $DC05 1 IO-WRITE 3 $DC06 1 IO-WRITE 0 $DC07 1 IO-WRITE $82 $DC0D 1 IO-WRITE
 $51 $DC0F 1 IO-WRITE $11 $DC0E 1 IO-WRITE CIA1 CIA-NEXT 99 $DC04 1 IO-WRITE CIA1 CIA-NEXT < ;
POWER 1000 CYCLES !
T{ CASCADE -> TRUE }T

\ ---- Random accesses, some in the same cycle, syncs and time of day ticks
: BASE-OF ( -- address ) 2 RND IF $DC00 ELSE $DD00 THEN ;
: RANDOM-WRITE ( -- )
 256 RND 14 RND 2 + DUP 5 = OVER 7 = OR IF SWAP 3 RND AND SWAP THEN BASE-OF + 1 IO-WRITE ;
: RANDOM-STEP ( -- )
 8 RND CASE
  0 OF 16 RND BASE-OF + 1 IO-READ DROP ENDOF
  1 OF $DC0D 1 IO-READ DROP $DD0D 1 IO-READ DROP ENDOF
  2 OF CIA1 CYCLES @ CIA-TOD-TICK CIA2 CYCLES @ CIA-TOD-TICK ENDOF
  3 OF 400 RND CYCLES +! CIA-DUE ENDOF
  4 OF CIA1 CIA-NEXT CIA2 CIA-NEXT MIN CYCLES @ 2000 + MIN CYCLES @ MAX CYCLES ! CIA-DUE ENDOF
  DROP RANDOM-WRITE 0
 ENDCASE ;
: RANDOM-STEPS ( n -- ) 0 ?DO RANDOM-STEP COMPARE-BOTH LOOP ;
POWER 1000 CYCLES ! 1000000 RANDOM-STEPS
T{ DIFFERENT @ -> 0 }T
T{ FINITE @ 50000 > -> TRUE }T
.( finite: ) FINITE @ . CR
CHECK-DONE
