# bash install.sh Miner ... : copies built models from Out/ into the game
for n in "$@"; do D="/d/HorrorShooter/Horror/My project/Assets/_Project/Art/Monsters/Mutant$n"; cp Out/$n/Mutant$n.fbx "$D/" && cp Out/$n/Textures/*.png "$D/Textures/" && echo "$n copied"; done
