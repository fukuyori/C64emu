\ Windowed / headless C64 player. Also usable as a library with INCLUDE.
[UNDEFINED] C64 [IF] INCLUDE src/c64.fs [THEN]
REQUIRE-GRAPHICS REQUIRE-AUDIO REQUIRE-EXTENSION
ALSO GRAPHICS ALSO AUDIO ALSO EXTENSION ALSO C64 DEFINITIONS
BASE @ DECIMAL
: PATH: ( "name" -- ) CREATE 0 , 4096 ALLOT ;
: PATH! { a n p -- } n 4095 > n 0= OR IF BAD-FILE THROW THEN n p ! a p CELL+ n MOVE ;
: PATH@ ( p -- a n ) DUP CELL+ SWAP @ ;
: PATH-ARG ( p -- ) NEXT-ARG ROT PATH! ;
PATH: ROM-DIR PATH: KERNAL-PATH PATH: BASIC-PATH PATH: CHARGEN-PATH PATH: PRG-PATH
PATH: WORK-PATH \ for building file names
PATH: TYPE-PATH PATH: TEXT-OUT-PATH PATH: PNG-PATH VARIABLE TYPE-PENDING
VARIABLE MUTED VARIABLE SHOW-KEYS VARIABLE HEADLESS VARIABLE LIMIT-FRAMES VARIABLE USE-NTSC VARIABLE HELP-ONLY
VARIABLE STOPPED VARIABLE EXIT-REQUEST VARIABLE RESET-REQUEST
VARIABLE HOST-READY VARIABLE CLOSE-COUNT VARIABLE START-US VARIABLE START-TICK VARIABLE LATE
2 VALUE SCALE
DEFER AUDIO-OPEN ( -- ) ' NOOP IS AUDIO-OPEN
DEFER AUDIO-FRAME ( -- ) ' NOOP IS AUDIO-FRAME
DEFER AUDIO-CLOSE ( -- ) ' NOOP IS AUDIO-CLOSE
DEFER AFTER-BOOT ( -- ) ' NOOP IS AFTER-BOOT \ once BASIC is ready (PRG loading)
INCLUDE src/audio.fs
INCLUDE src/joystick.fs

: USAGE ( -- )
 ." Sigma C64 0.1.0 (PAL or NTSC C64, BASIC V2)" CR
 ." Usage: sigma play.fs [options]" CR
 ."   --roms DIR       folder with the ROMs (default: roms, else" CR
 ."                    %LOCALAPPDATA%\SigmaC64\roms)" CR
 ."   --kernal FILE    KERNAL 901227-03 (default: DIR/c-64-kernal.rom or DIR/kernal)" CR
 ."   --basic FILE     BASIC 901226-01 (default: DIR/c-64-basic.rom or DIR/basic)" CR
 ."   --chargen FILE   CHARGEN 901225-01 (default: DIR/c-64-chargen.rom or DIR/chargen)" CR
 ."   --pal / --ntsc   video standard (default PAL)" CR
 ."   --scale N        window size: N times 384 pixels wide (1-6, default 2)" CR
 ."   --headless       run without a window or real-time pacing; needs --frames" CR
 ."   --frames N       stop after N frames" CR
 ."   --png FILE       with --headless, save the picture as PNG at the end" CR
 ."   --mute           start without sound (F11 toggles)" CR
 ."   --port N         joystick port of the number pad and the first gamepad (1 or 2, default 2)" CR
 ."   --prg FILE       load a PRG once READY. shows; a BASIC program ($0801) is RUN." CR
 ."                    From a D64, T64 or RP9 the first program is taken (no disk drive)." CR
 ."   --type FILE      type a text file once READY. shows (Page Down types it again)" CR
 ."   --text-out FILE  where Delete saves the screen text (default: c64-screen.txt);" CR
 ."                    with --headless, the screen is saved there at the end" CR
 ."   --show-keys      print the scancodes of the keys held (to check the layout)" CR
 ."   --show-pads      print the gamepads and joystick ports when they change" CR
 ."   --help           show this help" CR
 ." Keys by position. Esc RUN/STOP, Tab CTRL, left Ctrl C=, Page Up RESTORE, Home CLR/HOME," CR
 ."   Backspace INST/DEL, F1-F8 as on the C64 (F2 = Shift+F1), arrows CRSR." CR
 ." Joystick: number pad (8 4 6 2, 0 or Enter fire) and gamepads; F9 swaps the ports." CR
 ." Page Down type the --type file, Delete save the screen text, F10 reset, F11 sound on/off, F12 quit." CR ;
