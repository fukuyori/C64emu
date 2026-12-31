\ SID register model. Not 6581/8580 analog or ROM compatibility.
\ Origin: Sigma (FORTH/Σ) 0.15.3 include/sid.fs, MIT license, same author.
\ Changes for the C64 emulator:
\ - SI-CPU is a VALUE; SID-PAL (985248 Hz, default) and SID-NTSC (1022727 Hz) select it.
\ - Combined waveforms (several of control bits 4-7) are accepted; SI-WAVE approximates
\   them as the AND of the component waveforms.
\ - SI-DIRECT advances the voices one after the other, and stops only where sync restarts one.
\ - Emulator words at the end: SID-RESET SID-WRITE-AT SID-READ-AT SID-RENDER-TO.
\ Loading alone never opens audio. "./" in REQUIRED is resolved against this file's
\ directory (checked on Sigma 0.15.3), and REQUIRED loads the table only once.
S" ./sid-filter-coeffs.fs" REQUIRED
DECIMAL
985248 VALUE SI-CPU
: SID-PAL ( -- ) 985248 TO SI-CPU ;
: SID-NTSC ( -- ) 1022727 TO SI-CPU ;
48000 CONSTANT SI-RATE
16777215 CONSTANT SI-MASK
CREATE SI-REGS 25 CELLS ALLOT
CREATE SI-STATE 30 CELLS ALLOT
\ Per voice: phase,lfsr,envelope,stage(0attack/1decay/2release),rate-counter,
\            exp-counter,hold-zero,frequency,width,exp-period.
: SI@ ( voice field -- n ) SWAP 10 * + CELLS SI-STATE + @ ;
: SI! ( value voice field -- ) SWAP 10 * + CELLS SI-STATE + ! ;
: SI-R@ ( offset -- n ) CELLS SI-REGS + @ ;
: SI-CONTROL ( voice -- n ) 7 * 4 + SI-R@ ;
CREATE SI-RATES 9 , 32 , 63 , 95 , 149 , 220 , 267 , 313 , 392 , 977 , 1954 , 3126 , 3907 , 11720 , 19532 , 31251 ,
CREATE SI-NOISE-TAPS 22 , 20 , 16 , 13 , 11 , 7 , 4 , 2 ,
CREATE SI-RISE 3 CELLS ALLOT
VARIABLE SI-CYCLE VARIABLE SI-FRACTION VARIABLE SI-SLOW
VARIABLE SI-LOW VARIABLE SI-BAND
VARIABLE SI-CLIPS VARIABLE SI-FILTER-LIMITS
CREATE SI-EVENTS 3072 CELLS ALLOT
VARIABLE SI-EVENT-COUNT VARIABLE SI-EVENT-INDEX
: SI-RESET ( -- )
  SI-REGS 25 CELLS 0 FILL SI-STATE 30 CELLS 0 FILL
  3 0 DO 8388600 I 1 SI! 2 I 3 SI! 1 I 6 SI! 1 I 9 SI! LOOP
  SI-RISE 3 CELLS 0 FILL
  0 SI-CYCLE ! 0 SI-FRACTION ! 0 SI-SLOW ! 0 SI-LOW ! 0 SI-BAND !
  0 SI-EVENT-COUNT ! 0 SI-EVENT-INDEX ! 0 SI-CLIPS ! 0 SI-FILTER-LIMITS ! ;
: SI-ENV-RATE ( voice -- clocks )
  DUP 3 SI@ CASE
    0 OF 7 * 5 + SI-R@ 4 RSHIFT ENDOF
    1 OF 7 * 5 + SI-R@ 15 AND ENDOF
    2 OF 7 * 6 + SI-R@ 15 AND ENDOF
  ENDCASE CELLS SI-RATES + @ ;
