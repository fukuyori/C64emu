\ The first program of a disk image (D64) or a tape image (T64), as the bytes of a PRG file
\ (load address first). No drive is emulated: programs that load more files later do not work.
\ The results are from ALLOCATE; MEDIA-NAME holds the name (PETSCII, 16 bytes, $A0 padded).
CREATE MEDIA-NAME 16 ALLOT
: NAME! ( addr -- ) MEDIA-NAME 16 MOVE ;
: LE16 ( addr -- n ) DUP C@ SWAP 1+ C@ 8 LSHIFT OR ;
: CHAR-UP ( c -- C ) DUP [CHAR] a [CHAR] z 1+ WITHIN IF 32 - THEN ;
: ENDS-WITH? { a n b m -- flag } \ a n ends with b m, letters in either case
 n m < IF FALSE EXIT THEN
 m 0 ?DO a n m - + I + C@ CHAR-UP b I + C@ CHAR-UP <> IF UNLOOP FALSE EXIT THEN LOOP TRUE ;
: .MEDIA-NAME ( -- ) 16 0 DO MEDIA-NAME I + C@ DUP $A0 = IF DROP LEAVE THEN 127 AND EMIT LOOP ;

\ ---- D64: 35 or 40 tracks (174848 / 196608 bytes, with or without the error bytes).
CREATE TRACK-START 42 CELLS ALLOT \ first sector of each track (1-40) from the start of the image
:NONAME 0 41 1 DO DUP TRACK-START I CELLS + !
  I 18 < IF 21 ELSE I 25 < IF 19 ELSE I 31 < IF 18 ELSE 17 THEN THEN THEN + LOOP DROP ; EXECUTE
: SECTORS ( track -- n ) DUP 1+ CELLS TRACK-START + @ SWAP CELLS TRACK-START + @ - ;
: SECTOR { img n t s -- addr } \ the 256 bytes of track t, sector s
 t 1 41 WITHIN 0= IF BAD-FILE THROW THEN s t SECTORS < 0= IF BAD-FILE THROW THEN
 t CELLS TRACK-START + @ s + 256 * DUP 256 + n > IF BAD-FILE THROW THEN img + ;
: D64-FIRST ( img n -- track sector ) \ the first program in the directory
 { img n } 18 1 { t s }
 20 0 DO \ at most 20 directory sectors
  img n t s SECTOR { blk }
  8 0 DO blk I 32 * + { e }
   e 2 + C@ DUP 7 AND 2 = SWAP $80 AND 0<> AND IF e 5 + NAME! e 3 + C@ e 4 + C@ UNLOOP UNLOOP EXIT THEN
  LOOP
  blk C@ 0= IF NO-PROGRAM THROW THEN blk C@ TO t blk 1+ C@ TO s
 LOOP BAD-FILE THROW ;
: D64>PRG ( img n -- bytes n ) \ follows the chain of sectors of the first program
 2DUP D64-FIRST { img n t s }
 65536 512 + ALLOCATE THROW 0 { out len }
 BEGIN
  img n t s ['] SECTOR CATCH IF 2DROP 2DROP out FREE DROP BAD-FILE THROW THEN { blk }
  blk C@ IF 254 ELSE blk 1+ C@ 1- 0 MAX THEN { count }
  len count + 65538 > IF out FREE DROP BAD-FILE THROW THEN
  blk 2 + out len + count MOVE len count + TO len
  blk C@ WHILE blk C@ TO t blk 1+ C@ TO s
 REPEAT out len ;
: D64? ( n -- flag ) DUP 174848 = OVER 175531 = OR OVER 196608 = OR SWAP 197376 = OR ;

\ ---- T64: a header of 64 bytes, then entries of 32 bytes.
: T64>PRG ( img n -- bytes n )
 { img n } n 64 < IF BAD-FILE THROW THEN
 img $22 + LE16 0 ?DO
  img 64 + I 32 * + { e }
  e 32 + img n + > IF BAD-FILE THROW THEN
  e C@ 1 = IF
   e 16 + NAME! e 2 + LE16 e 4 + LE16 e 8 + @ $FFFFFFFF AND { start end offset }
   offset n < 0= IF BAD-FILE THROW THEN
   end start - DUP 0> 0= IF DROP 65536 THEN n offset - MIN { len }  \ the end address is often wrong
   len 2 + ALLOCATE THROW { out }
   start out C! start 8 RSHIFT out 1+ C! img offset + out 2 + len MOVE
   out len 2 + UNLOOP EXIT
  THEN
 LOOP NO-PROGRAM THROW ;
: T64? ( img n -- flag ) 32 < IF DROP FALSE EXIT THEN S" C64" TUCK COMPARE 0= ;

\ ---- By kind: bytes of a PRG (copied), a D64 or a T64, from the name's extension.
: IMAGE>PRG { img n a u -- bytes n }
 a u S" .d64" ENDS-WITH? IF img n D64>PRG EXIT THEN
 a u S" .t64" ENDS-WITH? IF img n T64>PRG EXIT THEN
 a u S" .prg" ENDS-WITH? IF MEDIA-NAME 16 $A0 FILL n ALLOCATE THROW DUP img SWAP n MOVE n EXIT THEN
 NO-PROGRAM THROW ;

\ ---- RP9 (C64 Forever): a ZIP; the first D64, T64 or PRG entry in it.
1048576 CONSTANT IMAGE-LIMIT
: MEDIA-ENTRY? ( a n -- flag )
 2DUP S" .d64" ENDS-WITH? >R 2DUP S" .t64" ENDS-WITH? >R S" .prg" ENDS-WITH? R> OR R> OR ;
: ZIP-ENTRY>PRG { i zip | size img -- bytes n }
 i zip ZIP-SIZE TO size size IMAGE-LIMIT > IF BAD-FILE THROW THEN
 size 1 MAX ALLOCATE THROW TO img
 img size i zip ZIP-READ ?DUP IF NIP img FREE DROP THROW THEN DROP
 img size i zip ZIP-NAME ['] IMAGE>PRG CATCH img FREE DROP THROW ;
: (RP9>PRG) { zip -- bytes n }
 zip ZIP-COUNT 0 ?DO I zip ZIP-NAME MEDIA-ENTRY? IF I zip ZIP-ENTRY>PRG UNLOOP EXIT THEN LOOP
 NO-PROGRAM THROW ;
: RP9>PRG ( a n -- bytes n )
 ZIP-OPEN THROW { zip } zip ['] (RP9>PRG) CATCH zip ZIP-CLOSE DROP THROW ;

\ ---- A file given to --prg: RP9, D64, T64, else a PRG.
: MEDIA>PRG { a n | img size -- bytes n }
 a n S" .rp9" ENDS-WITH? IF a n RP9>PRG EXIT THEN
 a n S" .d64" ENDS-WITH? a n S" .t64" ENDS-WITH? OR 0= IF
  MEDIA-NAME 16 $A0 FILL a n 65538 SLURP EXIT THEN
 a n IMAGE-LIMIT SLURP TO size TO img
 img size a n ['] IMAGE>PRG CATCH img FREE DROP THROW ;
: LOAD-MEDIA ( a n -- ) MEDIA>PRG OVER >R ['] LOAD-PRG-BYTES CATCH R> FREE DROP THROW ;
