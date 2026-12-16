\ Small bounded binary file helpers; every error closes the descriptor.
-4701 CONSTANT BAD-FILE     \ wrong size or structure, or a bad option
-4702 CONSTANT UNSUPPORTED  \ a ROM that is not the supported one
-4703 CONSTANT NO-PROGRAM   \ no program in an image (cartridges are not supported)
: READ-BYTES { a n f -- } a n f READ-FILE THROW n <> IF BAD-FILE THROW THEN ;
: READ-CONTENTS { f limit | lo hi bytes -- bytes n }
 f FILE-SIZE THROW TO hi TO lo
 hi lo 1 < OR lo limit > OR IF BAD-FILE THROW THEN
 lo ALLOCATE THROW TO bytes
 bytes lo f ['] READ-BYTES CATCH DUP IF >R 2DROP DROP bytes FREE DROP R> THROW THEN DROP
 bytes lo ;
\ The whole file, at most limit bytes, in memory from ALLOCATE.
: SLURP { name size limit | f code bytes n -- bytes n }
 name size R/O BIN OPEN-FILE THROW TO f
 f limit ['] READ-CONTENTS CATCH TO code
 code IF 2DROP ELSE TO n TO bytes THEN
 f CLOSE-FILE code IF DROP code THROW ELSE THROW THEN bytes n ;