: SI-EXP-UPDATE { voice | level -- }
  voice 2 SI@ TO level
  level CASE
    255 OF 1 voice 9 SI! ENDOF 93 OF 2 voice 9 SI! ENDOF
    54 OF 4 voice 9 SI! ENDOF 26 OF 8 voice 9 SI! ENDOF
    14 OF 16 voice 9 SI! ENDOF 6 OF 30 voice 9 SI! ENDOF
    0 OF 1 voice 9 SI! ENDOF
  ENDCASE ;
: SI-ENV { voice | level stage sustain exp -- }
  voice 2 SI@ TO level voice 3 SI@ TO stage
  stage 0= IF
    0 voice 5 SI! level 255 < IF level 1+ TO level THEN
    level voice 2 SI! voice SI-EXP-UPDATE level 255 = IF 1 voice 3 SI! THEN EXIT
  THEN
  voice 5 SI@ 1+ TO exp
  exp voice 9 SI@ >= IF
    0 voice 5 SI!
    voice 6 SI@ 0= IF
      voice 7 * 6 + SI-R@ 4 RSHIFT 17 * TO sustain
      stage 2 = level sustain > OR IF
        level 0> IF level 1- DUP voice 2 SI! 0= IF 1 voice 6 SI! THEN voice SI-EXP-UPDATE THEN
      THEN
    THEN
  ELSE exp voice 5 SI! THEN ;
: SI-NOISE-SHIFT ( voice -- )
  DUP 1 SI@ DUP 22 RSHIFT OVER 17 RSHIFT XOR 1 AND
  SWAP 1 LSHIFT OR 8388607 AND SWAP 1 SI! ;
: SI-PHASES { clocks | voice old raw fresh -- }
  3 0 DO
    I TO voice voice 0 SI@ TO old
    voice SI-CONTROL 8 AND IF 0 TO raw
    ELSE old clocks voice 7 SI@ * + TO raw THEN
    raw SI-MASK AND TO fresh
    fresh voice 0 SI!
    old 8388608 + 24 RSHIFT raw 8388608 + 24 RSHIFT < SI-RISE I CELLS + !
    old 524288 + 20 RSHIFT raw 524288 + 20 RSHIFT < IF voice SI-NOISE-SHIFT THEN
  LOOP
  3 0 DO
    I SI-CONTROL 2 AND SI-RISE I 2 + 3 MOD CELLS + @ AND IF 0 I 0 SI! THEN
  LOOP ;
\ A voice in release at level 0 does nothing when its counter reaches the rate: its counter only
\ goes round (kept below the rate, as the chip keeps it), and it sets no step limit.
: SI-IDLE? ( voice -- flag ) DUP 3 SI@ 2 = SWAP 2 SI@ 0= AND ;
: SI-COUNTERS { clocks | voice count -- }
  3 0 DO
    I TO voice
    voice SI-IDLE? IF voice 4 SI@ clocks + voice SI-ENV-RATE MOD voice 4 SI!
    ELSE
      voice 4 SI@ clocks + 32767 AND TO count
      count voice 4 SI! count voice SI-ENV-RATE = IF 0 voice 4 SI! voice SI-ENV THEN
    THEN
  LOOP ;
: SI-TICK ( -- ) 1 SI-PHASES 1 SI-COUNTERS 1 SI-CYCLE +! ;
: SI-EDGE { phase frequency half | pos distance -- clocks }
  phase half 2 * MOD TO pos
  pos half < IF half pos - ELSE half 3 * pos - THEN TO distance
  distance frequency 1- + frequency / ;
: SI-STEP-LIMIT { clocks | voice count distance frequency phase -- n }
  3 0 DO
    I TO voice voice 4 SI@ TO count
    voice SI-IDLE? 0= IF
      voice SI-ENV-RATE count - 32767 AND DUP 0= IF DROP 32768 THEN
      clocks MIN TO clocks
    THEN
    voice 7 SI@ TO frequency voice 0 SI@ TO phase
    frequency voice SI-CONTROL 8 AND 0= AND IF
      phase frequency 524288 SI-EDGE clocks MIN TO clocks
      phase frequency 8388608 SI-EDGE clocks MIN TO clocks
    THEN
  LOOP clocks ;
