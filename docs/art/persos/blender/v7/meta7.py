"""meta7.py <nom> <derniere image> ... : cree le .meta Unity d'un nouveau clip d'apres celui de dague-a (memes reglages), GUID neuf. Ne touche jamais un .meta existant."""
import sys, os, uuid, re
D = os.path.join(os.path.dirname(os.path.abspath(__file__)), *['..'] * 5, 'game/Assets/_Project/Art/Models/Characters/HerosHomme'); m = open(D + '/heros-homme-dague-a.fbx.meta', newline='').read()
for n, f in zip(sys.argv[1::2], sys.argv[2::2]):
    p = f'{D}/heros-homme-{n}.fbx.meta'
    if os.path.exists(p): print('garde', n); continue
    x = re.sub(r'guid: \w+', 'guid: ' + uuid.uuid4().hex, m, count=1).replace('name: Dague-a', 'name: ' + n[0].upper() + n[1:]).replace('lastFrame: 13', f'lastFrame: {f}'); open(p, 'w', newline='').write(x); print('cree', n)