: ARG-NUMBER ( a n -- n ) S>NUMBER? 0= IF BAD-FILE THROW THEN DROP DUP 1 < IF BAD-FILE THROW THEN ;
: PARSE-OPTION ( a n -- )
 2DUP S" --roms" COMPARE 0= IF 2DROP ROM-DIR PATH-ARG EXIT THEN
 2DUP S" --kernal" COMPARE 0= IF 2DROP KERNAL-PATH PATH-ARG EXIT THEN
 2DUP S" --basic" COMPARE 0= IF 2DROP BASIC-PATH PATH-ARG EXIT THEN
 2DUP S" --chargen" COMPARE 0= IF 2DROP CHARGEN-PATH PATH-ARG EXIT THEN
 2DUP S" --pal" COMPARE 0= IF 2DROP FALSE USE-NTSC ! EXIT THEN
 2DUP S" --ntsc" COMPARE 0= IF 2DROP TRUE USE-NTSC ! EXIT THEN
 2DUP S" --scale" COMPARE 0= IF 2DROP NEXT-ARG ARG-NUMBER DUP 6 > IF BAD-FILE THROW THEN TO SCALE EXIT THEN
 2DUP S" --frames" COMPARE 0= IF 2DROP NEXT-ARG ARG-NUMBER LIMIT-FRAMES ! EXIT THEN
 2DUP S" --headless" COMPARE 0= IF 2DROP TRUE HEADLESS ! EXIT THEN
 2DUP S" --port" COMPARE 0= IF 2DROP NEXT-ARG ARG-NUMBER DUP 2 > IF BAD-FILE THROW THEN JOY-PORT ! EXIT THEN
 2DUP S" --prg" COMPARE 0= IF 2DROP PRG-PATH PATH-ARG EXIT THEN
 2DUP S" --type" COMPARE 0= IF 2DROP TYPE-PATH PATH-ARG TRUE TYPE-PENDING ! EXIT THEN
 2DUP S" --text-out" COMPARE 0= IF 2DROP TEXT-OUT-PATH PATH-ARG EXIT THEN
 2DUP S" --png" COMPARE 0= IF 2DROP PNG-PATH PATH-ARG EXIT THEN
 2DUP S" --mute" COMPARE 0= IF 2DROP TRUE MUTED ! EXIT THEN
 2DUP S" --show-pads" COMPARE 0= IF 2DROP TRUE SHOW-PADS ! EXIT THEN
 2DUP S" --show-keys" COMPARE 0= IF 2DROP TRUE SHOW-KEYS ! EXIT THEN
 2DUP S" --help" COMPARE 0= IF 2DROP TRUE HELP-ONLY ! EXIT THEN
 ." Unknown option: " TYPE CR BAD-FILE THROW ;
: PARSE-ARGS ( -- ) BEGIN NEXT-ARG DUP WHILE PARSE-OPTION REPEAT 2DROP ;
: .HEX4 ( n -- ) BASE @ >R HEX 0 <# # # # # #> TYPE R> BASE ! ;
: ERROR-TEXT ( error -- )
 DUP BAD-FILE = IF ." Invalid option, or a file of the wrong size." ELSE
 DUP UNSUPPORTED = IF ." Unsupported ROM: KERNAL 901227-03, BASIC 901226-01 and CHARGEN 901225-01 are needed." ELSE
 DUP BAD-OPCODE = IF ." The CPU met an instruction that stops it at $" PC@ .HEX4
  ." ; programs that need a disk drive often end so." ELSE
 DUP NO-PROGRAM = IF ." No program in the image (cartridges are not supported)." ELSE
 DUP -514 = IF ." File not found." ELSE
 ." I/O or emulator error." THEN THEN THEN THEN THEN ."  code " . CR ;

\ ---- ROMs: an explicit file, else the first name that exists in the ROM folder.
: JOIN { da dn na nn -- a n } \ dir/name in WORK-PATH
 dn nn + 4000 > IF BAD-FILE THROW THEN
 da WORK-PATH CELL+ dn MOVE [CHAR] / WORK-PATH CELL+ dn + C!
 na WORK-PATH CELL+ dn 1+ + nn MOVE dn nn + 1+ WORK-PATH ! WORK-PATH PATH@ ;
