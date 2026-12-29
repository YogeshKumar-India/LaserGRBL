; LaserGRBL preview sample - laser output stays off (S0 / M5).
; Load this file to preview the square and crosshair.
; In LaserGRBL, enable "Show laser off movements" if the preview looks empty.
; Do not run this file on a machine; it is intended for preview only.

G21         ; millimeters
G90         ; absolute positioning
M5          ; laser off
G0 X0 Y0

; 40 mm square
G0 X5 Y5
M3 S0
G1 X45 Y5 F600
G1 X45 Y45
G1 X5 Y45
G1 X5 Y5
M5

; Crosshair
G0 X25 Y5
M3 S0
G1 X25 Y45
M5
G0 X5 Y25
M3 S0
G1 X45 Y25
M5

G0 X0 Y0
