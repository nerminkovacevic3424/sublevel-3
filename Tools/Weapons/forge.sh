# bash forge.sh Name...   two at a time; pictures go to Out/Pictures
B=/d/HorrorShooter/Tools/Blender/blender-5.2.6-windows-x64/blender.exe; H=D:/HorrorShooter/Tools/Weapons; mkdir -p $H/Out/Pictures
one(){ $B -b --factory-startup --python-exit-code 1 -P $H/forge.py -- $1 $H/Out/Pictures > $H/Out/$1.log 2>&1; grep -E '^FORGE.*(pieces|saved|picture)|Error|line [0-9]+, in' $H/Out/$1.log | grep -v HIPEW | tail -7; }
while [ $# -gt 0 ]; do one $1 & [ -n "$2" ] && one $2 & wait; shift; shift; done
