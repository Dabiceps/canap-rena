# Retours de jeu du client, 2026-12-24 (après l'assemblage v7, `cc07f36`)

**Aimé** : les animations des armes (« beaucoup mieux en vrai de vrai »), 3 sorts au lieu de 4, le ressenti général.
**Pas atteint** : le roguelite (« je vois pas la partie roguelite ») et les effets des sorts (« pas zinzin », « ils pourraient être mieux »).

## Bugs et règles
1. Une partie s'ouvre parfois sur l'îlot de test, sans skin. Cette map ne doit jamais sortir en jeu.
2. Perso devenu **invisible** après avoir pris le Géant.
3. Le **Miroir** doit renvoyer le disque, et personne ne doit pouvoir le traverser.
4. Sans le disque en main, le perso court encore comme s'il le tenait.
5. **Parer un coup doit étourdir** celui qui a frappé.
6. Ricochet sur la Tornade : aucun rebond visible.
7. Le jeu rame par moments.
8. Le logo du chargement n'a pas ses petits effets de glace, de flamme et d'électricité quand il change.

## Effets
9. Charge creuse : l'explosion ne se comprend pas, elle est « nulle ».
10. Les effets des sorts doivent encore monter. La Boule de feu reste la référence, ne pas y toucher.

## Roguelite
11. La loi de la partie n'est pas comprise : ni ce que c'est, ni ce qu'elle change.
12. Il ne voit pas la différence d'une partie à l'autre. Cause : une seule forme par emplacement et une seule loi sont codées, donc toujours les mêmes.
13. L'Autel (« le totem ») : on ne comprend pas à quoi il sert.
