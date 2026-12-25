# bash make.sh Cop Soldier ...   two at a time: models + pictures into Out/
H=D:/HorrorShooter/Tools/Mutants; B=/d/HorrorShooter/Tools/Blender/blender-5.2.6-windows-x64/blender.exe; S='C:/Users/User/AppData/Local/Temp/claude/s/096607224938/scratchpad'
one(){ mkdir -p $H/Out/$1; $B -b --factory-startup --python-exit-code 1 -P $H/mutate.py -- $1 $H/Out/$1 > $H/Out/$1/log.txt 2>&1; grep -E '^MUT|Error|line [0-9]+, in' $H/Out/$1/log.txt | tail -12; bash $S/bl/look.sh $H/Out/$1/Mutant$1.blend $1 | grep -E 'BOUNDS|Error'; }
while [ $# -gt 0 ]; do one $1 & [ -n "$2" ] && one $2 & wait; shift; shift; done
