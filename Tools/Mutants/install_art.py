"""python install_art.py : puts the finished paintings from Art/ into the game."""
from PIL import Image
A = 'D:/HorrorShooter/Tools/Mutants/Art/'; P = 'D:/HorrorShooter/Horror/My project/Assets/_Project/'
def put(src, dst): Image.open(A + src).convert('RGB').save(P + dst, quality=95, subsampling=0)
for n in ('Miner', 'Soldier', 'Crawler', 'Howler', 'Forest', 'Core'): put(n + '_1920.png', 'Resources/Loading/Load_%s.jpg' % n)
put('Menu_2560.png', 'Textures/UI/Menu_Lit.jpg'); put('MenuDark_2560.png', 'Textures/UI/Menu_Dark.jpg')
