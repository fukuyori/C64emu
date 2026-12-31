\ The cycles of the CIA and raster interrupts. A 6502 program logs the timers at each IRQ and NMI;
\ the log and the state of the CPU, the CIAs and the VIC are added to a CRC32 after each run.
\ The values expected here come from the code before the optimizations of 2026-12-31.
\ Needs no ROM. Run from the project root: sigma tests/irq-time.fs
INCLUDE tests/check.fs
REQUIRE-EXTENSION ALSO EXTENSION ALSO C64
DECIMAL
VARIABLE SEED
: RND ( n -- 0..n-1 ) SEED @ 1103515245 * 12345 + $7FFFFFFF AND DUP SEED ! 8 RSHIFT SWAP MOD ;
VARIABLE SUM VARIABLE HCELL
: HASH ( addr n -- ) SUM @ -ROT CRC32 SUM ! ;
: HASH-CELL ( n -- ) HCELL ! HCELL 1 CELLS HASH ;

\ ---- The program: a loop of instructions of 2 to 6 cycles, and the two handlers
HEX
CREATE MAIN-CODE      \ $1000
 58 C,                \ CLI
 E6 C, 10 C,          \ INC $10
 AD C, 04 C, DC C,    \ LDA $DC04
 85 C, 11 C,          \ STA $11
 EE C, 00 C, 30 C,    \ INC $3000
 9D C, 00 C, 31 C,    \ STA $3100,X
 D0 C, F1 C,          \ BNE $1001
 4C C, 01 C, 10 C,    \ JMP $1001
HERE MAIN-CODE - CONSTANT MAIN-SIZE
CREATE IRQ-CODE       \ $1100: timer A and the flags of CIA1, then the VIC's flags are cleared
 48 C, 8A C, 48 C, A6 C, 12 C,
 AD C, 04 C, DC C, 9D C, 00 C, 20 C,
 AD C, 05 C, DC C, 9D C, 00 C, 21 C,
 AD C, 0D C, DC C, 9D C, 00 C, 22 C,
 AD C, 19 C, D0 C, 8D C, 19 C, D0 C,
 E6 C, 12 C, 68 C, AA C, 68 C, 40 C,
HERE IRQ-CODE - CONSTANT IRQ-SIZE
CREATE NMI-CODE       \ $1200: the same of CIA2
 48 C, 8A C, 48 C, A6 C, 13 C,
 AD C, 04 C, DD C, 9D C, 00 C, 23 C,
 AD C, 05 C, DD C, 9D C, 00 C, 24 C,
 AD C, 0D C, DD C, 9D C, 00 C, 25 C,
 E6 C, 13 C, 68 C, AA C, 68 C, 40 C,
HERE NMI-CODE - CONSTANT NMI-SIZE
: LOAD-PROGRAM ( -- )
 MAIN-CODE RAM 1000 + MAIN-SIZE MOVE IRQ-CODE RAM 1100 + IRQ-SIZE MOVE NMI-CODE RAM 1200 + NMI-SIZE MOVE
 RAM 10 + 4 ERASE RAM 2000 + 600 ERASE
 00 RAM FFFA + C! 12 RAM FFFB + C! 00 RAM FFFE + C! 11 RAM FFFF + C! ;
: START ( -- ) \ RAM at $E000 and I/O at $D000
 POWER 2F PORT-DDR ! 35 PORT-DATA ! PORT-UPDATE LOAD-PROGRAM 1000 R.PC ! ;
DECIMAL

\ ---- The state
: CIA-HASH { cia -- }
 cia C.TA @ HASH-CELL cia C.LA @ HASH-CELL cia C.CRA @ HASH-CELL
 cia C.TB @ HASH-CELL cia C.LB @ HASH-CELL cia C.CRB @ HASH-CELL
 cia C.ICR @ HASH-CELL cia C.MASK @ HASH-CELL cia C.LAST @ HASH-CELL cia C.OUT @ HASH-CELL
 cia C.TOD @ HASH-CELL ;
