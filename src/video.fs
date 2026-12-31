\ Drawing of one raster line into PICTURE: one byte a pixel, the C64 color number 0-15.
\ The picture is 384 pixels wide (the 320 of the display window and 32 of border at each side);
\ PAL shows lines 16-287 (272 lines), NTSC lines 28-262 (235 lines).
\ X positions in the picture are the VIC's sprite X plus 8: the display window starts at X 24.
384 CONSTANT WIDTH 272 CONSTANT MAX-HEIGHT
272 VALUE HEIGHT 16 VALUE FIRST-LINE
: PAL-PICTURE ( -- ) 272 TO HEIGHT 16 TO FIRST-LINE ;
: NTSC-PICTURE ( -- ) 235 TO HEIGHT 28 TO FIRST-LINE ;
CREATE PICTURE WIDTH MAX-HEIGHT * ALLOT PICTURE WIDTH MAX-HEIGHT * ERASE
CREATE FOREGROUND WIDTH 16 + ALLOT \ $FF where this line's graphics are foreground (for sprites)
\ Colors as measured by Philip "Pepto" Timmermann (PAL), see docs/SOURCES.md.
CREATE PALETTE
$000000 , $FFFFFF , $68372B , $70A4B2 , $6F3D86 , $588D43 , $352879 , $B8C76F ,
$6F4F25 , $433900 , $9A6759 , $444444 , $6C6C6C , $9AD284 , $6C5EB5 , $959595 ,
HERE 240 CELLS ALLOT 240 CELLS ERASE \ GFX-INDEXED reads 256 colors

\ A byte of graphics as eight pixel bytes in one cell: $FF where the bit is set, bit 7 first.
CREATE EXPAND 256 CELLS ALLOT
: EXPAND-BYTE ( byte -- cell ) 0 8 0 DO OVER 128 I RSHIFT AND IF 255 I 8 * LSHIFT OR THEN LOOP NIP ;
:NONAME 256 0 DO I EXPAND-BYTE EXPAND I CELLS + ! LOOP ; EXECUTE
$0101010101010101 CONSTANT ONES
: COLOR8 ( color -- cell ) 15 AND ONES * ;
: MIX ( fg-cell bg-cell mask -- cell ) TUCK INVERT AND >R AND R> OR ;

VARIABLE VBORDER TRUE VBORDER ! \ the vertical border flip-flop
: BORDER-COLOR ( -- color ) $20 VREG 15 AND ;
: BG0 ( -- color ) $21 VREG 15 AND ;
\ Host address of the 2 KiB character set as the VIC sees it (CHARGEN in banks 0 and 2).
: CHARSET-HOST ( -- address )
 VIC-BANK CHAR-BASE { bank base }
 base $3000 AND $1000 = bank $4000 AND 0= AND IF CHAR-ROM base $800 AND + ELSE RAM bank + base + THEN ;

\ A multicolor byte: masks of the low and high bit of each pixel pair, bit 7-6 first.
CREATE MC-LOW 256 CELLS ALLOT CREATE MC-HIGH 256 CELLS ALLOT
: PAIR-MASK ( pair -- cell ) $FFFF SWAP 16 * LSHIFT ;
:NONAME 256 0 DO 0 0 4 0 DO
  J 6 I 2* - RSHIFT 3 AND
  DUP 1 AND IF ROT I PAIR-MASK OR -ROT THEN
  2 AND IF I PAIR-MASK OR THEN
 LOOP MC-HIGH I CELLS + ! MC-LOW I CELLS + ! LOOP ; EXECUTE
: MIX4 { c0 c1 c2 c3 low high -- cell } \ color cells by pixel pair 00 01 10 11
 c0 low high OR INVERT AND  c1 low high INVERT AND AND OR
 c2 high low INVERT AND AND OR  c3 high low AND AND OR ;
: BGC ( n -- cell ) $21 + VREG COLOR8 ;

