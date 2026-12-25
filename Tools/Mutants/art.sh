# bash art.sh width samples Scene...   (three at a time)
B=/d/HorrorShooter/Tools/Blender/blender-5.2.6-windows-x64/blender.exe; H=D:/HorrorShooter/Tools/Mutants; w=$1; s=$2; shift 2
one(){ $B -b --factory-startup --python-exit-code 1 -P $H/art.py -- $1 $H/Art/$1_$w.png $w $s 2>&1 | grep -E '^ART|Error|line [0-9]+, in' | grep -v HIPEW | cut -c1-300; }
while [ $# -gt 0 ]; do for i in 1 2 3; do [ -n "$1" ] && { one $1 & shift; }; done; wait; done
