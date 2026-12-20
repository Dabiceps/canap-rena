# Conversation DA : magie

Responsable : conversation « DA : la magie ». Dernière mise à jour : 2026-12-20.

## DÉCISION DU CLIENT, 2026-12-20 (remplace toute la v1)
- **v1 refusée en entier** (le Vif, l'Entaille, la Meute).
- **La magie ne prend PAS la couleur du joueur.** Tous les feux ont la même couleur et une vraie texture de feu, pareil pour chaque élément.
- **Ambiance voulue** : anime fantasy, VFX peints. Référence de ressenti citée par le client : Spellbreak. On garde le ressenti, on ne reprend aucun design.

## Retour du client sur la v2, 2026-12-20
- **Direction validée** : couleurs et effets « vraiment plus proches » de ce qu'il imaginait, la DA se rapproche de ce qu'il aime.
- **À refaire** : surtout la partie impact (refaite le 2026-12-20, voir plus bas, pas encore vue par le client). Les VFX finaux se feront avec de meilleurs outils (Blender ou autre), voir « Outils VFX » plus bas.
- Tri sort par sort pas encore fait sur la page.

## État : v2, direction validée, impacts refaits, en attente du retour du client

### Impacts refaits (2026-12-20)
Même ordre pour les 4 matières : étoile de flash (environ 0,1 s) avec mini arrêt sur image et petite secousse de caméra -> onde de choc au sol -> formes pointues jetées dehors -> débris -> dissipation rongée.
- Feu : langues qui se redressent, fumée plus petite et plus courte (elle cachait le jeu). Glace : couronne de 24 pointes qui dépasse puis se cale, puis casse. Foudre : arcs qui sautent du centre et retombent. Magie pure : lames de vent en spirale.
- L'onde de choc s'arrête à 1,1 fois le rayon. Les pointes de glace et les rayons du flash en sortent : **en jeu, le bord de l'onde doit dire la vraie zone de dégâts**.
- Prototype three.js, utilisable comme modèle pour Blender et Unity (formes, tons, timing). Rien n'est fait dans Unity.
- À garder en tête : 4 flashs en même temps, prévoir une option pour les réduire (confort, photosensibilité).
Page : https://claude.ai/artifact/4SPpPKsjz4QpmycoJQ6bH1 (privée, collection `choix`, ids `v2-<élément>` et `<élément>-<sort>`).
Rendus : `docs/art/magie/planches2/`, sources `docs/art/magie/src2/` (`bash src2/tout.sh` refait tout). Page v1 archivée : `docs/art/magie/v1.html`.

### Proposition
Volumes toon déformés par du bruit, 5 tons nets, animés à 12 images/s, qui se rongent au lieu de devenir transparents. La couleur dépend de l'élément, jamais du joueur. Le lanceur se lit par son anneau au sol.

| Matière | Cœur | Chaud | Moyen | Sombre | Profond | Texture |
|---|---|---|---|---|---|---|
| Feu | `#FFF1B8` | `#FFB72E` | `#FF6A14` | `#CF2F1C` | `#4A1D2C` | langues, fumée prune, braises |
| Glace | `#FFFFFF` | `#CDF5FF` | `#78D2F4` | `#3A8FDB` | `#274C9C` | cristaux à facettes, brume |
| Foudre | `#FFFFFF` | `#E3C4FF` | `#A050FF` | `#5A2BD0` | `#26155C` | éclairs fourchus, nuage chargé |
| Magie pure (sort sans élément) | `#FFFFFF` | `#D2FFDC` | `#5FE0AE` | `#1E9C88` | `#1B5D6C` | tourbillon, filets de vent |
| Vampire et soin (couleurs seules) | `#FFE3E6` | `#FF8FA3` | `#E0315A` | `#8E1740` | `#3D0F2B` | à dessiner |
| Terrain et piliers (couleurs seules) | `#FFF0CF` | `#E8C48A` | `#B98A4E` | `#7A5636` | `#3B2A26` | à dessiner |
| Épines et défense (couleurs seules) | `#FFFFFF` | `#D5DEEA` | `#93A5C0` | `#55678A` | `#262F4D` | à dessiner |

Chaque matière a 5 sorts : explosion, projectile, traînée, coup d'épée, dash.

### Vérifié
Planches regardées ; 4 sorts en même temps lisibles au soleil, à l'ombre et en gris.

### Pas vérifié, ou à surveiller
- Deux joueurs en feu ont le même feu : le propriétaire ne se lit que par l'anneau et la trajectoire.
- Le feu est proche du rouge de danger de la map ; la magie pure est proche du vert du joueur 4.
- Daltonisme, sols des autres maps, coût en perf dans Unity : pas testés.
- Réactions (Surcharge, Catalyseur) : pas dessinées.

## Outils VFX : recherche du 2026-12-20 (proposition, à valider)
**Chaîne proposée, sans achat** : Blender (Python) pour les meshes et les flipbooks peints -> shaders HLSL URP écrits en texte (rampe, érosion) -> Particle System monté par script C# d'éditeur -> capture et corrections.

| Outil | Constat | Vérifié |
|---|---|---|
| Particle System + HLSL | tout se fait en texte et en C#, sans clic | API publique Unity ; pas encore essayé ici |
| VFX Graph 17.3 (installé) | classes de création de graphe internes au package : copier un modèle oui, en écrire un proprement non | lu dans le package |
| MCP for Unity (Coplay), MIT | particules, traînées, shaders ; VFX Graph par copie de modèle. Confort, pas obligatoire | code lu, non installé |
| Effekseer, MIT | actif, plugin Unity avec dossier URP ; pas de pilotage par script confirmé | dépôt lu, Unity 6000.3 non testé |
| Material Maker 1.8, MIT | code d'export en lot présent : utile pour les textures de bruit | code lu, non essayé |
| EmberGen | 300 $ la 1re année d'après le sous-agent ; pilotage par script non confirmé | non |
| Houdini Indie | scriptable, prix à confirmer (269 ou 299 $/an) ; Apprentice non commercial | non |
| Flipbooks Unity Labs | feu, fumée, explosion en CC0 ; rendu réaliste, donc plutôt base ou référence | licence lue sur la page |

Premier essai : UNE explosion de feu (flash, onde de choc, langues de feu sculptées, débris, fumée rongée), comparée à la v2. Unity n'est lancé que par le lead dev : à coordonner.

# Archive v1 (refusée)

## Règle de couleurs (valable pour les 3 directions, proposition tant que le client n'a pas choisi)
1. **À qui c'est = la grande masse.** Au moins 60 % de la surface d'un sort, et toujours son bord au sol, sont à la couleur du joueur.
2. **Ce que ça fait = la silhouette d'abord**, puis une seule couleur d'élément, 25 % au plus, posée sur les pointes ou sur ce qui sort du sort. Jamais sur le bord.
3. **Contour sombre `#1B1528` partout**, jamais de halo. Le blanc chaud `#FFF3D6` ne sert qu'à l'image du choc.
4. Les couleurs d'élément évitent les 4 teintes des joueurs (`#D8403A`, `#2F7FE0`, `#F2B91E`, `#2FB58A`) et le rouge orangé du danger de la map.
5. La zone qui blesse a un bord net. Dès que l'effet se dissipe, le bord s'ouvre : plus de bord, plus de dégâts.

## Les 3 directions
Écarté d'office : la boule lumineuse à halo, les cercles de runes et les particules qui brillent.

### A. Le Vif
- **Matière** : un liquide épais et lourd, comme du métal fondu, à la couleur du joueur.
- **Naît** : il coule de la main ou du fil de l'épée. **Frappe** : il éclabousse en couronne. **Meurt** : il retombe en flaque et le sol le boit.
- **Éléments = l'état du liquide** : le feu le fait bouillir en langues, la glace le fige en pleine éclaboussure, la foudre le hérisse de piquants.
- Projectile : goutte lourde à queue. Explosion : couronne d'éclaboussure. Traînée : flaque à bord épais. Épée : nappe projetée. Dash : le perso fond, file au sol et ressort.

### B. L'Entaille
- **Matière** : rien. La magie ouvre le décor, et on voit du noir étoilé derrière. Les lèvres de la coupure sont à la couleur du joueur.
- **Naît** : un trait fin. **Frappe** : il s'ouvre d'un coup. **Meurt** : il se referme, recousu par quelques points.
- **Éléments = ce qui sort de la coupure** : des langues de feu, des lames de glace, des éclairs.
- Projectile : fente en amande qui file. Explosion : le sol se fend en étoile. Traînée : longue plaie au sol. Épée : croissant noir qui reste ouvert un instant. Dash : le perso entre par une fente et sort par une autre.

### C. La Meute
- **Matière** : des bêtes d'un seul trait, au pelage à la couleur du joueur.
- **Naît** : la bête jaillit de la manche. **Frappe** : une gueule sort du sol et se referme. **Meurt** : elle replonge dans le sol.
- **Éléments = l'espèce** : le feu est un fauve à crinière, la glace un cerf à grands bois, la foudre une anguille en zigzag.
- Projectile : la bête court. Explosion : la mâchoire claque. Traînée : une échine qui nage dans le sol. Épée : trois griffes. Dash : le perso passe dans le corps de la bête.

## Palettes (choix séparé de la direction)
| Rôle | A « Franche » | B « Nuit » | C « Braise froide » |
|---|---|---|---|
| Feu | `#FF8A1F` | `#FF4FA0` | `#FFB27A` |
| Glace | `#B5F3FF` | `#E9E2FF` | `#F4FBFF` |
| Foudre | `#A24DFF` | `#FFFBD0` | `#6A35F0` |
| Explosion (choc) | `#FFF3D6` | `#FFF3D6` | `#FFF3D6` |
| Terrain | `#A98F74` | `#6B5C8C` | `#4A4560` |
| Soin / vampire | `#FF7FB6` | `#FFA9D2` | `#E86FA6` |
| Défense / épines | `#D9D3E6` | `#B9B0D6` | `#C9CEDA` |
| Catalyseur | `#D84DE0` | `#8E5CFF` | `#B04AD8` |

## État
**3 directions livrées, en attente du choix du client.** Avis DA : C, la Meute (on lit l'élément à la bête avant la couleur, et c'est la plus à nous).

- Page de choix : https://claude.ai/artifact/4SPpPKsjz4QpmycoJQ6bH1 ; slug `1bd7125a-8fd3-4556-91c6-fa7759602440` ; collection `choix`, ids `dA` `dB` `dC` (directions, avec note), `pA` `pB` `pC` (palettes), `A-proj` `A-expl` `A-trail` `A-sword` `A-dash` et pareil en B et C.
- Planches et boucles (2 s, 24 images/s) : `docs/art/magie/planches/`. Tout refaire : `bash docs/art/magie/src/tout.sh`. Palettes : `docs/art/magie/src/palettes.js`, une seule source pour le rendu et la page.

## Contrôles
Faits à l'œil : 4 sorts en même temps, moitié soleil moitié ombre, tout à l'ombre, et en niveaux de gris (instant 0,4 du cycle). Les 4 sorts se détachent du sol partout. Faiblesses vues :
- A et C : la foudre violette se voit peu à l'ombre, presque plus en gris.
- B : moins de couleur du joueur que la règle des 60 % (le noir prend la place) ; le feu rose du joueur rouge se confond avec son rouge.
- A : le feu orange du joueur rouge est proche de son corps ; la silhouette le sauve.
- C : les bois du cerf et les épines dépassent la zone qui blesse ; seul le bord au sol fait foi.

Pas fait : daltonisme, mesure exacte des 60 %, sols des maps B et C, sorts de génération 2, budget perf. Seuls feu, glace et foudre sont montrés ; les autres effets n'ont qu'une couleur.

## Décisions du client
- 2026-12-20 : v1 refusée. La magie ne prend pas la couleur du joueur ; chaque élément a sa couleur et sa texture, les mêmes pour tous. Anime fantasy peint, ressenti Spellbreak sans rien recopier.
- 2026-12-20 : direction v2 validée (couleurs et effets), impacts à reprendre. VFX finaux avec Blender ou un meilleur outil.
- Pas encore décidé : le tri sort par sort, les impacts refaits, la chaîne d'outils.

## Reste
1. Retour du client : une direction, une palette, les exemples gardés.
2. Développer la direction choisie : les autres effets du GDD §4.6 (ricochet, fourche, satellites, piliers, soin, bouclier, fusions), daltonisme, les 4 éléments sur les 4 joueurs.
3. Mettre à jour la bible §5 avec le superviseur (elle demande encore un cœur blanc et une lueur, la règle d'ici n'en veut pas).