\ ---- The display modes: ECM ($D011 bit 6), BMM ($D011 bit 5), MCM ($D016 bit 4).
\ Each stores 40 cells of pixels at dest and the foreground mask (sprite priority, collisions).
\ The invalid modes (ECM with BMM or MCM) are black but keep their foreground.
VARIABLE GLYPHS VARIABLE BLACK?
: MODE ( -- 0-7 ) $11 VREG $60 AND 4 RSHIFT $16 VREG $10 AND 4 RSHIFT OR ;
: GLYPH ( code -- byte ) 8 * GLYPHS @ + C@ ;
: BITMAP-BYTE ( i -- byte ) VC @ + 1023 AND 8 * RC @ + BITMAP-BASE + VIC-BANK SWAP VIC-BYTE ;
: COLOR-OF ( i -- color ) COLORS + C@ ;
: CHAR-OF ( i -- code ) MATRIX + C@ ;
: HIRES ( byte fg bg -- mask cell ) >R >R CELLS EXPAND + @ R> COLOR8 R> COLOR8 2 PICK MIX ;
: STORE ( mask cell i dest -- ) { mask cell i dest }
 mask FOREGROUND 32 + i 8 * + ! BLACK? @ IF 0 ELSE cell THEN dest i 8 * + ! ;
: TEXT-CELL ( i -- mask cell )
 DUP CHAR-OF GLYPH SWAP COLOR-OF BG0 HIRES ;
: MC-TEXT-CELL ( i -- mask cell )
 DUP COLOR-OF DUP 8 AND 0= IF 7 AND >R CHAR-OF GLYPH R> BG0 HIRES EXIT THEN
 7 AND COLOR8 SWAP CHAR-OF GLYPH CELLS { c3 g }
 MC-HIGH g + @ DUP >R  0 BGC 1 BGC 2 BGC c3 MC-LOW g + @ R> MIX4 ;
: ECM-CELL ( i -- mask cell )
 DUP CHAR-OF DUP 63 AND GLYPH SWAP 6 RSHIFT $21 + VREG ROT COLOR-OF SWAP HIRES ;
: BITMAP-CELL ( i -- mask cell )
 DUP BITMAP-BYTE SWAP CHAR-OF DUP 4 RSHIFT SWAP 15 AND HIRES ;
: MC-BITMAP-CELL ( i -- mask cell )
 DUP BITMAP-BYTE CELLS SWAP DUP CHAR-OF SWAP COLOR-OF { g m c }
 MC-HIGH g + @ DUP >R  0 BGC m 4 RSHIFT COLOR8 m 15 AND COLOR8 c COLOR8 MC-LOW g + @ R> MIX4 ;
CREATE MODE-CELLS ' TEXT-CELL , ' MC-TEXT-CELL , ' BITMAP-CELL , ' MC-BITMAP-CELL ,
 ' ECM-CELL , ' MC-TEXT-CELL , ' BITMAP-CELL , ' MC-BITMAP-CELL ,
\ Hires text without sprites, the most common line. No foreground mask is made: only sprites use it.
\ The colors in COLORS are 0-15 (FETCH-MATRIX). bg ^ ((fg ^ bg) & mask) is the MIX of HIRES.
CREATE COLOR-CELLS :NONAME 16 0 DO I COLOR8 , LOOP ; EXECUTE
VARIABLE BG-CELL
: TEXT-LINE ( dest -- )
 BG0 COLOR8 BG-CELL !
 40 0 DO
  MATRIX I + C@ 8 * GLYPHS @ + C@ CELLS EXPAND + @
  COLORS I + C@ CELLS COLOR-CELLS + @ BG-CELL @ XOR AND BG-CELL @ XOR OVER ! CELL+
 LOOP DROP ;
\ Multicolor text, with the foreground mask, so also for lines with sprites. A cell whose color has
\ bit 3 clear is hires. The pixel pairs 00 01 10 11 take c0 c1 c2 c3; with L and H the masks of the
\ low and high bits, c0 ^ (L & (c0 ^ c1)) ^ (H & (c0 ^ c2)) ^ (L & H & (c0 ^ c1 ^ c2 ^ c3)) is MIX4.
\ An empty glyph is all background; DRAW-LINE has cleared its mask.
VARIABLE MC-X0 VARIABLE MC-X1 VARIABLE MC-X2 VARIABLE MC-X3 \ c0, c0^c1, c0^c2, c0^c1^c2
: MC-COLORS ( -- )
 0 BGC MC-X0 ! 1 BGC MC-X0 @ XOR MC-X1 ! 2 BGC DUP MC-X0 @ XOR MC-X2 ! MC-X1 @ XOR MC-X3 ! ;
