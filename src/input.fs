\ Keyboard matrix and joysticks as CIA1 sees them. A key is column * 8 + row: the column is
\ driven by CIA1 port A (bit = column), the row is read on port B (bit = row).
CREATE KEY-MATRIX 8 ALLOT KEY-MATRIX 8 ERASE \ for each column, the rows of the keys held
VARIABLE JOY1 VARIABLE JOY2 \ held: 1 up, 2 down, 4 left, 8 right, 16 fire
: KEYS-UP ( -- ) KEY-MATRIX 8 ERASE ;
: KEY-DOWN ( key -- ) DUP 0< IF DROP EXIT THEN 8 /MOD KEY-MATRIX + DUP C@ ROT 1 SWAP LSHIFT OR SWAP C! ;
\ Port B reads the rows of the keys in the columns driven low, and joystick 1.
: ROWS-LOW ( pa-out pb-out -- low ) DROP 0 SWAP 8 0 DO DUP I RSHIFT 1 AND 0= IF SWAP KEY-MATRIX I + C@ OR SWAP THEN LOOP DROP JOY1 @ OR ;
\ Port A reads the columns of the keys in the rows driven low (and of joystick 1), and joystick 2.
: COLUMNS-LOW ( rows-low pa-out -- low )
 DROP JOY1 @ OR 0 8 0 DO OVER KEY-MATRIX I + C@ AND IF 1 I LSHIFT OR THEN LOOP NIP JOY2 @ OR ;
' ROWS-LOW IS CIA1-PORT-B
:NONAME ( pb-out pa-out -- low ) >R INVERT 255 AND R> COLUMNS-LOW ; IS CIA1-PORT-A
\ C64 keys
: K: ( col row "name" -- ) SWAP 8 * + CONSTANT ;
0 0 K: C-DEL   0 1 K: C-RETURN 0 2 K: C-RIGHT  0 3 K: C-F7   0 4 K: C-F1   0 5 K: C-F3   0 6 K: C-F5   0 7 K: C-DOWN
1 7 K: C-LSHIFT 5 0 K: C-PLUS  5 3 K: C-MINUS  5 5 K: C-COLON 5 6 K: C-AT  5 7 K: C-COMMA 5 4 K: C-PERIOD
6 0 K: C-POUND 6 1 K: C-STAR   6 2 K: C-SEMICOLON 6 3 K: C-HOME 6 4 K: C-RSHIFT 6 5 K: C-EQUALS 6 6 K: C-UPARROW 6 7 K: C-SLASH
7 1 K: C-LEFTARROW 7 2 K: C-CTRL 7 4 K: C-SPACE 7 5 K: C-COMMODORE 7 7 K: C-STOP
\ Letters and digits
: K, ( col row -- ) SWAP 8 * + , ;
CREATE LETTER-KEYS \ A..Z
 1 2 K, 3 4 K, 2 4 K, 2 2 K, 1 6 K, 2 5 K, 3 2 K, 3 5 K, 4 1 K, 4 2 K, 4 5 K, 5 2 K, 4 4 K,
 4 7 K, 4 6 K, 5 1 K, 7 6 K, 2 1 K, 1 5 K, 2 6 K, 3 6 K, 3 7 K, 1 1 K, 2 7 K, 3 1 K, 1 4 K,
CREATE DIGIT-KEYS \ 0..9
 4 3 K, 7 0 K, 7 3 K, 1 0 K, 1 3 K, 2 0 K, 2 3 K, 3 0 K, 3 3 K, 4 0 K,
: LETTER-KEY ( char -- key ) [CHAR] A - CELLS LETTER-KEYS + @ ;
: DIGIT-KEY ( char -- key ) [CHAR] 0 - CELLS DIGIT-KEYS + @ ;
: INPUT-RESET ( -- ) KEYS-UP 0 JOY1 ! 0 JOY2 ! ;
