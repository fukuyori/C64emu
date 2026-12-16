\ Interrupt lines. IRQ is the wired OR of the VIC and CIA1; NMI is the wired OR of CIA2 and RESTORE,
\ and the CPU sees only its falling edge (here: a source set while no other source holds the line).
1 CONSTANT VIC-LINE 2 CONSTANT CIA1-LINE
1 CONSTANT CIA2-LINE 2 CONSTANT RESTORE-LINE
VARIABLE IRQ-SOURCES VARIABLE NMI-SOURCES
: SET-BITS ( flag bit mask -- mask' ) ROT IF OR ELSE SWAP INVERT AND THEN ;
: IRQ-SOURCE ( flag bit cycle -- )
 >R IRQ-SOURCES @ SET-BITS DUP IRQ-SOURCES ! R> SWAP IF IRQ-SET ELSE IRQ-CLEAR THEN ;
: NMI-SOURCE ( flag bit cycle -- )
 >R NMI-SOURCES @ DUP >R SET-BITS DUP NMI-SOURCES ! R> 0= AND IF R> NMI-SET ELSE R> DROP THEN ;
: IRQ-RESET ( -- ) 0 IRQ-SOURCES ! 0 NMI-SOURCES ! ;
