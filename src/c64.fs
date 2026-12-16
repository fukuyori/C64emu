\ Sigma C64. Load from the project root: INCLUDE src/c64.fs puts the words into the vocabulary C64.
REQUIRE-EXTENSION
BASE @ DECIMAL
VOCABULARY C64
ALSO EXTENSION ALSO C64 DEFINITIONS
INCLUDE src/cpu/bus.fs
INCLUDE src/files.fs
INCLUDE src/memory.fs
INCLUDE src/cpu/cpu.fs
INCLUDE src/irq.fs
INCLUDE src/cia.fs
INCLUDE src/input.fs
INCLUDE src/sid/sid.fs
INCLUDE src/vic.fs
INCLUDE src/video.fs
INCLUDE src/machine.fs
INCLUDE src/text.fs
INCLUDE src/media.fs
PREVIOUS PREVIOUS DEFINITIONS
BASE !
