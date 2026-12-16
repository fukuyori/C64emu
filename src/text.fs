\ Text in and out of the C64: a text file typed through the KERNAL keyboard buffer (instead of
\ pasting) and the screen saved as a text file (instead of copying).
\ Typing: the buffer at $0277 holds 10 characters and $C6 counts them; it is filled again when
\ the KERNAL has taken all. Lower case becomes upper case, a line feed RETURN, a tab a space;
\ \ ^ _ become the pound sign and the arrows; other characters are left out.
$0277 CONSTANT KEY-BUFFER  $C6 CONSTANT KEY-COUNT  10 CONSTANT KEY-BUFFER-SIZE
VARIABLE TYPING  VARIABLE TYPING-POS  VARIABLE TYPING-LEN  VARIABLE TYPING-PREV
: >PETSCII ( char -- petscii | -1 )
 DUP 10 = IF DROP 13 EXIT THEN
 DUP 9 = IF DROP 32 EXIT THEN
 DUP [CHAR] a [CHAR] z 1+ WITHIN IF 32 - EXIT THEN
 DUP 32 96 WITHIN IF EXIT THEN
 DROP -1 ;
: TYPING-STOP ( -- ) TYPING @ ?DUP IF FREE DROP THEN 0 TYPING ! 0 TYPING-POS ! 0 TYPING-LEN ! ;
: TYPE-TEXT ( bytes n -- ) \ type the text from ALLOCATE, which TYPING-STOP frees
 TYPING-STOP TYPING-LEN ! TYPING ! 0 TYPING-PREV ! ;
: TYPE-FILE ( a n -- ) 1048576 SLURP TYPE-TEXT ;
: TYPING? ( -- flag ) TYPING-POS @ TYPING-LEN @ < ;
: NEXT-PETSCII ( -- petscii | -1 ) \ the next character of the text; CR LF gives one RETURN
 TYPING @ TYPING-POS @ + C@ 1 TYPING-POS +!
 DUP 10 = TYPING-PREV @ 13 = AND IF DROP 0 TYPING-PREV ! -1 EXIT THEN
 DUP TYPING-PREV ! DUP 13 = IF DROP 10 THEN >PETSCII ;
: TYPE-FEED ( -- ) \ once a frame: fill the empty keyboard buffer
 TYPING? 0= IF EXIT THEN
 KEY-COUNT RAM + C@ IF EXIT THEN
 0 BEGIN DUP KEY-BUFFER-SIZE < TYPING? AND WHILE
  NEXT-PETSCII DUP 0< IF DROP ELSE OVER KEY-BUFFER + RAM + C! 1+ THEN
 REPEAT KEY-COUNT RAM + C!
 TYPING? 0= IF TYPING-STOP THEN ;

\ The screen as text: 25 lines, spaces at the line ends and empty lines at the end left out.
\ Reversed characters are shown plain; the pound sign and the arrows become \ ^ _ and graphic
\ characters ?.
CREATE SCREEN-TEXT 25 41 * ALLOT VARIABLE SCREEN-TEXT#
: SCREEN-LINE ( row -- a n ) \ the row in SCREEN-TEXT without its trailing spaces
 41 * SCREEN-TEXT + 40 BEGIN DUP WHILE 2DUP 1- + C@ BL = WHILE 1- REPEAT THEN ;
: SCREEN>TEXT ( -- a n )
 VIC-BANK MATRIX-BASE + RAM + { s }
 25 0 DO 40 0 DO s J 40 * I + + C@ SCREEN-CHAR SCREEN-TEXT J 41 * I + + C! LOOP LOOP
 0 SCREEN-TEXT# ! 0 { last } 25 0 DO I SCREEN-LINE NIP IF I 1+ TO last THEN LOOP
 last 0 ?DO I SCREEN-LINE >R SCREEN-TEXT SCREEN-TEXT# @ + R@ MOVE R> SCREEN-TEXT# +!
  10 SCREEN-TEXT SCREEN-TEXT# @ + C! 1 SCREEN-TEXT# +! LOOP
 SCREEN-TEXT SCREEN-TEXT# @ ;
: SAVE-SCREEN-TEXT { a n | f -- }
 a n W/O BIN CREATE-FILE THROW TO f
 SCREEN>TEXT f WRITE-FILE f CLOSE-FILE SWAP THROW THROW ;

\ ---- PRG files: two bytes of load address, then the bytes, put into RAM as LOAD does.
\ A program at $0801 (BASIC) also sets the end pointers of BASIC (VARTAB, ARYTAB, STREND).
$0801 CONSTANT BASIC-START
VARIABLE PRG-START VARIABLE PRG-END
: RAM-W! ( n address -- ) 2DUP RAM + C! SWAP 8 RSHIFT SWAP 1+ RAM + C! ;
: LOAD-PRG-BYTES ( bytes n -- ) \ into RAM; PRG-START and PRG-END (exclusive)
 DUP 3 < IF BAD-FILE THROW THEN
 OVER C@ 2 PICK 1+ C@ 8 LSHIFT OR { bytes n start }
 n 2 - start + $10000 > IF BAD-FILE THROW THEN
 bytes 2 + start RAM + n 2 - MOVE
 start PRG-START ! start n + 2 - PRG-END !
 PRG-END @ $AE RAM-W!
 PRG-START @ BASIC-START = IF PRG-END @ DUP $2D RAM-W! DUP $2F RAM-W! $31 RAM-W! THEN ;
: LOAD-PRG ( a n -- ) 65538 SLURP OVER >R ['] LOAD-PRG-BYTES CATCH R> FREE DROP THROW ;
