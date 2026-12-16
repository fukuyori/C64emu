\ SID samples of each frame to one 48 kHz mono PCM stream. Loaded by player.fs.
\ The SID is run every frame, also when muted or headless, so that its state (OSC3, ENV3) is right.
\ Pacing follows the emulated clock; the stream is kept near 100 ms by repeating or leaving out
\ one sample a frame (as in the Sigma Apple IIe player).
CREATE SAMPLES 4096 2* ALLOT VARIABLE SAMPLES#
CREATE SILENCE 4800 2* ALLOT SILENCE 4800 2* ERASE
VARIABLE SOUND-HANDLE VARIABLE PCM-GAPS VARIABLE PCM-LOST
: SOUND-FILL ( -- ) SILENCE 4800 SOUND-HANDLE @ PCM-WRITE THROW DROP ;
: SOUND-OPEN ( -- ) MUTED @ HEADLESS @ OR IF EXIT THEN
 48000 1 16384 PCM-OPEN THROW SOUND-HANDLE ! SOUND-FILL ;
: SOUND-CLOSE ( -- ) SOUND-HANDLE @ ?DUP IF PCM-CLOSE DROP 0 SOUND-HANDLE ! THEN ;
: SOUND-FRAME { | queued count -- }
 SAMPLES CYCLES @ SID-RENDER-TO DUP SAMPLES# ! TO count
 SOUND-HANDLE @ 0= IF EXIT THEN
 SOUND-HANDLE @ PCM-QUEUED THROW TO queued
 queued 0= IF 1 PCM-GAPS +! SOUND-FILL THEN
 count IF
  queued 4000 < count 4095 < AND IF SAMPLES count 1- 2* + W@ SAMPLES count 2* + W! count 1+ TO count THEN
  queued 5600 > IF count 1- TO count THEN
 THEN
 queued 9600 > IF count PCM-LOST +! EXIT THEN
 SAMPLES count SOUND-HANDLE @ PCM-WRITE THROW count SWAP - PCM-LOST +! ;
: SOUND-TOGGLE ( -- )
 SOUND-CLOSE MUTED @ 0= MUTED ! SOUND-OPEN ." Sound " MUTED @ IF ." off" ELSE ." on" THEN CR ;
' SOUND-OPEN IS AUDIO-OPEN ' SOUND-FRAME IS AUDIO-FRAME ' SOUND-CLOSE IS AUDIO-CLOSE
