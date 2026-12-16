10 print chr$(147):v=53248:input "screen 1-5";s
20 for i=0 to 62:poke 832+i,0:next
30 for i=0 to 2:poke 832+i,255:poke 892+i,255:next
40 for i=3 to 57 step 3:poke 832+i,192:poke 834+i,3:next
50 for i=0 to 2:poke 2040+i,13:next
60 on s goto 100,200,300,400,500
100 print chr$(147);"sprites: hires, multicolor, expanded"
110 print:print "  abcdefghijklmnopqrstuvwxyz"
120 poke v+39,1:poke v+40,7:poke v+41,13:poke v+37,2:poke v+38,5
130 poke v+28,2:poke v+23,4:poke v+29,4:poke v+21,7
140 poke v+2,120:poke v+3,70:poke v+4,180:poke v+5,90:poke v+1,60
150 for x=24 to 200 step 2:poke v,x:c=peek(v+30):poke 53280,c and 15:next
160 goto 150
200 print chr$(147);"multicolor text":poke v+34,2:poke v+35,5
210 poke v+22,peek(v+22) or 16
220 for c=0 to 15:poke 646,c:print "color";c;"abcdefg ";chr$(18);"rvs":next
230 goto 230
300 poke v+33,6:poke v+34,2:poke v+35,5:poke v+36,0
310 poke v+17,peek(v+17) or 64
320 for i=0 to 255:poke 1104+i,i:poke 55376+i,1:next
330 goto 330
400 gosub 900:goto 430
410 for i=55296 to 56295:poke i,5:next
420 poke v+22,peek(v+22) or 16
430 for i=8192 to 10751:poke i,i and 255:next
440 goto 440
500 gosub 900:goto 410
900 poke v+24,peek(v+24) or 8:poke v+17,peek(v+17) or 32
910 for i=1024 to 2023:poke i,22:next:return
