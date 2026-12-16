\ The first program of a D64 and of a T64 (images made here). sigma tests/media.fs
INCLUDE tests/check.fs
ALSO C64
\ ---- D64: a SEQ file first, then the program "GAME": load address $0801 and 300 bytes of data
\ (0, 1, 2, ...), in track 17 sector 0 (254 bytes) and track 17 sector 10 (48 bytes).
174848 CONSTANT D64-SIZE
CREATE IMG D64-SIZE ALLOT IMG D64-SIZE ERASE
: AT ( t s -- addr ) IMG D64-SIZE 2SWAP SECTOR ;
: B! ( byte addr -- ) C! ;
18 1 AT CONSTANT dir
0 dir B! $FF dir 1+ B!                                   \ the last directory sector
$81 dir 2 + B! S" README" dir 5 + SWAP MOVE              \ entry 0: SEQ
dir 32 + CONSTANT e $82 e 2 + B! 17 e 3 + B! 0 e 4 + B!       \ entry 1: PRG at 17/0
e 5 + 16 $A0 FILL S" GAME" e 5 + SWAP MOVE
CREATE DATA 302 ALLOT $01 DATA C! $08 DATA 1+ C! :NONAME 300 0 DO I 255 AND DATA 2 + I + C! LOOP ; EXECUTE
17 0 AT CONSTANT s1 17 s1 B! 10 s1 1+ B! DATA s1 2 + 254 MOVE
17 10 AT CONSTANT s2 0 s2 B! 49 s2 1+ B! DATA 254 + s2 2 + 48 MOVE
IMG D64-SIZE D64>PRG CONSTANT D64-N CONSTANT D64-OUT
T{ D64-N -> 302 }T
T{ D64-OUT 302 DATA 302 COMPARE -> 0 }T
T{ MEDIA-NAME 4 S" GAME" COMPARE MEDIA-NAME 4 + C@ -> 0 $A0 }T
T{ D64-SIZE D64? 1000 D64? -> TRUE FALSE }T
\ A broken chain (track 50) is refused.
50 s1 B!
T{ IMG D64-SIZE ['] D64>PRG CATCH NIP NIP -> BAD-FILE }T
\ ---- T64: one entry, start $C000, a wrong end address ($C3C6), 5 bytes of data at offset 96.
CREATE TAPE 101 ALLOT TAPE 101 ERASE
S" C64 tape image file" TAPE SWAP MOVE 1 TAPE $22 + C! 1 TAPE $24 + C!
1 TAPE 64 + C! $82 TAPE 65 + C! $00 TAPE 66 + C! $C0 TAPE 67 + C! $C6 TAPE 68 + C! $C3 TAPE 69 + C!
96 TAPE 72 + C! TAPE 80 + 16 $20 FILL S" TAPEGAME" TAPE 80 + SWAP MOVE
:NONAME 5 0 DO I 10 + TAPE 96 + I + C! LOOP ; EXECUTE
TAPE 101 T64>PRG CONSTANT T64-N CONSTANT T64-OUT
T{ T64-N T64-OUT C@ T64-OUT 1+ C@ T64-OUT 2 + C@ T64-OUT 6 + C@ -> 7 $00 $C0 10 14 }T
T{ TAPE 101 T64? -> TRUE }T
\ ---- By extension.
T{ IMG 10 S" x.CRT" ['] IMAGE>PRG CATCH NIP NIP NIP NIP -> UNSUPPORTED }T
T{ TAPE 101 S" Game.T64" IMAGE>PRG NIP -> 7 }T
PREVIOUS
CHECK-DONE
