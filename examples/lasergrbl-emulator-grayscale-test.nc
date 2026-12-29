; EMULATOR ONLY: this file uses nonzero laser power (S values).
; Do not send it to a real laser/controller.
G21
G90
G94
M5
G0 X5 Y5
M3 S250
G1 X45 Y5 F600
M5
G0 X5 Y25
M3 S500
G1 X45 Y25 F600
M5
G0 X5 Y45
M3 S1000
G1 X45 Y45 F600
M5
