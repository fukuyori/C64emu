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

\ ---- Standard character mode
: DRAW-TEXT ( dest -- )
 { dest | glyphs bg -- } CHARSET-HOST RC @ + TO glyphs BG0 COLOR8 TO bg
 40 0 DO
  glyphs MATRIX I + C@ 8 * + C@ CELLS EXPAND + @ ( mask )
  DUP FOREGROUND 32 + I 8 * + !
  COLORS I + C@ COLOR8 bg ROT MIX dest I 8 * + !
 LOOP ;
\ Idle state: the byte at $3FFF of the bank, black on the background color.
: DRAW-IDLE ( dest -- )
 { dest } VIC-BANK $3FFF VIC-BYTE CELLS EXPAND + @ { mask }
 40 0 DO mask FOREGROUND 32 + I 8 * + ! 0 BG0 COLOR8 mask MIX dest I 8 * + ! LOOP ;
DEFER DRAW-SPRITES ( line-address -- ) ' DROP IS DRAW-SPRITES

\ ---- The line
: TOP-LINE ( -- line ) $11 VREG 8 AND IF 51 ELSE 55 THEN ;
: BOTTOM-LINE ( -- line ) $11 VREG 8 AND IF 251 ELSE 247 THEN ;
: VBORDER-UPDATE ( -- )
 RASTER @ BOTTOM-LINE = IF TRUE VBORDER ! THEN
 RASTER @ TOP-LINE = $11 VREG 16 AND 0<> AND IF FALSE VBORDER ! THEN ;
: DRAW-LINE ( -- )
 VBORDER-UPDATE
 RASTER @ FIRST-LINE - DUP 0 HEIGHT WITHIN 0= IF DROP EXIT THEN
 WIDTH * PICTURE + { line }
 VBORDER @ IF line WIDTH BORDER-COLOR FILL EXIT THEN
 FOREGROUND WIDTH 16 + ERASE
 line 32 + 328 BG0 FILL
 line 32 + $16 VREG 7 AND + \ X scroll moves the graphics right
 DISPLAY? @ IF DRAW-TEXT ELSE DRAW-IDLE THEN
 $16 VREG 7 AND ?DUP IF \ the foreground mask moves with the graphics
  FOREGROUND 32 + DUP ROT + 320 MOVE FOREGROUND 32 + $16 VREG 7 AND ERASE THEN
 line DRAW-SPRITES
 $16 VREG 8 AND IF line 32 BORDER-COLOR FILL line 352 + 32 BORDER-COLOR FILL
 ELSE line 39 BORDER-COLOR FILL line 343 + 41 BORDER-COLOR FILL THEN ;
' DRAW-LINE IS RENDER-LINE
: VIDEO-RESET ( -- ) PICTURE WIDTH MAX-HEIGHT * ERASE TRUE VBORDER ! ;
