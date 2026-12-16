\ C64 memory: 64 KiB RAM, 1 KiB color RAM, BASIC/KERNAL/CHARGEN ROMs, the 6510 I/O port
\ at $00/$01, and the PLA that maps them (no cartridge: EXROM = GAME = 1).
\ Loaded after bus.fs and before cpu.fs, which calls PORT-STORE for zero-page stores to $00/$01.
CREATE BASIC-ROM 8192 ALLOT    BASIC-ROM 8192 ERASE
CREATE KERNAL-ROM 8192 ALLOT   KERNAL-ROM 8192 ERASE
CREATE CHAR-ROM 4096 ALLOT     CHAR-ROM 4096 ERASE
CREATE COLOR-RAM 1024 ALLOT    COLOR-RAM 1024 ERASE

\ ---- ROMs. Only the images below are accepted (CRC32 of the whole file).
\ KERNAL 901227-03, BASIC 901226-01, CHARGEN 901225-01; see docs/PLAN.md for their SHA1.
$DBE3E7C7 CONSTANT KERNAL-CRC  $F833D117 CONSTANT BASIC-CRC  $EC4272EE CONSTANT CHARGEN-CRC
: LOAD-IMAGE { name size dest length crc | bytes n -- }
 name size length SLURP TO n TO bytes
 n length <> IF bytes FREE DROP BAD-FILE THROW THEN
 0 bytes n CRC32 crc <> IF bytes FREE DROP UNSUPPORTED THROW THEN
 bytes dest length MOVE bytes FREE THROW ;
: LOAD-KERNAL ( c-addr u -- ) KERNAL-ROM 8192 KERNAL-CRC LOAD-IMAGE ;
: LOAD-BASIC ( c-addr u -- ) BASIC-ROM 8192 BASIC-CRC LOAD-IMAGE ;
: LOAD-CHARGEN ( c-addr u -- ) CHAR-ROM 4096 CHARGEN-CRC LOAD-IMAGE ;

\ ---- I/O chips. Each gets the register number (address within its mirror) and uses IO-CYCLE.
DEFER VIC-READ ( reg -- byte )    DEFER VIC-WRITE ( byte reg -- )
DEFER SID-READ ( reg -- byte )    DEFER SID-WRITE ( byte reg -- )
DEFER CIA1-READ ( reg -- byte )   DEFER CIA1-WRITE ( byte reg -- )
DEFER CIA2-READ ( reg -- byte )   DEFER CIA2-WRITE ( byte reg -- )
' NO-IO-READ IS VIC-READ  ' NO-IO-WRITE IS VIC-WRITE  ' NO-IO-READ IS SID-READ  ' NO-IO-WRITE IS SID-WRITE
' NO-IO-READ IS CIA1-READ ' NO-IO-WRITE IS CIA1-WRITE ' NO-IO-READ IS CIA2-READ ' NO-IO-WRITE IS CIA2-WRITE
0 VALUE OPEN-BUS \ $DE00-$DFFF without a cartridge. The real value is the last byte the VIC fetched.

\ ---- The 6510 port. Bits 0-2 are LORAM, HIRAM and CHAREN; an input bit reads as 1 (pull-up)
\ for bits 0-2 and 4 (cassette sense: no button pressed), 0 for the others.
\ The CPU reads $00/$01 from RAM like any zero-page byte, so RAM holds the values read.
VARIABLE PORT-DDR VARIABLE PORT-DATA
VARIABLE BANKING \ the three PLA bits now mapped, or -1
: PORT-VALUE ( -- byte ) PORT-DATA @ PORT-DDR @ AND PORT-DDR @ INVERT $17 AND OR ;
: MAP-READS ( host page count -- ) 0 ?DO 2DUP MAP-READ 1+ SWAP 256 + SWAP LOOP 2DROP ;
: MAP-BANKS ( bits -- ) \ $A000-$FFFF; RAM below is always RAM
 DUP BANKING @ = IF DROP EXIT THEN DUP BANKING !
 RAM $A000 + $A0 96 MAP-RAM
 DUP 3 AND 3 = IF BASIC-ROM $A0 32 MAP-READS THEN
 DUP 2 AND IF KERNAL-ROM $E0 32 MAP-READS THEN
 DUP 3 AND IF
  DUP 4 AND IF $D0 8 MAP-IO COLOR-RAM $D8 4 MAP-RAM $DC 4 MAP-IO ELSE CHAR-ROM $D0 16 MAP-READS THEN
 THEN DROP ;
: PORT-UPDATE ( -- )
 PORT-DDR @ RAM C! PORT-VALUE RAM 1+ C!
 PORT-DATA @ PORT-DDR @ INVERT OR 7 AND MAP-BANKS ;
: PORT-STORE ( byte host -- ) RAM - IF PORT-DATA ! ELSE PORT-DDR ! THEN PORT-UPDATE ;

\ ---- I/O words for the bus. Page 0 is read as RAM and written here, for $00/$01.
: C64-IO-READ ( address -- byte )
 DUP $D400 < IF 63 AND VIC-READ EXIT THEN
 DUP $D800 < IF 31 AND SID-READ EXIT THEN
 DUP $DC00 < IF DROP OPEN-BUS EXIT THEN \ color RAM is mapped as memory
 DUP $DD00 < IF 15 AND CIA1-READ EXIT THEN
 DUP $DE00 < IF 15 AND CIA2-READ EXIT THEN
 DROP OPEN-BUS ;
: C64-IO-WRITE ( byte address -- )
 DUP 256 < IF DUP 2 < IF RAM + PORT-STORE ELSE RAM + C! THEN EXIT THEN
 DUP $D400 < IF 63 AND VIC-WRITE EXIT THEN
 DUP $D800 < IF 31 AND SID-WRITE EXIT THEN
 DUP $DC00 < IF 2DROP EXIT THEN
 DUP $DD00 < IF 15 AND CIA1-WRITE EXIT THEN
 DUP $DE00 < IF 15 AND CIA2-WRITE EXIT THEN
 2DROP ;

\ ---- Power on. RAM comes up in the common $00/$FF pattern of 64-byte blocks (as in VICE);
\ some programs read uninitialized memory.
: RAM-PATTERN ( -- ) 65536 0 DO I 64 AND IF $FF ELSE 0 THEN RAM I + C! LOOP ;
: MEMORY-RESET ( -- )
 RAM-PATTERN COLOR-RAM 1024 ERASE
 RAM 0 256 MAP-RAM RAM 0 1 MAP-ROM \ page 0: plain reads, writes through C64-IO-WRITE
 ['] C64-IO-READ IO-READ-XT ! ['] C64-IO-WRITE IO-WRITE-XT !
 -1 BANKING ! 0 PORT-DDR ! $3F PORT-DATA ! PORT-UPDATE ;
\ The VIC sees 16 KiB of RAM at a time, with CHARGEN at $1000-$1FFF of banks 0 and 2.
: VIC-BYTE ( bank-base address14 -- byte )
 DUP $3000 AND $1000 = 2 PICK $4000 AND 0= AND IF NIP $FFF AND CHAR-ROM + C@ EXIT THEN + RAM + C@ ;