: STATE-HASH ( -- )
 CYCLES @ HASH-CELL R.PC @ HASH-CELL R.A @ HASH-CELL R.X @ HASH-CELL R.Y @ HASH-CELL R.S @ HASH-CELL P@ HASH-CELL
 IRQ-AT @ HASH-CELL NMI-AT @ HASH-CELL IRQ-DUE @ HASH-CELL NMI-DUE @ HASH-CELL
 CIA1 CIA-HASH CIA2 CIA-HASH IRQ-LATCH @ HASH-CELL IRQ-MASK @ HASH-CELL
 RAM $10 + 4 HASH RAM $2000 + $600 HASH ;
VARIABLE IRQS VARIABLE NMIS VARIABLE LAST-IRQ VARIABLE LAST-NMI
: COUNT-LOGS ( -- ) \ the log pointers in $12 and $13 are bytes
 RAM $12 + C@ DUP LAST-IRQ @ - 255 AND IRQS +! LAST-IRQ !
 RAM $13 + C@ DUP LAST-NMI @ - 255 AND NMIS +! LAST-NMI ! ;
: BEGIN-SCENE ( -- ) START 0 SUM ! 777 SEED ! 0 IRQS ! 0 NMIS ! 0 LAST-IRQ ! 0 LAST-NMI ! ;

\ ---- Random CIA registers: short timers in all modes, masks, time of day and alarm
\ CIA2 timers get 256 cycles or more: an NMI that comes before the handler ends would fill the stack.
: CIA-POKE ( byte reg -- )
 2 RND IF $DC00 + ELSE DUP 5 = OVER 7 = OR IF SWAP 1 MAX SWAP THEN $DD00 + THEN 1 IO-WRITE ;
: RANDOM-POKE ( -- )
 8 RND CASE
  0 OF 256 RND 4 CIA-POKE ENDOF        1 OF 3 RND 5 CIA-POKE ENDOF
  2 OF 256 RND 6 CIA-POKE ENDOF        3 OF 2 RND 7 CIA-POKE ENDOF
  4 OF 32 RND 6 RND IF $80 OR THEN 13 CIA-POKE ENDOF 5 OF 256 RND 1 OR 14 CIA-POKE ENDOF
  6 OF 256 RND 1 OR 15 CIA-POKE ENDOF  7 OF 3 RND 8 4 RND + CIA-POKE ENDOF
 ENDCASE ;
: RUN-SCENE ( -- hash ) \ RUN-UNTIL by random steps, without raster lines
 BEGIN-SCENE
 9000 0 DO
  3 RND 0= IF RANDOM-POKE THEN 9 RND 0= IF RANDOM-POKE THEN
  300 RND CYCLES @ + RUN-UNTIL COUNT-LOGS STATE-HASH
  7 RND 0= IF CIA1 CYCLES @ CIA-TOD-TICK CIA2 CYCLES @ CIA-TOD-TICK STATE-HASH THEN
 LOOP SUM @ ;
: LINE-SCENE ( -- hash ) \ whole raster lines with a raster interrupt, bad lines and sprites
 BEGIN-SCENE
 $1B $D011 1 IO-WRITE 100 $D012 1 IO-WRITE 7 $D01A 1 IO-WRITE 255 $D015 1 IO-WRITE
 8 0 DO 60 I 20 * + VIC-REGS I 2* 1+ + C! 40 I 30 * + VIC-REGS I 2* + C! LOOP
 LINES/FRAME 20 * 0 DO
  3 RND 0= IF RANDOM-POKE THEN 40 RND 0= IF 250 RND $D012 1 IO-WRITE THEN
  LINE COUNT-LOGS STATE-HASH
 LOOP SUM @ ;

.( IRQs and NMIs: )
PAL-MACHINE
T{ RUN-SCENE -> 392028758 }T   IRQS @ . NMIS @ .
T{ IRQS @ 1000 > NMIS @ 500 > -> TRUE TRUE }T
T{ LINE-SCENE -> 3912487652 }T  IRQS @ . NMIS @ .
T{ IRQS @ 200 > NMIS @ 200 > -> TRUE TRUE }T
NTSC-MACHINE
T{ LINE-SCENE -> 595607258 }T  IRQS @ . NMIS @ . CR
CHECK-DONE
