# Conversation DA : armes

Responsable : conversation « DA : les armes ». Dernière mise à jour : 2026-12-22.


## DÉCISION DU CLIENT, 2026-12-20 (remplace la v1)
- **v1 refusée** (étoffe, creux, carapaces) : « tu vas un peu loin ».
- **Une épée ressemble à une épée : une lame de métal et une garde.** On stylise cette lame et cette garde, sans en faire trop.
- **Style choisi : `E`, Large** (« elle est vraiment bien, pile comme je pensais »). `D` et `F` ne sont pas gardés.
- Il se garde le droit d'ajuster après ses playtests.

## 2026-12-22 : dague et arc plus lisibles (branche `claude/armes-v2`, pas fusionnée, pas vérifiée dans Unity)
- **Dague** (834 triangles) : lame courte et très large en coin, dos fin, garde et anneau agrandis. Elle ne ressemble plus à une petite épée légère. Bout à 58 cm de la main (avant 62).
- **Arc** (1 012 triangles) : branches en lames d'acier environ deux fois plus larges, bandes du joueur plus grandes, bouts en crochet, corde plus épaisse.
- Les 5 autres armes se distinguaient déjà à la taille du jeu : inchangées.
- Planches (62 pixels par mètre, couleur et aplat noir) : `planches-blender/v2-dague-arc-avant-apres.png` (épée légère, dague, arc : avant puis après), `v2-sept-armes-avant-apres.png`. Pour les refaire : `controle_armes.py -- <dossier> jeu`.
- Mêmes noms, origine, axe, objets et matériaux. Contacts : dague, 1 image de dash comme avant ; arc, 4 images de course (torse) et 1 ou 2 de dash, à revoir avec les nouveaux gestes.
- En course vue de face, la dague reste cachée contre le bras : c'est le geste, pas le modèle.

## 2026-12-22 : les 7 armes dans Unity (branche `claude/armes-unity`, pas fusionnée, à montrer au client)
- Planches : `docs/art/armes/planches-unity/armes-de-pres.png` (garde, course, coup), `armes-en-jeu.png` (distance de jeu), `armes-en-vol.png`.
- `MapArt/WeaponModels.cs` : modèles et matières. `MapArt/HeroWeapon.cs` : arme en main, toujours celle de `Kit.Weapon`. `Presentation/WeaponFlight.cs` : flèche, carreau, disque. Les formes provisoires en main ne servent plus que sans héros.
- Le tranchant a son matériau par joueur (`<texture>_Tranchant<id>`, créé dans `WeaponModels.Dress`), neutre : c'est lui qu'il faudra allumer à la couleur de l'élément.
- L'arc et l'arbalète pointent vers la visée au repos et au tir, sans geste d'épée. L'arc montre sa flèche et sa corde tendue, l'arbalète les carreaux qui restent. Arc réduit à 1,25 m.
- `HeroMotion` : le geste de frappe suit maintenant les durées de l'arme (avant, celles de l'épée de base pour toutes). Visuel seulement.
- Inclinaisons refaites sur le héros v4 (`penche.txt`, `HeroWeapon.cs`) : elles remplacent celles du tableau ci-dessous.
- **Animations qui manquent** : estoc de la lance, frappe à deux mains de l'épée lourde, tir à l'arc (la main libre ne tire pas la corde), tir et rechargement de l'arbalète, lancer et rattrapage du disque.

