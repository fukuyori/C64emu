\ CIA timers, interrupts, TOD and ports. Run from the project root: sigma tests/cia.fs
INCLUDE tests/check.fs
ALSO C64
MEMORY-RESET IRQ-RESET POWER-ON 0 CYCLES ! CIAS-RESET
: AT! ( cycle -- ) IO-CYCLE ! ;
: W1 ( byte reg cycle -- ) AT! CIA1-WRITE ;
: R1 ( reg cycle -- byte ) AT! CIA1-READ ;
NEVER RUN-LIMIT!

\ Timer A, continuous, latch 99: underflows every 100 cycles, the first 100 cycles after the start.
99 4 0 W1 0 5 0 W1
T{ 4 0 R1 -> 99 }T               \ stopped: the latch was loaded into the counter
$01 14 10 W1                     \ start at cycle 10
T{ 4 60 R1 -> 49 }T
T{ 13 109 R1 -> 0 }T             \ no underflow yet
T{ 13 110 R1 -> 1 }T             \ ICR bit 0, no IRQ: masked out; reading clears it
T{ 4 110 R1 -> 99 }T
T{ 13 120 R1 -> 0 }T
T{ 4 1010 R1 -> 99 }T            \ cycle 1010 = 10 + 10 * 100
\ Interrupt: mask in, next underflow at 1110.
13 1010 R1 DROP                  \ clear the flag of the underflows so far
$81 13 1010 W1
T{ CIA1 CIA-NEXT -> 1110 }T
T{ 1109 CIA1 SWAP CIA-SYNC IRQ-SOURCES @ -> 0 }T
T{ 1110 CIA1 SWAP CIA-SYNC IRQ-SOURCES @ -> CIA1-LINE }T
T{ IRQ-AT @ -> 1110 }T
T{ CIA1 CIA-NEXT -> NEVER }T      \ already asserted
T{ 13 1115 R1 -> $81 }T
T{ IRQ-SOURCES @ -> 0 }T
\ One-shot: stops after one underflow, the latch back in the counter.
$7F 13 1200 W1  9 4 1200 W1  0 5 1200 W1  $19 14 1200 W1   \ force load, one-shot, start
T{ 13 1300 R1 -> 1 }T
T{ 14 1300 R1 1 AND -> 0 }T
T{ 4 1300 R1 -> 9 }T
\ Timer B counting timer A underflows: TA latch 9 (10 cycles), TB latch 2 (3 underflows).
9 4 2000 W1 0 5 2000 W1 2 6 2000 W1 0 7 2000 W1
$82 13 2000 W1 $51 15 2000 W1 $11 14 2000 W1
T{ CIA1 CIA-NEXT -> 2030 }T
T{ 13 2029 R1 -> 1 }T
T{ 13 2031 R1 -> $83 }T          \ TB, and TA again, with the IRQ bit
\ TOD: 50 Hz input (CRA bit 7), 5 ticks a tenth. Reading hours latches until tenths are read.
$80 14 3000 W1
: TICKS ( n -- ) 0 ?DO CIA1 3000 CIA-TOD-TICK LOOP ;
$11 11 3000 W1 $59 10 3000 W1 $59 9 3000 W1 9 8 3000 W1  \ 11:59:59.9 AM, running again
T{ 5 TICKS 11 3000 R1 -> $92 }T                   \ 12 PM
T{ 10 3000 R1 9 3000 R1 8 3000 R1 -> 0 0 0 }T
T{ 5 TICKS 8 3000 R1 -> 1 }T
\ Ports: the keyboard hook pulls lines low.
:NONAME ( pa-out pb-out -- low ) DROP $FE = IF $02 ELSE 0 THEN ; IS CIA1-PORT-B
$FF 2 3000 W1 0 3 3000 W1 $FE 0 3000 W1
T{ 1 3000 R1 -> $FD }T
$FF 0 3000 W1 T{ 1 3000 R1 -> $FF }T
\ CIA2: VIC bank from port A, inverted.
$3F 2 3000 AT! CIA2-WRITE  $02 0 3000 AT! CIA2-WRITE
T{ VIC-BANK -> $4000 }T
$03 0 3000 AT! CIA2-WRITE T{ VIC-BANK -> 0 }T
\ CIA2 interrupts drive the NMI edge.
$81 13 3000 AT! CIA2-WRITE 9 4 3000 AT! CIA2-WRITE 0 5 3000 AT! CIA2-WRITE $11 14 3000 AT! CIA2-WRITE
T{ CIA2 3010 CIA-SYNC NMI-SOURCES @ -> CIA2-LINE }T
T{ NMI-AT @ -> 3010 }T
PREVIOUS
CHECK-DONE
