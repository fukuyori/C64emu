10 rem joystick test: 1 up, 2 down, 4 left, 8 right, 16 fire (0 = nothing)
20 a=31-(peek(56320)and31):b=31-(peek(56321)and31)
30 print chr$(19);"port 2:";a;"  port 1:";b;"   "
40 goto 20
