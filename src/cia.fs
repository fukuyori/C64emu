\ MOS 6526 CIA. Timers are not counted cycle by cycle: a chip is brought up to date (CIA-SYNC)
\ when the CPU reads or writes it and when the machine stops at the next underflow that can
\ interrupt (CIA-NEXT). A started timer counts from the cycle of the write; the start delay of
\ the real chip is not modelled. The serial port only stores SDR.
BEGIN-STRUCTURE /CIA
 FIELD: C.TA   FIELD: C.LA   FIELD: C.CRA
 FIELD: C.TB   FIELD: C.LB   FIELD: C.CRB
 FIELD: C.ICR  FIELD: C.MASK FIELD: C.LAST \ flags, mask, cycle the timers are counted to
 FIELD: C.OUT  \ the interrupt output now: 0 or -1
 FIELD: C.SIGNAL \ xt ( flag cycle -- ) that drives the IRQ or NMI line
 FIELD: C.PRA  FIELD: C.PRB  FIELD: C.DDRA FIELD: C.DDRB FIELD: C.SDR
 FIELD: C.TOD  FIELD: C.TOD-LATCH FIELD: C.ALARM \ 4 BCD bytes each: tenths, sec, min, hr
 FIELD: C.NEXT  \ what CIA-NEXT found, or 0 after a change
 FIELD: C.LATCHED FIELD: C.STOPPED FIELD: C.TICKS
END-STRUCTURE
CREATE CIA1 /CIA ALLOT  CREATE CIA2 /CIA ALLOT
: CIA1-SIGNAL ( flag cycle -- ) CIA1-LINE SWAP IRQ-SOURCE ;
: CIA2-SIGNAL ( flag cycle -- ) CIA2-LINE SWAP NMI-SOURCE ;

\ ---- Interrupt output
: CIA-OUTPUT ( cia cycle -- ) \ drive the line from the flags and the mask
 { cia cycle } 0 cia C.NEXT ! cia C.ICR @ cia C.MASK @ AND $1F AND 0<>
 DUP cia C.OUT @ = IF DROP EXIT THEN DUP cia C.OUT ! cycle cia C.SIGNAL @ EXECUTE ;
: CIA-FLAG ( bits cia cycle -- ) >R TUCK C.ICR @ OR OVER C.ICR ! R> CIA-OUTPUT ;

\ ---- Timers
: TA-RUNNING? ( cia -- flag ) C.CRA @ $21 AND 1 = ;
: TB-MODE ( cia -- 0|1|2 ) \ 0 stopped or counting CNT (no input), 1 counting cycles, 2 counting TA underflows
 C.CRB @ DUP 1 AND 0= IF DROP 0 EXIT THEN 5 RSHIFT 3 AND
 CASE 0 OF 1 ENDOF 1 OF 0 ENDOF DROP 2 0 ENDCASE ;