: SI-FAST { clocks | n -- }
  BEGIN clocks 0> WHILE
    clocks SI-STEP-LIMIT TO n n SI-PHASES n SI-COUNTERS n SI-CYCLE +!
    n NEGATE +TO clocks
  REPEAT ;
\ Without sync no voice looks at another while time passes (ring modulation is read only when the
\ wave is made), so each voice goes to the end of the run at once. The envelopes never do. The noise shifts each time
\ phase bit 19 rises. SI-RISE is not set: SI-PHASES writes all of it before it reads it.
: SI-SYNC? ( -- flag ) 4 SI-R@ 11 SI-R@ OR 18 SI-R@ OR 2 AND ;
: SI-VOICE-PHASE { clocks voice -- }
  voice SI-CONTROL 8 AND IF 0 voice 0 SI! EXIT THEN
  voice 7 SI@ clocks * DUP 0= IF DROP EXIT THEN
  voice 0 SI@ TUCK + DUP SI-MASK AND voice 0 SI!
  524288 + 20 RSHIFT SWAP 524288 + 20 RSHIFT - 0 ?DO voice SI-NOISE-SHIFT LOOP ;
: SI-VOICE-ENV { clocks voice | span -- } \ from one end of the rate counter to the next
  BEGIN
    voice SI-IDLE? IF voice 4 SI@ clocks + voice SI-ENV-RATE MOD voice 4 SI! EXIT THEN
    voice SI-ENV-RATE voice 4 SI@ - 32767 AND DUP 0= IF DROP 32768 THEN TO span
    span clocks > IF voice 4 SI@ clocks + 32767 AND voice 4 SI! EXIT THEN
    0 voice 4 SI! voice SI-ENV clocks span - TO clocks
  clocks 0= UNTIL ;
\ With sync, voice v starts again at phase 0 when phase bit 23 of voice v+2 (mod 3) rises. So the
\ phases stop only at these rises; all that come in the same cycle count, then the voices restart.
: SI-NEXT-RISE ( voice -- clocks ) \ until its bit 23 rises, or a number too large to matter
  DUP SI-CONTROL 8 AND OVER 7 SI@ 0= OR IF DROP 1073741824 EXIT THEN
  DUP 0 SI@ SWAP 7 SI@ 8388608 SI-EDGE ;
: SI-SYNC-PHASES { clocks | part rise restarts -- }
  BEGIN
    clocks TO part 0 TO restarts
    3 0 DO I SI-CONTROL 2 AND IF
      I 2 + 3 MOD SI-NEXT-RISE TO rise
      rise part < IF rise TO part 0 TO restarts THEN
      rise part = IF restarts 1 I LSHIFT OR TO restarts THEN
    THEN LOOP
    3 0 DO part I SI-VOICE-PHASE LOOP
    restarts IF 3 0 DO restarts 1 I LSHIFT AND IF 0 I 0 SI! THEN LOOP THEN
    clocks part - TO clocks
  clocks 0= UNTIL ;
: SI-DIRECT ( clocks -- )
  DUP 0= IF DROP EXIT THEN
  SI-SYNC? IF DUP SI-SYNC-PHASES ELSE 3 0 DO DUP I SI-VOICE-PHASE LOOP THEN
  3 0 DO DUP I SI-VOICE-ENV LOOP SI-CYCLE +! ;
65536 CONSTANT SI-DIRECT-MAX \ longer runs could overflow frequency * clocks
\ SI-SLOW chooses the way, for the tests: 0 the fastest that is right, 1 cycle by cycle, 2 SI-FAST.
: SI-RAW-RUN ( clocks -- )
  DUP 0< IF -24 THROW THEN
  DUP 9223372036854775807 SI-CYCLE @ - > IF -24 THROW THEN
  SI-SLOW @ ?DUP IF 1 = IF 0 ?DO SI-TICK LOOP ELSE SI-FAST THEN EXIT THEN
  DUP SI-DIRECT-MAX > IF SI-FAST ELSE SI-DIRECT THEN ;
