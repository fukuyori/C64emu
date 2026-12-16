\ 6510 changes: the I/O port through zero-page and absolute stores, and NMOS decimal mode.
\ Run from the project root: sigma tests/cpu.fs
INCLUDE tests/check.fs
ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
MEMORY-RESET
VARIABLE AT
: ORG ( address -- ) DUP AT ! R.PC ! ;
: B, ( byte -- ) AT @ RAM + C! 1 AT +! ;
: STEP ( -- ) PC@ READ 1 R.PC +! CELLS OPCODES + @ EXECUTE ;
: STEPS ( n -- ) 0 ?DO STEP LOOP ;

\ Zero-page and absolute stores to $00/$01 switch banks.
$1000 ORG $A9 B, $2F B, $85 B, $00 B,   \ LDA #$2F  STA $00
$A9 B, $35 B, $85 B, $01 B,             \ LDA #$35  STA $01   (RAM at $A000/$E000)
T{ 4 STEPS $E000 READ -> RAM $E000 + C@ }T
$E6 B, $01 B,                           \ INC $01   ($36: KERNAL back)
T{ STEP $E000 READ -> KERNAL-ROM C@ }T
T{ 1 RAM + C@ -> $36 }T
$A9 B, $37 B, $8D B, $01 B, $00 B,      \ LDA #$37  STA $0001
T{ 2 STEPS $A000 READ -> BASIC-ROM C@ }T
$C6 B, $01 B,                           \ DEC $01   ($36)
T{ STEP $A000 READ $A000 RAM + C@ = -> TRUE }T
$A2 B, $01 B, $A9 B, $33 B, $95 B, $00 B, \ LDX #1  LDA #$33  STA $00,X (CHARGEN at $D000)
T{ 3 STEPS $D000 READ -> CHAR-ROM C@ }T
$A9 B, $37 B, $85 B, $01 B, T{ 2 STEPS 1 RAM + C@ -> $37 }T

\ Decimal mode with a few known results.
: D-OP ( a b carry opcode -- a' carry' ) \ SED, set carry, LDA #a, op #b
 { a b c op } $2000 ORG $F8 B, c IF $38 ELSE $18 THEN B, $A9 B, a B, op B, b B, $D8 B,
 5 STEPS R.A @ F.C @ ;
: D-ADC ( a b carry -- a' carry' ) $69 D-OP ;
: D-SBC ( a b carry -- a' carry' ) $E9 D-OP ;
T{ $58 $46 0 D-ADC -> $04 1 }T
T{ $12 $34 0 D-ADC -> $46 0 }T
T{ $99 $01 0 D-ADC -> $00 1 }T
T{ $46 $12 1 D-SBC -> $34 1 }T
T{ $00 $01 1 D-SBC -> $99 0 }T
T{ $40 $13 0 D-SBC -> $26 1 }T
\ Every pair of valid BCD numbers, with and without carry, against decimal arithmetic.
: BCD ( n -- byte ) 10 /MOD 4 LSHIFT OR ;
VARIABLE BAD
: ALL-BCD ( -- )
 0 BAD ! 100 0 DO 100 0 DO 2 0 DO
  K BCD J BCD I D-ADC  K J + I + DUP 99 > 1 AND SWAP 100 MOD BCD SWAP
  ROT <> ROT ROT <> OR IF 1 BAD +! THEN
  K BCD J BCD I D-SBC  K J - I + 1- DUP 0< 0= 1 AND SWAP 100 + 100 MOD BCD SWAP
  ROT <> ROT ROT <> OR IF 1 BAD +! THEN
 LOOP LOOP LOOP ;
T{ ALL-BCD BAD @ -> 0 }T
\ Binary mode is unchanged.
: B-ADC ( a b carry -- a' carry' ) $2000 ORG $D8 B, IF $38 ELSE $18 THEN B, $A9 B, SWAP B, $69 B, B, 4 STEPS R.A @ F.C @ ;
T{ $58 $46 0 B-ADC -> $9E 0 }T
T{ $FF $01 0 B-ADC -> $00 1 }T
PREVIOUS
CHECK-DONE
