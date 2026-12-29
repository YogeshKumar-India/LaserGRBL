; EMULATOR EXAMPLE ONLY - NOT A MACHINE-READY CUTTING RECIPE.
; Uses one constant S value for the entire outline to demonstrate a cut path.
; S and F must be tuned for the actual laser, material, thickness, and air assist.
; Do not run this sample on a real laser/controller.
G21
G90
G17
G94
M5
G0 X5 Y25
M3 S500
G2 X45 Y25 I20 J0 F300
G2 X5 Y25 I-20 J0
M5
G0 X0 Y0