: SI-RAW-TO ( cycle -- ) DUP SI-CYCLE @ < IF -24 THROW THEN SI-CYCLE @ - SI-RAW-RUN ;
: SI-CHECK-WRITE { value address cycle -- }
  value 0 256 WITHIN 0= IF -24 THROW THEN
  address 54272 54297 WITHIN 0= IF -24 THROW THEN
  cycle SI-CYCLE @ < IF -24 THROW THEN ;
: SI-STORE { value address | offset voice field old -- }
  address 54272 - TO offset offset 25 >= IF EXIT THEN
  offset 21 < IF
    offset 7 / TO voice offset 7 MOD TO field
    field 3 = IF value 15 AND TO value THEN
    field 4 = IF
      voice SI-CONTROL TO old
      old value XOR 1 AND IF
        value 1 AND IF 0 voice 3 SI! 0 voice 6 SI! ELSE 2 voice 3 SI! THEN
      THEN
      value 8 AND IF 0 voice 0 SI! 8388600 voice 1 SI!
      ELSE old 8 AND IF 8388600 voice 1 SI! THEN THEN
    THEN
    value offset CELLS SI-REGS + !
    field 2 < IF
      voice 7 * SI-R@ voice 7 * 1+ SI-R@ 8 LSHIFT OR voice 7 SI!
    THEN
    field 2 = field 3 = OR IF
      voice 7 * 2 + SI-R@ voice 7 * 3 + SI-R@ 8 LSHIFT OR voice 8 SI!
    THEN
  ELSE
    offset 21 = IF value 7 AND TO value THEN
    value offset CELLS SI-REGS + !
  THEN ;
: SI-COMPACT ( -- )
  SI-EVENT-INDEX @ 3 * CELLS SI-EVENTS + SI-EVENTS
  SI-EVENT-COUNT @ SI-EVENT-INDEX @ - 3 * CELLS MOVE
  SI-EVENT-INDEX @ NEGATE SI-EVENT-COUNT +! 0 SI-EVENT-INDEX ! ;
: SI-EVENT! { value address cycle | entry -- }
  value address cycle SI-CHECK-WRITE
  SI-EVENT-COUNT @ SI-EVENT-INDEX @ - 1024 >= IF -528 THROW THEN
  SI-EVENT-COUNT @ IF
    SI-EVENT-COUNT @ 1- 3 * 2 + CELLS SI-EVENTS + @ cycle > IF -24 THROW THEN
  THEN
  SI-EVENT-COUNT @ 1024 >= IF SI-COMPACT THEN
  SI-EVENT-COUNT @ 3 * CELLS SI-EVENTS + TO entry
  value entry ! address entry CELL+ ! cycle entry 2 CELLS + ! 1 SI-EVENT-COUNT +! ;
: SI-TO { cycle | entry at -- }
  cycle SI-CYCLE @ < IF -24 THROW THEN
  BEGIN SI-EVENT-INDEX @ SI-EVENT-COUNT @ < WHILE
    SI-EVENT-INDEX @ 3 * CELLS SI-EVENTS + TO entry entry 2 CELLS + @ TO at
    at cycle > IF cycle SI-RAW-TO EXIT THEN
    at SI-RAW-TO entry @ entry CELL+ @ SI-STORE 1 SI-EVENT-INDEX +!
  REPEAT cycle SI-RAW-TO ;
: SI-RUN ( clocks -- )
  DUP 0< IF -24 THROW THEN
  DUP 9223372036854775807 SI-CYCLE @ - > IF -24 THROW THEN SI-CYCLE @ + SI-TO ;
: SI-WRITE { value address cycle -- }
  value address cycle SI-CHECK-WRITE cycle SI-TO value address SI-STORE ;