: MC-CELL ( color glyph-cells -- cell )
 SWAP 7 AND CELLS COLOR-CELLS + @ MC-X3 @ XOR SWAP
 DUP MC-LOW + @ SWAP MC-HIGH + @ ( c low high )
 2DUP MC-X2 @ AND SWAP MC-X1 @ AND XOR >R AND AND R> XOR MC-X0 @ XOR ;
: MC-LINE ( dest -- )
 MC-COLORS
 40 0 DO
  MATRIX I + C@ 8 * GLYPHS @ + C@ ?DUP IF
   CELLS COLORS I + C@ DUP 8 AND IF
    OVER MC-HIGH + @ FOREGROUND I CELLS + 32 + ! SWAP MC-CELL
   ELSE
    CELLS COLOR-CELLS + @ MC-X0 @ XOR SWAP EXPAND + @ DUP FOREGROUND I CELLS + 32 + ! AND MC-X0 @ XOR
   THEN
  ELSE MC-X0 @ THEN OVER ! CELL+
 LOOP DROP ;
: DRAW-GRAPHICS ( dest -- )
 CHARSET-HOST RC @ + GLYPHS ! MODE SPRITE-SHOW @ OR 0= IF TEXT-LINE EXIT THEN
 MODE 1 = IF MC-LINE EXIT THEN
 { dest } MODE DUP 4 AND 0<> OVER 4 > AND BLACK? !
 CELLS MODE-CELLS + @ { xt }
 40 0 DO I xt EXECUTE I dest STORE LOOP ;
\ Idle state: the byte at $3FFF of the bank ($39FF with ECM), black on the background color.
: DRAW-IDLE ( dest -- )
 { dest } VIC-BANK $11 VREG $40 AND IF $39FF ELSE $3FFF THEN VIC-BYTE CELLS EXPAND + @ { mask }
 40 0 DO mask FOREGROUND 32 + I 8 * + ! 0 BG0 COLOR8 mask MIX dest I 8 * + ! LOOP ;
\ ---- Sprites, drawn over the graphics from sprite 7 to sprite 0 (sprite 0 in front). A sprite
\ with its priority bit ($D01B) is not drawn where the graphics are foreground.
\ PAL X positions from 504 ($1F8) are left of 0.
VARIABLE SP-LINE VARIABLE SP-BEHIND VARIABLE SP-WIDTH VARIABLE SP-MASK
CREATE OCCUPIED WIDTH ALLOT OCCUPIED WIDTH ERASE \ the sprites with a pixel at each X of this line
CREATE SCRATCH WIDTH ALLOT \ lines outside the picture are drawn here (for the collisions)
: SPRITE-X ( n -- x )
 DUP 2* VREG SWAP $10 VREG SWAP RSHIFT 1 AND 8 LSHIFT OR
 DUP 504 >= CYCLES/LINE 63 = AND IF 504 - THEN ;
: PLOT { color x -- } \ SP-WIDTH pixels from picture x
 SP-WIDTH @ 0 DO
  x I + DUP 0 WIDTH WITHIN IF
   DUP OCCUPIED + DUP C@ SP-MASK @ OR SWAP C!
   SP-BEHIND @ IF DUP FOREGROUND + C@ IF DROP ELSE SP-LINE @ + color SWAP C! THEN
   ELSE SP-LINE @ + color SWAP C! THEN
  ELSE DROP THEN
 LOOP ;