## 2026-12-22 : les 7 armes sont modélisées (feu vert du client : « Oui, modélise-les »)
- **Script** : `docs/art/armes/blender/armes.py` (les 6 armes) et `epee.py` (épée légère). Exports `docs/art/armes/export/*.fbx`, texture `armes-couleurs.png` (`epee-couleurs.png` pour l'épée légère). Images : `planches-blender/armes.png` et `armes-en-main.png`.
- **Repère commun** : main à l'origine, axe du poing = axe Y de l'os `Weapon.R`, avant (tranchant, tir) vers +X dans Blender. L'inclinaison dans la main est déjà dans le modèle (`penche.txt`) : poser à zéro sous l'os.

| Fichier | Triangles | Objets en plus | Contacts restants avec les gestes actuels |
|---|---|---|---|
| `epee-legere` | 819 | | aucun en garde, course, frappe |
| `epee-lourde` | 1 016 | | 4 images de course (jambe), 1 de frappe (sol), 1 de dash |
| `dague` | 772 | | aucun |
| `lance` | 650 | | 2 images au début de la frappe |
| `arc` | 1 012 | `Arc_Corde` 20, `Arc_Fleche` 46 | course 7 images (jambes), frappe, dash : il lui faut sa pose |
| `arbalete` | 1 010 | `Arbalete_Corde` 24, `Arbalete_Carreaux` 138 | 3 images de frappe (sol), 1 de dash |
| `disque` | 1 308 | | 5 images de frappe (sol) |

- **Pour le développeur** : 3 matériaux, dans l'ordre `Acier`, `Joueur` (à teinter), `Tranchant` (à allumer à la couleur de l'élément ; sinon, même matière que l'acier). Chaque arme a son `_Contour` lissé, comme l'épée déjà en jeu. **L'export de l'épée légère a changé** : il a maintenant ce 3e matériau, alors que `HeroBody.AddSword` n'en pose que 2. Recopier le FBX dans Unity demande donc d'ajouter le 3e. La copie actuelle d'Unity n'a pas bougé.
- **Vérifié** : maillages fermés, exports réimportés (taille, axes, matériaux), toutes les images de garde, course, frappe et dash contre le corps du perso.
- **Pas fait ou pas vérifié** : rien dans Unity ; contrôle fait avec l'ancien perso, à relancer avec le héros v4 (`controle_armes.py`) ; toutes les armes utilisent les gestes de l'épée légère, il leur faut leurs propres animations ; la corde ne se tend pas ; l'anneau de la dague est devant le poing, l'index ne passe pas dedans parce que les 4 doigts du perso sont d'un bloc ; disque à 1 m de large, comme dans les règles ; crosse de l'arbalète raccourcie par rapport à la planche pour ne pas faire fusil.

## 2026-12-22 : une garde par arme (planches, modélisées depuis)
- **Demande du client** : les trois épées avaient exactement la même garde ; il veut un dessin différent par arme. Set `G` dans `src-v2/acier.js`, planches `planches-v2/G-*` et `g1` à `g7`, page mise à jour.
- **Décidé par le client : à l'attaque, le tranchant prend la couleur de l'élément.** À coder par le **développeur**, pas par cette session. Couleurs : tableau de `da-magie.md`. Le tranchant est un matériau à part dans les exports.
- Les formes viennent du geste de `docs/design/ARMES.md` :

| Id | Arme | Ce qui la distingue |
|---|---|---|
| `g1` | Épée légère | inchangée (crochet côté doigts), déjà dans le jeu |
| `g2` | Épée lourde | cadre d'acier ouvert, lame en couperet à deux crans, pommeau en masse |
| `g3` | Dague | anneau pour l'index, pas de barre, talon pointu |
| `g4` | Lance | deux crochets inégaux vers le porteur, pointe longue, talon lourd |
| `g5` | Arc | inchangé |
| `g6` | Arbalète | trois carreaux côte à côte |
| `g7` | Disque | nouveau, remplace le grimoire : anneau d'acier coupé par une poignée droite, tranchant dehors |

- Regardé : toutes les planches, silhouettes en noir toutes différentes. Pas vérifié : le disque à la taille du vol (1 m dans les règles, environ 0,85 m sur la planche).

## Épée légère faite (2026-12-20), feu vert du client
- **Blender** : `docs/art/armes/blender/epee.py` (modèle, export) et `controle.py` (en main, traversées mesurées sur toutes les images). Export : `docs/art/armes/export/epee-legere.fbx` + `epee-couleurs.png`. Images : `docs/art/armes/planches-blender/`.
- **819 triangles**, 2 matériaux (acier et cuir peints ; couleur du joueur sur la plaque de garde, les lacets et la bague), plus une copie lissée qui ne sert qu'au contour. Pointe à 1,08 m de la main (lame provisoire : 1,05 m).
- **Changé par rapport à la planche `e1`** : épée remontée de 2,5 cm (le poing va de -5 à +8 cm le long de l'os, le pouce rentrait dans la garde) et penchée de 15° hors du plan du coup (sinon la lame traverse la tête en début de course). Aucune traversée de la garde ni de la lame dans la main, la tête, le tronc ou les jambes, en garde, course et frappe.
- **Unity** (branche `claude/epee-legere`, worktree `.claude/worktrees/epee-legere`, pas fusionnée, pas poussée) : `HeroBody.AddSword` remplace la lame provisoire, contour du look C, visuel seulement. Ressources : `Assets/_Project/Art/Models/Weapons/Resources/`.
- **Mesuré dans Unity** : lame à 0,22 m au moins du centre de la tête en course et en frappe ; tranchant devant dans le coup (0,76 sur 1) ; frappe toujours en 20 images. Tests : EditMode 451/451, PlayMode 11/11.
- **Images** (branche) : `docs/art/armes/planches-unity/` (vidéo de course et frappe dans la rue, planche, zoom de la frappe).
- **Pas fait ou pas vérifié** : tranchant allumé (couleur de l'élément, décidé le 2026-12-22, à coder par le développeur) ; vue de haut, la lame se voit de profil pendant la frappe, fine, et se confond avec l'arc bleu de la frappe ; rendu jugé à l'œil sur les captures, pas à la manette ; les six autres armes.


Cadre et règles : `docs/art/armes/DIRECTIONS.md`. Sept armes par style : épée légère, épée lourde, dague, lance, arc, arbalète, grimoire.

| Id | Style | Lame | Garde |
|---|---|---|---|
| **`E` CHOISI** | Large | un tranchant, dos droit, bout coupé en biais | bloc d'acier, plaque à la couleur du joueur, crochet |
| `F` | Courbe | un tranchant, courbée, dos à crans | croissant ouvert vers la lame |
| `D` | Tendue | droite, deux tranchants, renflée avant la pointe | deux ailettes inégales en V |

- Persos des planches : base `N` « Taillé au pinceau » choisie par le client. Matières reprises d'elle.
- **Montré sur les planches choisies, sans confirmation à part du client** : à l'attaque, seul le tranchant s'allume, à la couleur de l'élément. Couleurs reprises de la magie validée (2026-12-20, `da-magie.md`) : « moyen » sur le tranchant (feu `#FF6A14`, glace `#78D2F4`, foudre `#A050FF`, magie pure `#5FE0AE`, pas encore montrée), filet « cœur » au centre (feu `#FFF1B8`, les autres blanc). Pointes de flèche et texte du grimoire : « moyen » seul. Planches `E` refaites, `D` et `F` non.
- Page : https://claude.ai/artifact/GTUuwQ1wEDS9cGxaC1HDHv (même lien que la v1) ; slug `7d2b9ea7-abdf-477e-a95a-956bea1da6a5` ; collection `choix`, ids `D` `E` `F` (avec note) et `d1` à `f7`.
- Planches : `docs/art/armes/planches-v2/`. Tout refaire : `cd docs/art/armes/src-v2 && python prep.py && bash shots.sh <dossier absolu>` (environ 1 min). `prep.py` recopie la base des persos : si `persos/src/base.js` change, il s'arrête sur un message au lieu de rendre de travers.
- Vérifié : toutes les planches regardées ; en noir, les 7 armes d'un style se distinguent, et les 3 styles aussi sur les lames.
- Retouches faites après le choix : plaque de garde et lacets plus larges, bague de couleur en bas des poignées et sur la hampe, dague un tiers plus longue, grimoire ouvert avec blocs d'acier sur le dos et les bords.
- Faiblesses : une épée tenue de profil montre encore peu la couleur du joueur en vue du jeu ; enregistrement des choix en ligne non testé.
- La page en ligne ne montre plus que le style Large ; D et F restent dans `planches-v2/` (rendus avant les retouches).

## Reste
1. Épée légère dans Blender, pour mesurer le coût avant les six autres : attend le feu vert du client.
2. Variantes et autres types d'armes, puis production dans le jeu (à lancer par le superviseur).

# Archive v1 (refusée)
Page `docs/art/armes/v1.html`, règles `DIRECTIONS-v1.md`, source `src/`, planches `planches/`.

## État
**3 directions livrées, 7 armes chacune, en attente du choix du client.** Règles et descriptions : `docs/art/armes/DIRECTIONS.md`.

| Direction | Règle | Couleur du joueur | Ce qui s'allume |
|---|---|---|---|
| `C` Les carapaces (avis DA : celle-ci) | l'arme est un insecte qui ouvre sa carapace pour frapper | les grandes plaques | ailes, joints, dards |
| `A` L'étoffe | une seule bande de tissu, souple dans la main, coupante au bout | le tissu | la doublure |
| `B` Le creux | un contour dont le trou se remplit de magie | le bord du trou | tout le trou |

- Dans chaque direction, dans l'ordre : épée légère, épée lourde, arc, arbalète, grimoire, lance, puis une arme à part (A marteau, B cerceau, C gantelets). Ids `a1` à `a7`, `b1` à `b7`, `c1` à `c7`.
- Toutes les armes ont deux états, repos et attaque, visibles depuis la caméra du jeu.
- 30 autres idées d'armes en une ligne, à cocher (`i1` à `i30`, ordre du tableau de `DIRECTIONS.md`). Aucune règle de jeu décidée.
- Page de choix : https://claude.ai/artifact/GTUuwQ1wEDS9cGxaC1HDHv ; collection `choix` (`choix` = `y` ou `n`, `note`) ; slug `7d2b9ea7-abdf-477e-a95a-956bea1da6a5`.
- Planches : `docs/art/armes/planches/`. Tout refaire : `cd docs/art/armes/src && bash shots.sh <dossier absolu> [A B C]`. `prep.py` recopie le kit des persos et y ajoute la laque et le mannequin (à relancer seulement si on veut la dernière version du kit).

## Contrôles
Planches regardées à l'œil. Silhouettes en aplat noir, à peu près à la taille du jeu :
- C : les 7 armes sont nettes.
- A : vrille et enroulée (épée légère et lance) se rapprochent quand elles sont petites.
- B : épée légère et épée lourde ont la même forme à deux tailles ; pleine lune et anneau se ressemblent.

Autres faiblesses vues : en rouge, la partie allumée se détache peu du tissu ou de la plaque ; l'arc de la mante est fin en vue de jeu ; la vue de jeu ne montre que 4 armes sur 7 (épée lourde, arc, grimoire, lance).

## Lien avec les autres sujets
- Magie (2026-12-20, transmis par la conversation magie) : le client a refusé la magie à la couleur du joueur. Chaque élément a sa couleur et sa texture, avec de la lueur. Les planches d'armes montrent encore la partie allumée à la couleur du joueur. **À trancher avec le client** : la partie allumée garde la couleur du joueur, ou prend celle de l'élément (la couleur du joueur reste alors sur le tissu, le bord du trou ou les plaques). Rien n'est changé en attendant.
- Map : testé sur les couleurs d'écran des 3 sols, soleil et ombre (`planches/sols.png`, colonnes A, B, C ; paramètre `sol=` de la vue `iso`). Les armes ressortent partout grâce au contour. Le plus faible : les armes jaunes sur le sol ocre de la Souche. Test fait sur des aplats, sans l'ombre portée ni l'assombrissement des persos. Les chevrons clairs du grimoire A sont devenus des lignes d'écriture, parce que le chevron veut dire « mur qui rebondit ».
- Persos : corps v2 sans reliques, utilisés comme mannequins. À refaire avec la nouvelle base.

## Décisions du client
Aucune pour l'instant.

## Reste
1. Retour du client : une direction, les armes gardées, les idées cochées.
2. Pousser la direction choisie : plus de types d'armes, poses de frappe, ouverture animée, test daltonien.
3. Budget de triangles non mesuré, ce ne sont pas des modèles de production.