: SI-WAVE1 { voice phase control waveform | fold noise -- wave12 }
  waveform CASE
    16 OF
      phase 8388608 AND TO fold
      control 4 AND IF fold voice 2 + 3 MOD 0 SI@ 8388608 AND XOR TO fold THEN
      phase 12 RSHIFT 2047 AND fold IF 2047 XOR THEN 1 LSHIFT
    ENDOF
    32 OF phase 12 RSHIFT ENDOF
    64 OF
      voice 8 SI@ DUP 0= IF DROP 4095 ELSE
        DUP 4095 = IF DROP 0 ELSE phase 12 RSHIFT SWAP >= IF 4095 ELSE 0 THEN THEN
      THEN
    ENDOF
    128 OF
      0 TO noise
      8 0 DO noise 1 LSHIFT voice 1 SI@ SI-NOISE-TAPS I CELLS + @ RSHIFT 1 AND OR TO noise LOOP
      noise 4 LSHIFT
    ENDOF
  ENDCASE ;
\ A combination of waveforms (including noise) is approximated as the bitwise AND of the
\ component 12-bit waveforms. The real chip mixes them analogically; this is not exact.
: SI-WAVE { voice | phase control waveform result -- wave12 }
  voice SI-CONTROL TO control control 240 AND TO waveform
  waveform 0= IF 0 EXIT THEN
  control 8 AND IF waveform 64 = IF 4095 ELSE 0 THEN EXIT THEN
  voice 0 SI@ TO phase
  waveform DUP 1- AND 0= IF voice phase control waveform SI-WAVE1 EXIT THEN
  4095 TO result
  4 0 DO
    waveform 16 I LSHIFT AND ?DUP IF
      >R voice phase control R> SI-WAVE1 result AND TO result
    THEN
  LOOP result ;
: SI-READ { address cycle -- byte }
  address 54272 54301 WITHIN 0= IF -24 THROW THEN
  cycle SI-CYCLE @ < IF -24 THROW THEN
  address 54299 < IF -21 THROW THEN
  cycle SI-TO
  address CASE
    54299 OF 2 SI-WAVE 4 RSHIFT ENDOF 54300 OF 2 2 SI@ ENDOF
  ENDCASE ;
: SI-CLAMP ( fp -- fp )
  DUP -8589934592 < OVER 8589934592 > OR IF 1 SI-FILTER-LIMITS +! THEN
  -8589934592 MAX 8589934592 MIN ;
: SI-FILTER { input | cutoff alpha damping high -- filtered }
  21 SI-R@ 22 SI-R@ 3 LSHIFT OR TO cutoff
  cutoff CELLS SI-FILTER-COEFFS + @ TO alpha
  1414 23 SI-R@ 4 RSHIFT 80 * - 65536 * 1000 / TO damping
  2 0 DO
    input 65536 * SI-LOW @ - damping SI-BAND @ * 65536 / - TO high
    SI-BAND @ alpha high * 65536 / + SI-CLAMP SI-BAND !
    SI-LOW @ alpha SI-BAND @ * 65536 / + SI-CLAMP SI-LOW !
  LOOP
  0 24 SI-R@ 16 AND IF SI-LOW @ + THEN
  24 SI-R@ 32 AND IF SI-BAND @ + THEN
  24 SI-R@ 64 AND IF high + THEN 65536 / ;
: SI-SAMPLE { | routed direct voice sample filtered -- s16 }
  0 TO routed 0 TO direct
  3 0 DO
    I TO voice voice 2 SI@ 0<> voice SI-CONTROL 240 AND AND IF \ a voice at level 0 gives 0
      voice SI-WAVE 2048 - voice 2 SI@ * 255 / TO sample
    ELSE 0 TO sample THEN
    23 SI-R@ 1 voice LSHIFT AND IF routed sample + TO routed
    ELSE voice 2 = 24 SI-R@ 128 AND 0<> AND 0= IF direct sample + TO direct THEN THEN
  LOOP
  routed SI-LOW @ OR SI-BAND @ OR IF routed SI-FILTER ELSE 0 THEN TO filtered
  direct filtered + 24 SI-R@ 15 AND * 3 /
  DUP -32768 < OVER 32767 > OR IF 1 SI-CLIPS +! THEN -32768 MAX 32767 MIN ;
