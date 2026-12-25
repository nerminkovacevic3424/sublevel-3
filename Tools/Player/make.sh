# bash make.sh Arms|Body
B=/d/HorrorShooter/Tools/Blender/blender-5.2.6-windows-x64/blender.exe; H=D:/HorrorShooter/Tools/Player
for n in "$@"; do $B -b --factory-startup --python-exit-code 1 -P $H/skin.py -- $n $H/In/$n.glb $H/Out/$n.glb > $H/Out/$n.log 2>&1; grep -E "^SKIN|Error|line [0-9]" $H/Out/$n.log | grep -v HIPEW | tail -4; done