: EXISTS? ( a n -- flag ) R/O BIN OPEN-FILE IF DROP FALSE ELSE CLOSE-FILE DROP TRUE THEN ;
: ROM-FILE { explicit name1 n1 name2 n2 -- a n }
 explicit @ IF explicit PATH@ EXIT THEN
 ROM-DIR PATH@ name1 n1 JOIN 2DUP EXISTS? IF EXIT THEN 2DROP
 ROM-DIR PATH@ name2 n2 JOIN ;
: HAS-KERNAL? ( dir n -- flag )
 2DUP S" c-64-kernal.rom" JOIN EXISTS? >R S" kernal" JOIN EXISTS? R> OR ;
\ Without --roms: roms in the current folder, else %LOCALAPPDATA%\SigmaC64\roms (the installed copy).
: DEFAULT-ROM-DIR ( -- )
 S" roms" HAS-KERNAL? IF S" roms" ROM-DIR PATH! EXIT THEN
 S" LOCALAPPDATA" GETENV DUP 0= IF 2DROP S" roms" ROM-DIR PATH! EXIT THEN
 S" SigmaC64/roms" JOIN ROM-DIR PATH! ;
: LOAD-ROMS ( -- )
 ROM-DIR @ 0= IF DEFAULT-ROM-DIR THEN
 KERNAL-PATH S" c-64-kernal.rom" S" kernal" ROM-FILE LOAD-KERNAL
 BASIC-PATH S" c-64-basic.rom" S" basic" ROM-FILE LOAD-BASIC
 CHARGEN-PATH S" c-64-chargen.rom" S" chargen" ROM-FILE LOAD-CHARGEN ;

\ ---- Window
: HOST-SHOW ( -- ) PICTURE WIDTH HEIGHT PALETTE 0 0 -1 GFX-INDEXED SHOW ;
: HOST-OPEN ( -- )
 DISPLAY-WINDOW SCREEN DRAW-TO WIDTH HEIGHT GFX-INIT WIDTH SCALE * HEIGHT SCALE * WINDOW-SIZE
 FIT-ASPECT WINDOW-FIT FALSE WINDOW-SMOOTH TRUE WINDOW-KEEP-OPEN
 TRUE HOST-READY ! HOST-SHOW WINDOW-CLOSES CLOSE-COUNT ! ;
: HOST-CLOSE ( -- ) HOST-READY @ IF FALSE WINDOW-KEEP-OPEN WINDOW-CLOSE FALSE HOST-READY ! THEN ;

