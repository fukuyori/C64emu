\ Save the picture after booting: sigma tools/snapshot.fs  (writes build/snapshot.png)
INCLUDE src/c64.fs
REQUIRE-GRAPHICS ALSO GRAPHICS ALSO C64
S" roms/c-64-kernal.rom" LOAD-KERNAL S" roms/c-64-basic.rom" LOAD-BASIC S" roms/c-64-chargen.rom" LOAD-CHARGEN
VARIABLE SNAP-FRAMES 120 SNAP-FRAMES !
: SNAP ( -- )
 POWER UTIME DROP SNAP-FRAMES @ 0 DO FRAME LOOP UTIME DROP SWAP - ." us/frame " SNAP-FRAMES @ / . CR
 WIDTH HEIGHT GFX-INIT PICTURE WIDTH HEIGHT PALETTE 0 0 -1 GFX-INDEXED
 S" build" 511 MKDIR-PARENTS DROP S" build/snapshot.png" GFX-SAVE-PNG ;