: DRAW-SPRITE ( n -- )
 DUP SPRITE-BIT DUP SP-MASK ! $1B VREG AND SP-BEHIND !
 DUP SPRITE-BIT $1D VREG AND IF 2 ELSE 1 THEN { n step }
 n SPRITE-X 8 + { x } SPRITE-DATA n CELLS + @ { data }
 n SPRITE-BIT $1C VREG AND IF
  step 2* SP-WIDTH !
  12 0 DO data 22 I 2* - RSHIFT 3 AND ?DUP IF
   CASE 1 OF $25 ENDOF 2 OF $27 n + ENDOF 3 OF $26 ENDOF ENDCASE VREG 15 AND
   x I step 2* * + PLOT THEN LOOP
 ELSE
  step SP-WIDTH ! $27 n + VREG 15 AND { color }
  24 0 DO data 23 I - RSHIFT 1 AND IF color x I step * + PLOT THEN LOOP
 THEN ;
\ Collisions: sprites sharing a pixel ($D01E), sprites on foreground graphics ($D01F). The first
\ bits after a read raise the interrupt bits 2 and 1.
\ Eight pixels are looked at in one cell first: most of a line has no sprite.
1 CELLS 8 <> WIDTH 8 MOD 0<> OR [IF] .( COLLIDE needs cells of 8 bytes and a WIDTH of whole cells ) CR ABORT [THEN]
: COLLIDE ( -- )
 { | ss sb } WIDTH 0 DO OCCUPIED I + @ IF
  I 8 + I DO OCCUPIED I + C@ ?DUP IF
   DUP DUP 1- AND IF DUP ss OR TO ss THEN
   FOREGROUND I + C@ IF sb OR TO sb ELSE DROP THEN THEN LOOP
 THEN 8 +LOOP
 OCCUPIED WIDTH ERASE
 ss IF SS-COLLISION @ 0= IF 4 CYCLES @ VIC-FLAG THEN ss SS-COLLISION @ OR SS-COLLISION ! THEN
 sb IF SB-COLLISION @ 0= IF 2 CYCLES @ VIC-FLAG THEN sb SB-COLLISION @ OR SB-COLLISION ! THEN ;
: DRAW-SPRITES ( line-address -- )
 SP-LINE ! SPRITE-SHOW @ 0= IF EXIT THEN
 0 7 DO SPRITE-SHOW @ I SPRITE-BIT AND IF I DRAW-SPRITE THEN -1 +LOOP COLLIDE ;

\ ---- The line
: TOP-LINE ( -- line ) $11 VREG 8 AND IF 51 ELSE 55 THEN ;
: BOTTOM-LINE ( -- line ) $11 VREG 8 AND IF 251 ELSE 247 THEN ;
: VBORDER-UPDATE ( -- )
 RASTER @ BOTTOM-LINE = IF TRUE VBORDER ! THEN
 RASTER @ TOP-LINE = $11 VREG 16 AND 0<> AND IF FALSE VBORDER ! THEN ;
: DRAW-LINE ( -- )
 VBORDER-UPDATE
 RASTER @ FIRST-LINE - DUP 0 HEIGHT WITHIN IF WIDTH * PICTURE + ELSE DROP SCRATCH THEN { line }
 VBORDER @ IF \ sprites are hidden by the border but collide
  SPRITE-SHOW @ IF FOREGROUND WIDTH 16 + ERASE line DRAW-SPRITES THEN
  line WIDTH BORDER-COLOR FILL EXIT THEN
 FOREGROUND WIDTH 16 + ERASE
 line 32 + 328 BG0 FILL
 line 32 + $16 VREG 7 AND + \ X scroll moves the graphics right
 DISPLAY? @ IF DRAW-GRAPHICS ELSE DRAW-IDLE THEN
 $16 VREG 7 AND ?DUP IF \ the foreground mask moves with the graphics
  FOREGROUND 32 + DUP ROT + 320 MOVE FOREGROUND 32 + $16 VREG 7 AND ERASE THEN
 line DRAW-SPRITES
 $16 VREG 8 AND IF line 32 BORDER-COLOR FILL line 352 + 32 BORDER-COLOR FILL
 ELSE line 39 BORDER-COLOR FILL line 343 + 41 BORDER-COLOR FILL THEN ;
' DRAW-LINE IS RENDER-LINE
: VIDEO-RESET ( -- ) PICTURE WIDTH MAX-HEIGHT * ERASE TRUE VBORDER ! ;