\ ---- Input. KEYBOARD-READ (keyboard.fs) sets the C64 keyboard matrix from the keys held.
DEFER KEYBOARD-READ ( -- ) ' NOOP IS KEYBOARD-READ
INCLUDE src/keyboard.fs
:NONAME ( -- ) KEYS-READ JOYSTICKS-READ ; IS KEYBOARD-READ
DEFER CONTROL-KEY ( key -- ) ' DROP IS CONTROL-KEY \ other function keys
: REPORT-ERROR ( xt -- ) CATCH ?DUP IF ERROR-TEXT THEN ;
: TYPE-AGAIN ( -- )
 TYPE-PATH @ 0= IF ." No --type file." CR EXIT THEN
 TYPE-PATH PATH@ ['] TYPE-FILE REPORT-ERROR ;
: SAVE-SCREEN ( -- )
 TEXT-OUT-PATH @ 0= IF S" c64-screen.txt" TEXT-OUT-PATH PATH! THEN
 TEXT-OUT-PATH PATH@ ['] SAVE-SCREEN-TEXT REPORT-ERROR
 ." Screen text saved: " TEXT-OUT-PATH PATH@ TYPE CR ;
: INPUT-KEY ( key -- )
 CASE
  K-NEXT OF TYPE-AGAIN ENDOF
  K-DELETE OF SAVE-SCREEN ENDOF
  K-F9 OF SWAP-PORTS ENDOF
  K-F10 OF TRUE RESET-REQUEST ! ENDOF
  K-F11 OF SOUND-TOGGLE ENDOF
  K-F12 OF TRUE EXIT-REQUEST ! ENDOF
  DUP CONTROL-KEY
 ENDCASE ;
: POLL-INPUT ( -- )
 BEGIN INKEY DUP -1 <> WHILE INPUT-KEY REPEAT DROP
 WINDOW-CLOSES CLOSE-COUNT @ <> IF TRUE EXIT-REQUEST ! THEN
 KEYBOARD-READ ;
: REQUESTS ( -- )
 RESET-REQUEST @ IF RESET-C64 TYPING-STOP FALSE RESET-REQUEST ! THEN
 EXIT-REQUEST @ IF TRUE STOPPED ! THEN ;

\ ---- Time: the emulated clock against the host clock. A delay of more than 0.1 s is not made up.
: REBASE ( -- ) UTIME DROP START-US ! CYCLES @ START-TICK ! ;
: PACE { | due now -- }
 CYCLES @ START-TICK @ - 1000000 CPU-HZ */ START-US @ + TO due
 BEGIN UTIME DROP DUP TO now due - -1000 < WHILE 1 MS REPEAT
 now due - 100000 > IF 1 LATE +! REBASE THEN ;


: PRG-START-UP ( -- ) \ the --prg file, once READY. shows
 PRG-PATH @ 0= IF EXIT THEN S" READY." SCREEN-HAS? 0= IF EXIT THEN
 PRG-PATH PATH@ LOAD-MEDIA 0 PRG-PATH !
 ." Loaded " MEDIA-NAME C@ $A0 <> IF [CHAR] " EMIT .MEDIA-NAME [CHAR] " EMIT SPACE THEN ." $" PRG-START @ .HEX4 ." -$" PRG-END @ 1- .HEX4
 PRG-START @ BASIC-START = IF ."  and RUN" CR
  S\" RUN\r" DUP ALLOCATE THROW SWAP 2DUP 2>R MOVE 2R> TYPE-TEXT
 ELSE ." ; start it with SYS" CR THEN ;
' PRG-START-UP IS AFTER-BOOT
: SAVE-PICTURE ( -- )
 WIDTH HEIGHT GFX-INIT PICTURE WIDTH HEIGHT PALETTE 0 0 -1 GFX-INDEXED
 PNG-PATH PATH@ GFX-SAVE-PNG ." Picture saved: " PNG-PATH PATH@ TYPE CR ;
: TYPE-START ( -- ) \ the --type file, once READY. shows
 TYPE-PENDING @ 0= IF EXIT THEN S" READY." SCREEN-HAS? 0= IF EXIT THEN
 FALSE TYPE-PENDING ! TYPE-AGAIN ;
: CONFIGURE ( -- )
 HEADLESS @ LIMIT-FRAMES @ 0= AND IF USAGE BAD-FILE THROW THEN
 LOAD-ROMS USE-NTSC @ IF NTSC-MACHINE ELSE PAL-MACHINE THEN POWER ;
: PLAY-LOOP ( -- )
 HEADLESS @ 0= IF HOST-OPEN AUDIO-OPEN THEN REBASE
 BEGIN STOPPED @ 0= WHILE
  HEADLESS @ 0= IF POLL-INPUT REQUESTS THEN
  STOPPED @ 0= IF FRAME AUDIO-FRAME AFTER-BOOT TYPE-START TYPE-FEED
   HEADLESS @ 0= IF HOST-SHOW PACE THEN
   LIMIT-FRAMES @ IF FRAMES @ LIMIT-FRAMES @ >= IF TRUE STOPPED ! THEN THEN
  THEN
 REPEAT ;
: CLEANUP ( -- ) AUDIO-CLOSE HOST-CLOSE ;
: PLAYER ( -- )
 CONFIGURE ['] PLAY-LOOP CATCH >R ['] CLEANUP CATCH
 R> DUP IF NIP ELSE DROP THEN THROW
 HEADLESS @ TEXT-OUT-PATH @ AND IF SAVE-SCREEN THEN
 HEADLESS @ PNG-PATH @ AND IF SAVE-PICTURE THEN
 ." Frames: " FRAMES @ . ." CPU cycles: " CYCLES @ . ." late: " LATE @ .
 ." audio gaps/lost: " PCM-GAPS @ . PCM-LOST @ . CR ;
: MAIN ( -- ) PARSE-ARGS HELP-ONLY @ IF USAGE EXIT THEN PLAYER ;
: START ( -- ) ['] MAIN CATCH ?DUP IF DUP ERROR-TEXT THROW THEN ;
BASE !
PREVIOUS PREVIOUS PREVIOUS PREVIOUS DEFINITIONS