: SI-LE! ( n addr -- ) OVER 255 AND OVER C! SWAP 8 RSHIFT 255 AND SWAP 1+ C! ;
: SI-RENDER ( addr frames -- )
  DUP 0< IF -24 THROW THEN
  0 ?DO SI-FRACTION @ SI-CPU + SI-RATE /MOD SI-RUN SI-FRACTION !
    SI-SAMPLE OVER SI-LE! 2 + LOOP DROP ;

\ ---- Emulator interface. Cycles are CPU cycles; across calls they never decrease. ----
\ Sample k is taken at SID-NEXT (the integer cycle); SI-FRACTION keeps the remainder in
\ 1/48000 cycles, so the long-run rate is exactly SI-CPU / 48000 cycles per sample.
\ When the model must advance before a render (a read, a full event queue), the samples
\ due until then go into SID-PENDING and SID-RENDER-TO hands them out first.
4096 CONSTANT SID-PENDING-MAX
CREATE SID-PENDING SID-PENDING-MAX 2 * ALLOT
VARIABLE SID-PENDING-COUNT
VARIABLE SID-NEXT
VARIABLE SID-DROPPED            \ samples lost because SID-PENDING was full
: SID-STEP ( -- ) SI-FRACTION @ SI-CPU + SI-RATE /MOD SID-NEXT +! SI-FRACTION ! ;
: SID-RESET ( cycle -- )
  SI-RESET DUP SI-CYCLE ! SID-NEXT ! SID-STEP 0 SID-PENDING-COUNT ! 0 SID-DROPPED ! ;
: SID-SAMPLE ( -- s16 ) SID-NEXT @ SI-TO SI-SAMPLE SID-STEP ;
: SID-CATCH-UP ( cycle -- )       \ samples up to cycle into SID-PENDING, then the model to cycle
  BEGIN SID-NEXT @ OVER <= WHILE
    SID-SAMPLE SID-PENDING-COUNT @ SID-PENDING-MAX < IF
      SID-PENDING SID-PENDING-COUNT @ 2 * + SI-LE! 1 SID-PENDING-COUNT +!
    ELSE DROP 1 SID-DROPPED +! THEN
  REPEAT SI-TO ;
: SID-LAST ( -- cycle )           \ the cycle a new event may not precede
  SI-CYCLE @ SI-EVENT-COUNT @ SI-EVENT-INDEX @ > IF
    SI-EVENT-COUNT @ 1- 3 * 2 + CELLS SI-EVENTS + @ MAX THEN ;
: SID-WRITE-AT { byte reg cycle -- }
  reg 25 U< 0= IF EXIT THEN
  cycle SID-LAST MAX TO cycle
  SI-EVENT-COUNT @ SI-EVENT-INDEX @ - 1024 >= IF cycle SID-CATCH-UP THEN
  byte 255 AND reg 54272 + cycle SI-EVENT! ;
: SID-READ-AT { reg cycle -- byte }
  reg 25 = reg 26 = OR IF 255 EXIT THEN
  reg 27 = reg 28 = OR 0= IF 0 EXIT THEN
  cycle SI-CYCLE @ MAX TO cycle
  cycle SID-CATCH-UP
  reg 27 = IF 2 SI-WAVE 4 RSHIFT ELSE 2 2 SI@ THEN ;
: SID-RENDER-TO { addr cycle | n -- n } \ addr holds SID-PENDING-MAX samples; more are dropped
  SID-PENDING addr SID-PENDING-COUNT @ 2 * MOVE
  SID-PENDING-COUNT @ TO n 0 SID-PENDING-COUNT !
  BEGIN SID-NEXT @ cycle <= WHILE
    SID-SAMPLE n SID-PENDING-MAX < IF addr n 2 * + SI-LE! n 1+ TO n ELSE DROP 1 SID-DROPPED +! THEN
  REPEAT n ;
SI-RESET 0 SID-RESET