\ A counter at value c with latch l, counting n steps: the number of underflows and the new value.
\ The first underflow comes on step c+1, then one every l+1 steps. A one-shot timer stops at it.
: COUNT-DOWN ( c l n one-shot -- underflows c' stopped? )
 { c l n one } n c <= IF 0 c n - FALSE EXIT THEN
 one IF 1 l TRUE EXIT THEN
 n c - 1- l 1+ /MOD ( rest-mod rest-div ) 1+ SWAP l SWAP - FALSE ;
VARIABLE FIRST-IRQ \ the earliest cycle at which a flag of the mask was set during a sync
: NOTE-FLAG ( bits cycle cia -- )
 { bits cycle cia } cia C.ICR @ bits OR cia C.ICR !
 bits cia C.MASK @ AND IF cycle FIRST-IRQ @ MIN FIRST-IRQ ! THEN ;
: ONE-SHOT? ( control -- flag ) 8 AND 0<> ;
: STOP-TIMER ( control-address -- ) DUP @ 1 INVERT AND SWAP ! ;
: CIA-SYNC ( cia cycle -- )
 { cia target | from n under stop old first -- }
 cia C.LAST @ TO from target from - TO n n 0 > 0= IF EXIT THEN target cia C.LAST ! 0 cia C.NEXT !
 NEVER FIRST-IRQ ! 0 TO under
 cia TA-RUNNING? IF
  cia C.TA @ TO old from old + 1+ TO first
  old cia C.LA @ n cia C.CRA @ ONE-SHOT? COUNT-DOWN TO stop cia C.TA ! TO under
  stop IF cia C.CRA STOP-TIMER THEN
  under IF 1 first cia NOTE-FLAG THEN
 THEN
 cia TB-MODE 1 = IF
  cia C.TB @ TO old
  old cia C.LB @ n cia C.CRB @ ONE-SHOT? COUNT-DOWN
  IF cia C.CRB STOP-TIMER THEN cia C.TB ! IF 2 from old + 1+ cia NOTE-FLAG THEN
 THEN
 cia TB-MODE 2 = under AND IF
  cia C.TB @ TO old
  old cia C.LB @ under cia C.CRB @ ONE-SHOT? COUNT-DOWN
  IF cia C.CRB STOP-TIMER THEN cia C.TB ! IF 2 first old cia C.LA @ 1+ * + cia NOTE-FLAG THEN
 THEN
 FIRST-IRQ @ NEVER <> IF cia FIRST-IRQ @ CIA-OUTPUT THEN ;
\ The next cycle at which an underflow sets a flag of the mask, or NEVER.
: CIA-NEXT-CALC ( cia -- cycle )
 { cia | next -- } NEVER TO next
 cia C.OUT @ IF NEVER EXIT THEN
 cia C.MASK @ 1 AND cia TA-RUNNING? AND IF cia C.LAST @ cia C.TA @ + 1+ next MIN TO next THEN
 cia C.MASK @ 2 AND IF
  cia TB-MODE 1 = IF cia C.LAST @ cia C.TB @ + 1+ next MIN TO next THEN
  cia TB-MODE 2 = cia TA-RUNNING? AND IF
   cia C.CRA @ ONE-SHOT? cia C.TB @ 0<> AND 0= IF
    cia C.LAST @ cia C.TA @ + 1+ cia C.TB @ cia C.LA @ 1+ * + next MIN TO next THEN
  THEN
 THEN next ;
\ The machine asks several times a raster line, so the answer is kept. All that changes the timers,
\ the mask or the output clears it: CIA-SYNC, CIA-OUTPUT, CIA-RESCHEDULE and CIA-RESET. It is never 0.
: CIA-NEXT ( cia -- cycle ) DUP C.NEXT @ ?DUP IF NIP EXIT THEN DUP CIA-NEXT-CALC DUP ROT C.NEXT ! ;
\ After an access: stop the CPU run at the next event, if it comes before the run would end.
: CIA-RESCHEDULE ( cia -- ) 0 OVER C.NEXT ! CIA-NEXT DUP RUN-LIMIT @ < IF RUN-LIMIT! ELSE DROP THEN ;

\ ---- Time of day: four BCD bytes in one cell (tenths, seconds, minutes, hours with bit 7 PM).
: TOD@ ( cell index -- byte ) 8 * RSHIFT 255 AND ;
: TOD! ( byte cell index -- cell' ) 8 * >R 255 R@ LSHIFT INVERT AND SWAP 255 AND R> LSHIFT OR ;
: BCD+ ( bcd -- bcd' ) 1+ DUP 15 AND 10 = IF 6 + THEN ;
: TOD-ADVANCE ( cell -- cell' ) \ by a tenth of a second
 DUP 0 TOD@ 1+ DUP 10 < IF SWAP 0 TOD! EXIT THEN DROP 0 SWAP 0 TOD!
 DUP 1 TOD@ BCD+ DUP $60 < IF SWAP 1 TOD! EXIT THEN DROP 0 SWAP 1 TOD!
 DUP 2 TOD@ BCD+ DUP $60 < IF SWAP 2 TOD! EXIT THEN DROP 0 SWAP 2 TOD!
 DUP 3 TOD@ DUP $1F AND SWAP $80 AND { h pm }
 h $11 = IF pm $80 XOR TO pm THEN \ 11 -> 12 changes AM/PM
 h $12 = IF 1 ELSE h BCD+ THEN pm OR SWAP 3 TOD! ;
\ One tick of the mains frequency (50 Hz on PAL, 60 Hz on NTSC). CRA bit 7 says which the chip expects.
: CIA-TOD-TICK ( cia cycle -- )
 { cia cycle } cia C.STOPPED @ IF EXIT THEN
 cia C.TICKS @ 1+ DUP cia C.CRA @ 128 AND IF 5 ELSE 6 THEN < IF cia C.TICKS ! EXIT THEN
 DROP 0 cia C.TICKS ! cia C.TOD @ TOD-ADVANCE DUP cia C.TOD !
 cia C.ALARM @ = IF 4 cia cycle CIA-FLAG THEN ;

\ ---- Ports. Hooks give the lines pulled low by devices (1 bits), for each chip.
DEFER CIA1-PORT-A ( pb-out pa-out -- low-bits ) \ keyboard and joystick 2
DEFER CIA1-PORT-B ( pa-out pb-out -- low-bits ) \ keyboard and joystick 1
: NO-LINES ( x y -- 0 ) 2DROP 0 ;
' NO-LINES IS CIA1-PORT-A ' NO-LINES IS CIA1-PORT-B
: PORT-OUT ( data ddr -- byte ) DUP INVERT 255 AND -ROT AND OR ; \ input bits float high
: PA-OUT ( cia -- byte ) DUP C.PRA @ SWAP C.DDRA @ PORT-OUT ;
: PB-OUT ( cia -- byte ) DUP C.PRB @ SWAP C.DDRB @ PORT-OUT ;
: CIA1-PA ( -- byte ) CIA1 PB-OUT CIA1 PA-OUT CIA1-PORT-A INVERT CIA1 PA-OUT AND 255 AND ;
: CIA1-PB ( -- byte ) CIA1 PA-OUT CIA1 PB-OUT CIA1-PORT-B INVERT CIA1 PB-OUT AND 255 AND ;
\ CIA2 port A: bits 0-1 the VIC bank (inverted), bits 3-5 serial outputs through inverters,
\ bits 6-7 the CLK and DATA lines. Nothing else is on the serial bus.
: CIA2-PA ( -- byte )
 CIA2 PA-OUT DUP $3F AND SWAP DUP $10 AND IF 0 ELSE $40 THEN SWAP $20 AND IF 0 ELSE $80 THEN OR OR ;
: VIC-BANK ( -- base ) CIA2 PA-OUT 3 AND 3 XOR 14 LSHIFT ;

\ ---- Registers
: TIMER-LOW! ( byte latch-address -- ) DUP @ $FF00 AND ROT OR SWAP ! ;
: TIMER-HIGH! ( byte latch-address -- ) DUP @ $FF AND ROT 8 LSHIFT OR SWAP ! ;
: CIA-READ ( reg cia -- byte )
 { reg cia } cia IO-CYCLE @ CIA-SYNC
 reg CASE
  0 OF cia CIA1 = IF CIA1-PA ELSE CIA2-PA THEN ENDOF
  1 OF cia CIA1 = IF CIA1-PB ELSE cia PB-OUT THEN ENDOF
  2 OF cia C.DDRA @ ENDOF  3 OF cia C.DDRB @ ENDOF
  4 OF cia C.TA @ 255 AND ENDOF  5 OF cia C.TA @ 8 RSHIFT ENDOF
  6 OF cia C.TB @ 255 AND ENDOF  7 OF cia C.TB @ 8 RSHIFT ENDOF
  8 OF cia C.LATCHED @ IF cia C.TOD-LATCH @ ELSE cia C.TOD @ THEN 0 TOD@ FALSE cia C.LATCHED ! ENDOF
  9 OF cia C.LATCHED @ IF cia C.TOD-LATCH @ ELSE cia C.TOD @ THEN 1 TOD@ ENDOF
  10 OF cia C.LATCHED @ IF cia C.TOD-LATCH @ ELSE cia C.TOD @ THEN 2 TOD@ ENDOF
  11 OF cia C.TOD @ DUP cia C.TOD-LATCH ! TRUE cia C.LATCHED ! 3 TOD@ ENDOF
  12 OF cia C.SDR @ ENDOF
  13 OF cia C.ICR @ cia C.OUT @ IF 128 OR THEN 0 cia C.ICR ! cia IO-CYCLE @ CIA-OUTPUT ENDOF
  14 OF cia C.CRA @ ENDOF  15 OF cia C.CRB @ ENDOF
 0 SWAP ENDCASE cia CIA-RESCHEDULE ;
: TOD-WRITE ( byte index cia -- ) \ CRB bit 7 selects the alarm
 { byte index cia } index 3 = IF byte $9F AND TO byte THEN
 cia C.CRB @ 128 AND IF byte cia C.ALARM @ index TOD! cia C.ALARM ! EXIT THEN
 byte cia C.TOD @ index TOD! cia C.TOD !
 index 3 = IF TRUE cia C.STOPPED ! THEN index 0= IF FALSE cia C.STOPPED ! 0 cia C.TICKS ! THEN ;
: CIA-WRITE ( byte reg cia -- )
 { byte reg cia } cia IO-CYCLE @ CIA-SYNC
 reg CASE
  0 OF byte cia C.PRA ! ENDOF  1 OF byte cia C.PRB ! ENDOF
  2 OF byte cia C.DDRA ! ENDOF  3 OF byte cia C.DDRB ! ENDOF
  4 OF byte cia C.LA TIMER-LOW! ENDOF
  5 OF byte cia C.LA TIMER-HIGH! cia C.CRA @ 1 AND 0= IF cia C.LA @ cia C.TA ! THEN ENDOF
  6 OF byte cia C.LB TIMER-LOW! ENDOF
  7 OF byte cia C.LB TIMER-HIGH! cia C.CRB @ 1 AND 0= IF cia C.LB @ cia C.TB ! THEN ENDOF
  8 OF byte 15 AND 0 cia TOD-WRITE ENDOF  9 OF byte 1 cia TOD-WRITE ENDOF
  10 OF byte 2 cia TOD-WRITE ENDOF  11 OF byte 3 cia TOD-WRITE ENDOF
  12 OF byte cia C.SDR ! ENDOF
  13 OF byte 128 AND IF byte $1F AND cia C.MASK @ OR ELSE byte $1F AND INVERT cia C.MASK @ AND THEN
   cia C.MASK ! cia IO-CYCLE @ CIA-OUTPUT ENDOF
  14 OF byte 16 AND IF cia C.LA @ cia C.TA ! THEN byte $EF AND cia C.CRA ! ENDOF
  15 OF byte 16 AND IF cia C.LB @ cia C.TB ! THEN byte $EF AND cia C.CRB ! ENDOF
 ENDCASE cia CIA-RESCHEDULE ;
: CIA-RESET ( cia xt -- )
 OVER /CIA ERASE OVER C.SIGNAL ! $FFFF OVER C.LA ! $FFFF OVER C.TA !
 $FFFF OVER C.LB ! $FFFF OVER C.TB ! $01000000 OVER C.TOD ! \ 1:00:00.0 AM
 CYCLES @ SWAP C.LAST ! ;
: CIAS-RESET ( -- ) CIA1 ['] CIA1-SIGNAL CIA-RESET CIA2 ['] CIA2-SIGNAL CIA-RESET ;
:NONAME ( reg -- byte ) CIA1 CIA-READ ; IS CIA1-READ
:NONAME ( byte reg -- ) CIA1 CIA-WRITE ; IS CIA1-WRITE
:NONAME ( reg -- byte ) CIA2 CIA-READ ; IS CIA2-READ
:NONAME ( byte reg -- ) CIA2 CIA-WRITE ; IS CIA2-WRITE
