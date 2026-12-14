# Passe DA (2026-12-14) : se mettre d'accord sur la direction artistique

Source : dernière ligne de `DECISIONS.md` (maquettes UI v1 refusées, pictos de sorts gardés, DA fantasy animée et colorée, validée par le client AVANT toute production artistique). Règles de coût : `PROMPTS.md`, `COUTS.md`. Cette passe ne touche ni le code ni Unity.

---

## Décisions (à respecter par tous les briefs)

- **Nature des livrables** : des pages HTML autonomes (SVG et CSS inline, polices système, aucune image externe, aucune génération d'image). Les agents **dessinent en SVG** : c'est un **support de discussion**, pas un rendu final ni un asset de jeu. Chaque page le dit en une ligne en haut (« croquis SVG pour choisir une direction, pas le rendu final »). Ne pas chercher le réalisme : formes simples, aplats, dégradés doux, contours doux.
- **Règle absolue d'originalité** : inspiration de TON seulement (rondeurs, couleurs saturées, aplats peints, contours doux, humour, persos attachants). **Aucune reprise** de personnages, races, logos, noms, formes d'interface ou éléments reconnaissables de Dofus, Waven ou d'un autre jeu. Ne pas nommer ces jeux dans les pages livrées ni dans les noms de pistes. Tout est original.
- **Contraintes de jeu** (rappel, non négociables) : 4 joueurs capsule/chibi jouables en rouge, bleu, jaune, vert ; vue isométrique de loin, sur télé de canapé ; lisible aux daltoniens (forme + initiale, jamais la couleur seule) ; arène en blocs (sol, mur, couvert destructible) ; éléments feu, glace, foudre.
- **Contrat commun : 3 pistes figées ici** (noms, palettes, couleurs de joueur). Les trois agents travaillent en parallèle dessus. Un agent n'invente ni ne renomme une piste ; il peut ajouter 2 ou 3 teintes dérivées s'il les liste.

### Piste A : « Conte lumineux » (pastel vif, doux, drôle)
Intention : un livre d'images un matin d'été ; tout est rond, chaud, sans menace.
Palette : fond ciel `#FFF3D6`, vert prairie `#7BD389`, menthe `#6EC6B8`, rose `#FF8FA3`, or doux `#FFC857`, ombre `#5B4B8A`, encre `#3B2A4F`.
Joueurs : rouge `#F0525F`, bleu `#3D8BFF`, jaune `#FFC72E`, vert `#3FBF6A`.
Éléments : feu `#FF7A3D`, glace `#8FE3FF`, foudre `#FFE45C`.

### Piste B : « Aventure dorée » (terre, or, bois, aventure)
Intention : une carte au trésor peinte ; pierre chaude, bois, or, héroïsme joyeux.
Palette : sable `#F4E2B8`, or `#E8B04A`, terre cuite `#C4692F`, brun `#7A4A2B`, vert mousse `#3F7D58`, ciel `#FFF0C9`, encre `#2E1F14`.
Joueurs : rouge `#D8402F`, bleu `#2F6FD0`, jaune `#F2B705`, vert `#4E9A3C`.
Éléments : feu `#FF6A1F`, glace `#6FD0F0`, foudre `#FFD21F`.

### Piste C : « Magie nocturne » (nuit, lueurs, cristaux)
Intention : une arène éclairée par la magie ; fonds profonds, couleurs qui brillent, mystère amical.
Palette : nuit `#1E1B4B`, indigo `#3A3585`, violet `#7C5CFF`, turquoise `#29D3C4`, rose lueur `#FF6FB5`, or `#FFD76B`, encre `#0F0D2A`.
Joueurs : rouge `#FF4D6D`, bleu `#4DA3FF`, jaune `#FFD43B`, vert `#3DDC97`.
Éléments : feu `#FF8A3D`, glace `#7FF0FF`, foudre `#F6FF5C`.

### Noms provisoires des 4 persos (à garder identiques dans les 3 livrables)
Rouge « Braise » (initiale B, silhouette à crête), bleu « Onde » (O, capuche à pointe), jaune « Étincelle » (E, grandes oreilles rondes), vert « Mousse » (M, chapeau à large bord). Une forme de tête ou de couvre-chef distincte par perso, lisible en silhouette noire.

### Picto de sorts de v1
Le client les aime. Ils sont dans `docs/ux/maquettes-ui-v1.html` : le ui-artist les repère (Grep ciblé sur les cartes d'augmentation), les reprend tels quels (même motif), et ne les redessine pas ; seul le cadre et la couleur d'aplat peuvent changer pour coller à la piste.

---

## Ordre et parallélisme

Les trois agents partent ensemble (contrat ci-dessus). Aucun ne lit le travail des autres ; le boss compare les trois pages.
- concept-artist : `docs/art/da-v1.html`
- vfx-artist : `docs/art/vfx-v1.html`
- ui-artist : `docs/ux/maquettes-ui-v2.html`

Modèle Sonnet, effort medium, **15 min max chacun**, un seul propriétaire par fichier. Pas de reviewer, pas de lead dev, pas d'Unity, pas de commit. Si une piste n'est pas terminée à 15 min : on livre A et B complètes, C en moitié (voir « ce qu'on coupe »).

---

## Brief concept-artist : planche DA `docs/art/da-v1.html`

Objectif : permettre au client de choisir une direction artistique. Une page, 3 sections (pistes A, B, C du contrat ci-dessus) à comparer côte à côte ou l'une sous l'autre.
Lis : cette section de `coordination/DA.md` (Décisions) ; `GDD.md` seulement par grep « arène », « bloc », « capsule » si tu hésites sur les blocs ; rien d'autre.
Pour chaque piste :
1. Palette : pastilles avec codes (reprendre celles du contrat, ajouter au plus 3 teintes dérivées).
2. 4 persos capsule/chibi (Braise, Onde, Étincelle, Mousse) : silhouettes distinctes en vue 3/4 de face, et la même ligne en **silhouette noire à petite taille** (80 px) pour prouver la lisibilité de loin ; proportions (tête grosse, corps capsule, épée ou bâton), une ligne d'humour par perso.
3. Arène en vue iso : sol, mur, couvert destructible (intact et fissuré), un coin d'arène avec 2 persos.
4. Une ligne d'intention + 3 mots-clés « oui » et 3 « non » (rondeur, aplats, pas de contour dur, etc.).
Critère d'arrêt : la page s'ouvre seule sans erreur, 3 pistes × 4 sections ; la mention « croquis SVG » en en-tête ; aucune ressource externe (grep `http` : zéro `src=`/`href=` externes) ; aucun nom de jeu tiers.
Coupe si ça déborde : les fissures du couvert, puis la piste C (garder la palette et les 4 persos), jamais les silhouettes.

## Brief vfx-artist : planche `docs/art/vfx-v1.html`

Objectif : montrer le langage VFX de chaque piste sur l'exemple de sorts, pour juger le juice avant de coder.
Lis : `docs/vfx/REFERENCES.md` section « Vues le 2026-12-14 » entrée 3 (les 8 couches) ; cette section de DA.md (couleurs d'éléments) ; rien d'autre.
Pour chaque piste (A, B, C) et pour **3 sorts + 1 coup d'épée** : projectile de base (neutre, couleur du joueur), explosion (feu), gel (glace), coup d'épée (arc de lame, couleur du joueur) : une **bande de vignettes SVG séquencées** (6 à 8 vignettes) qui suit les couches charge, cœur, traînée, impact, réaction, après-coup, chiffres ; la couche **son** est une ligne de texte sous la bande (mot onomatopée + caractère : sec, rond, cristallin). Ajouter une vignette « foudre » seulement si le temps le permet. Couleurs d'éléments du contrat, la couleur du joueur reste lisible dans chaque effet.
Style par piste : formes rondes et paillettes (A), éclats et étincelles chaudes, poussière dorée (B), halos lumineux et particules brillantes (C). Pas d'animation obligatoire ; une petite animation CSS d'une vignette est un bonus.
Critère d'arrêt : 3 pistes × 4 bandes, chaque bande étiquetée par ses couches, légende des couleurs par élément ; mention « croquis SVG » ; zéro ressource externe ; aucun nom de jeu tiers.
Coupe si ça déborde : les bonus d'animation, puis le gel de la piste C ; jamais la bande du projectile de base (c'est la référence).

## Brief ui-artist : maquettes `docs/ux/maquettes-ui-v2.html`

Objectif : montrer comment le HUD et le choix d'augmentation se vivent dans chaque DA. Deux écrans seulement par piste (6 écrans en tout), 1280 x 720, sur le modèle de page de v1.
Lis : `docs/ux/maquettes-ui-v1.html` (une seule fois, Grep ciblé pour les cartes d'augmentation et leurs pictos, Read de ~120 lignes autour ; ne pas lire le reste) ; cette section de DA.md ; rien d'autre.
Écrans : (1) HUD de match : 4 joueurs (barres de vie, nom, victoires, initiale + forme), minuteur, couronne ; (2) choix d'augmentation : 3 cartes avec **les pictos de v1 réutilisés**, cadres de rareté argent / or / prismatique (le prismatique se distingue par la forme et le motif, pas la couleur seule), un malus, un curseur par joueur.
Contraintes : taille de texte lisible sur télé à 3 m (corps 28 px et plus sur 1280, titres plus gros) ; daltoniens : chaque joueur a **forme + initiale** (Braise B, Onde O, Étincelle E, Mousse M) ; couleurs de joueur et palette du contrat ; formes d'interface originales, pas de calque d'un autre jeu.
Critère d'arrêt : 3 pistes × 2 écrans ; un cadre de rareté lisible en niveaux de gris (à vérifier avec `filter:grayscale(1)` en CSS sur un exemple) ; mention « maquette, pas le rendu final » ; zéro ressource externe ; aucun nom de jeu tiers.
Coupe si ça déborde : l'exemple en niveaux de gris, puis l'écran de choix de la piste C ; jamais le HUD des trois pistes.

---

## Contrôle par le boss (pas d'agent)

- Ouvrir les trois pages (aperçu navigateur) et en faire une capture par piste et par page ; vérifier à l'œil : les 4 silhouettes se distinguent en noir à petite taille, les cadres de rareté se distinguent en gris, rien ne ressemble à un jeu tiers.
- `grep -E "https?://|src=" ` sur les 3 fichiers : zéro ressource externe.
- Envoyer les captures au client en images, avec la ligne « croquis SVG, pas le rendu final », et demander : A, B, C, ou un mélange (ex. persos de A et arène de B) ; puis noter sa réponse dans `DECISIONS.md`. Aucune production artistique (persos 3D, VFX en jeu, UI finale) avant cette réponse.

## Coût de la passe DA (estimation, tous les agents comptés)

| Agent | Modèle | Tokens estimés |
|---|---|---|
| producteur (ce document) | Sonnet | ~40 000 |
| concept-artist | Sonnet medium | 90 000 à 140 000 (une page SVG de 3 pistes, grosse sortie) |
| vfx-artist | Sonnet medium | 90 000 à 140 000 (12 bandes de vignettes) |
| ui-artist | Sonnet medium | 90 000 à 140 000 (6 écrans, relecture ciblée de v1) |

Total : 3 agents neufs hors producteur, environ 270 000 à 420 000 tokens ; zéro Opus ; zéro passe Unity ; temps mur ~15 min en parallèle. Aucun agent au-delà de 15 min : aucun feu vert requis.

Alternatives moins chères :
1. Deux pistes au lieu de trois (A et C, les plus éloignées) : environ -100 000 ; moins de choix pour le client, à n'envisager que si le temps presse.
2. Concept-artist seul d'abord (planche DA), puis VFX et UI sur la piste retenue : environ -200 000 ; plus lent d'un aller-retour client, mais moins de gâchis si deux pistes sur trois tombent. Meilleure option si on veut économiser.
3. Le boss assemble les captures sans agent de revue : déjà prévu (aucun reviewer).

Ce qu'on coupe si ça déborde : voir chaque brief ; au global, d'abord la piste C du vfx-artist et du ui-artist, ensuite les bonus. Jamais : le contrat des pistes, les silhouettes, le HUD, la bande du projectile de base.

Risques : (1) SVG dessiné par un modèle : persos maladroits, à dire au client (« c'est un croquis ») ; (2) trois agents parallèles qui s'écartent du contrat : le boss compare les palettes à l'œil, correction par un SendMessage de 3 lignes ; (3) dérive vers un style trop proche d'un jeu existant : critère d'arrêt et contrôle du boss.

### À noter pour le client (hors passe)
- La vraie production (persos 3D, VFX en jeu, UI Toolkit) ne démarre qu'après son choix ; une passe de production sera à chiffrer alors.
- Si les croquis SVG ne suffisent pas à trancher, un outil de génération d'images externe serait nécessaire (choix du client).


---

## Test de rendu A/B (bible de DA §9, question 1)

Décision client : tester en vrai dans Unity A « peint à la Arcane » (textures peintes, coups de pinceau visibles, lumière en partie peinte dans l'albedo, cel doux) contre B « toon propre à la Hades / Wakfu » (aplats, 2 à 3 bandes de cel nettes, contours sur les persos, spéculaire stylisé).

```
Rôle : tech-artist. Modèle : sonnet. Effort : medium. Limite : 25 min (au-delà de 15 min : feu vert client à demander par le boss). Le dev ne lance jamais Unity.
Objectif : que le client compare A et B sur l'arène réelle du jeu, à la même caméra, d'une touche ; pas de rendu final, un test de style.
Lis (et rien d'autre) : docs/art/BIBLE_DA.md §3, §4, §7 ; game/Assets/_Project/Code/Level/ArenaBuilder.cs (l.11-47 : matériaux par type de bloc, Shader.Find URP/Lit) ; Level/TemporaryBlockPool.cs (matériau des piliers) ; Presentation/FxMaterials.cs et PresentationDirector.cs l.90-120 (matériau joueur) ; Core/PlayerPalette.cs ; Match/Demo/LaunchOptions.cs l.50-80 (style des options) ; Code/Editor/ProjectSetupIlotTest.cs (modèle de scène de dev) ; Rendering/URP_Pipeline.asset (HDR, ombres, MSAA : lecture seule) ; Assets/DefaultVolumeProfile.asset. Grep avant Read.
Livrable (tout sous game/Assets/_Project/Art/LookTest/, avec .meta, aucun fichier existant modifié) :
 - CanapRena.LookTest.asmdef (refs Core, Level, Presentation, Match ; define-free) ; Runtime/ et Editor/ (asmdef Editor séparé).
 - Shaders/LookA_Painted.shader, LookB_Toon.shader, LookB_Outline.shader (HLSL URP, ShadowCaster + DepthOnly inclus, pas de Shader Graph).
 - Runtime/PaintedTextures.cs : génération procédurale (bruit, coups de pinceau directionnels, arêtes éclaircies, mousse, fissures + liseré chaud sur le destructible) en Texture2D 512 ou 1024, une par kit (sol, mur, couvert, destructible, pilier temporaire, bord de chute), sans asset binaire versionné.
 - Runtime/LookSwitcher.cs : enum Look { Default, A, B } ; F1 = A, F2 = B, F3 = Default ; option de lancement `-look A|B` lue par ce script lui-même (Environment.GetCommandLineArgs, insensible à la casse) ; ne touche pas LaunchOptions.cs. Il remplace par Renderer les matériaux des ArenaBlock (par Kind, Destructible) et des joueurs, mémorise les originaux pour revenir à Default, et applique aussi aux blocs créés plus tard (piliers, TemporaryBlockPool) par balayage à l'événement terrain ou toutes les 0,5 s si pas d'événement exploitable.
 - Runtime/LookPostFx.cs : un Volume global par look (bloom, color grading chaud/froid, vignette) créé en code, sans toucher DefaultVolumeProfile ; A : tons plus doux, grain léger exclu ; B : contraste net.
 - Editor/LookTestSetup.cs : menu « Canap'Rena/Look Test/Créer la scène » qui produit Scenes/Dev/LookTest.unity (arène de test via ArenaBuilder, 4 joueurs placeholders immobiles aux 4 couleurs de PlayerPalette, caméra de jeu, lumière clé chaude oblique + remplissage froid) ; menu « Capturer A et B » qui prend une capture caméra de jeu par look dans docs/art/lookTest/A.png et B.png (ou, à défaut, `-look A -capture`).
Contrats :
 - Look par défaut = Default = comportement actuel strictement : sans -look et sans touche, aucun matériau, aucune lumière ni aucun volume n'est changé. Le LookSwitcher ne s'auto-installe qu'en scène LookTest ou si -look est présent (RuntimeInitializeOnLoadMethod conditionnel).
 - Palette §3 : sol clair #B9A58A, sol sombre/joints #6F6254 (jamais plus sombre), mur #8A7D70, mousse #6E7F5A, ombre froide #2B2A3A, vide #14131F, lumière chaude #FFC77A ; joueurs #D8403A #2F7FE0 #F2B91E #2FB58A, couleur lue via PlayerPalette, pas recopiée. Décor jamais rouge.
 - Lisibilité §4 (prime sur la beauté) : sol praticable clair et calme ; bord de chute sombre + liseré clair ; murs et couverts plus foncés et plus saturés que le sol ; destructible = fissures + liseré chaud, même code partout ; les 4 joueurs distincts à 4 m, en noir et blanc aussi ; liseré de lumière au bord des persos.
 - A : texture peinte + lumière en partie cuite dans l'albedo, cel doux (rampe à seuil adouci), ombre violet froid, pas de contour. B : aplats de la couleur, 2 à 3 bandes nettes, spéculaire stylisé, contour inversé 2 à 3 px sur les persos seulement, couleur sombre teintée, pas de contour décor.
 - Budget : 60 i/s à 4 joueurs ; 1 matériau par kit, pas de texture > 1024, pas d'AO ni de profondeur de champ, aucune lumière dynamique ajoutée hors clé + remplissage, GPU instancing / SRP Batcher compatible (CBUFFER URP).
 - Aucun test existant cassé (EditMode 439, PlayMode 4) : pas de dépendance ajoutée aux asmdef existants, aucun .cs existant modifié, aucun test à écrire sauf un EditMode minimal du parsing `-look` (optionnel).
Hors périmètre : nouveaux modèles de persos, VFX, UI, sons, Shader Graph, packs payants, modification de ArenaBuilder / PresentationDirector / LaunchOptions, refactor, doc au-delà du rapport.
Arrêt : tu t'arrêtes quand tous les fichiers ci-dessus existent, avec leurs .meta, que le code est relu pour la compilation (usings, asmdef, noms de propriétés URP exacts) et que le rapport donne les 3 commandes du lead dev. Si tu bloques : rends ce qui est fait, sans insister.
Sous-agents : aucun.
Rapport : 10 lignes au plus : fichiers créés, risques de compilation ou de shader, comment lancer.
Si on coupe : d'abord le volume post-process de A (garder celui de B seul), puis les textures de pilier et de bord de chute (couleur unie), puis le menu de capture (capture par le lead dev). Jamais : le commutateur F1/F2/-look, le retour à Default, la lisibilité §4.
```

### Pour le lead dev (après le tech-artist, dans la copie du scratchpad)
1. Ouvrir le projet, laisser compiler ; si erreur de shader ou de compilation, la renvoyer au tech-artist (un seul tour).
2. Menu « Canap'Rena/Look Test/Créer la scène », jouer la scène : F1, F2, F3 doivent changer le rendu sans erreur console.
3. Lancer `-look A` puis `-look B`, prendre la capture de la caméra de jeu par look, mesurer les i/s à 4 joueurs, lancer EditMode 439 et PlayMode 4 : tout vert.
4. Le boss montre les deux captures au client avec la ligne « test de style, pas le rendu final », note sa réponse dans `DECISIONS.md` (A, B, ou mélange sol de A et persos de B).

### Coût et alternatives
Un agent neuf (tech-artist Sonnet medium), environ 150 000 à 250 000 tokens (4 shaders, génération de textures, 3 scripts, 1 éditeur) ; une passe Unity du lead dev (compilation, scène, 2 captures, 2 suites de tests) ; zéro Opus. Durée estimée 20 à 25 min : au-dessus de 15 min, feu vert client requis.
Alternative moins chère : un seul look nouveau (B, plus simple) comparé au rendu actuel, environ -80 000 ; mais le client veut A contre B. Autre piste : fixer d'abord le seul sol et les murs en A/B (pas de joueurs ni de post-process), environ -40 %, à garder en coupe si ça déborde.

## Test de rendu hybride (suite du test A/B, retour client du 2026-12-14)

Le client aime A (peint) et B (toon) : le peint est plus unique mais « pas fou » tel quel (la texture se répète bloc par bloc, on sent les cubes et les voxels) ; le toon est plus lisible à l'écran. Il veut tester les deux hybrides. Si le décor est peint, il doit être « un peu procédural » : on ne doit pas sentir que la texture suit les cubes.

```
Rôle : tech-artist. Modèle : sonnet. Effort : medium. Limite : 25 min (au-delà de 15 min : feu vert client à demander par le boss). Le dev ne lance jamais Unity. Ensuite : reviewer, puis lead dev (seul à lancer Unity).
Objectif : ajouter C « décor peint continu + persos toon (contour) » et D « décor toon + persos peints » à la scène LookTest, et corriger deux défauts de la passe A/B.
Lis (et rien d'autre) : coordination/INTEGRATION.md (ligne « Intégré par le lead dev » du test A/B) ; docs/art/BIBLE_DA.md §3 et §4 ; tout Art/LookTest/ (Runtime, Shaders, Editor) ; Presentation/Feel/OcclusionFader.cs. Grep avant Read.
Livrable (sous game/Assets/_Project/Art/LookTest/, avec .meta) :
 1. Enum Look { Default, A, B, C, D } ; F4 = C, F5 = D (F1 A, F2 B, F3 Default inchangés) ; `-look A|B|C|D`. C = kits de décor de A (version continue ci-dessous) + joueurs de B (aplats + contour) ; D = kits de décor de B + joueurs de A.
 2. Peint continu pour le décor (nouveau shader LookA_PaintedWorld, ou option du shader A) : texture projetée en coordonnées monde (triplanaire par normale, ou planaire monde par face), jamais en UV de bloc, donc sans couture à 1 m. En plus : macro-variation de teinte et de valeur en bruit basse fréquence (échelle de plusieurs mètres) ; usure des arêtes, mousse et saleté selon la position monde et la normale (mousse sur les faces hautes, saleté en bas) ; joints de dalles seulement à une échelle indépendante de la grille de 1 m (ex. 1,37 m décalée et tournée), ou très atténués. Les textures du test A restent la source, régénérées si besoin, 512 max.
 3. Critère d'acceptation (le reviewer le juge sur capture) : on ne peut pas compter les blocs du sol à la texture seule. Bords de chute, murs et couverts restent lisibles (§4) : sol clair et calme, murs et couverts plus foncés et plus saturés, bord sombre + liseré clair, destructible = fissures + liseré chaud (les fissures peuvent rester en UV de bloc : c'est un signal de gameplay, pas du décor).
 4. Correction murs : pierre chaude selon la palette §3 (#8A7D70 de base, pas de vert-bleu), dans A, C et D.
 5. Correction OcclusionFader : garder le fader actif avec les looks (supprimer SuspendFaders/ResumeFaders) et que la transparence derrière les murs remarche, sans clignotement. Solution imposée par le moindre nombre de fichiers touchés : les shaders de décor des looks lisent `_BaseColor.a` en transparence tramée (clip par dither d'écran, sans pass transparent) ; le fader reçoit une seule retouche (GhostOf renvoie le matériau tel quel s'il porte la propriété `_LookFade`, plus une méthode publique `ForceRescan()` appelée par le LookSwitcher à chaque changement de look). Au plus 1 fichier existant modifié (OcclusionFader.cs, moins de 15 lignes) ; si une solution à 0 fichier existant tient en 2 lignes de plus côté LookTest, la préférer. Un test EditMode existant ne doit pas casser.
 6. Captures (menu « Capturer tous les looks » et `-look X -capture`) : docs/art/lookTest/A.png, B.png, C.png, D.png depuis la caméra de jeu, plus docs/art/lookTest/sol-gros-plan.png (sol de A ou C en gros plan, pour juger la répétition).
Contraintes :
 - Default reste strictement le comportement actuel ; mêmes règles qu'au test A/B (palette §3, couleurs joueurs lues dans PlayerPalette, décor jamais rouge, pas d'AO ni de profondeur de champ, aucune lumière dynamique ajoutée).
 - Tests : EditMode 439 et PlayMode 4 verts ; pas de dépendance ajoutée aux asmdef existants.
 - Budget 60 i/s à 4 joueurs : le triplanaire coûte 3 échantillons de texture par texture (9 si on projette 3 kits en une passe) : en limiter le nombre (une texture atlas ou 2 échantillons de bruit réutilisés pour macro et mousse), le noter dans le rapport avec le total d'échantillons par pixel ; à défaut, planaire monde par face dominante (1 échantillon, coupure douce).
Hors périmètre : modèles, VFX, UI, sons, Shader Graph, ArenaBuilder / PresentationDirector / LaunchOptions, refactor.
Arrêt : fichiers livrés avec .meta, code relu pour la compilation, rapport (10 lignes) : fichiers, risques de shader, nombre d'échantillons par pixel, commandes du lead dev.
Si on coupe : d'abord le gros plan et le menu de capture (capture par le lead dev), puis les joints de dalles, puis l'usure de saleté. Jamais : F4/F5/-look, la projection monde, la correction des murs, le fader sans clignotement, la lisibilité §4.
```

### Après le tech-artist
Reviewer (une passe, lecture de code seule), puis lead dev : compilation, scène, F1 à F5 sans erreur console, 4 captures + gros plan, i/s à 4 joueurs, murs qui deviennent transparents derrière un joueur sans clignoter en A, B, C et D, EditMode 439 et PlayMode 4. Le boss montre les captures au client (« test de style, pas le rendu final ») et note son choix dans `DECISIONS.md`.

### Coût
1 agent neuf tech-artist Sonnet medium, environ 150 000 à 250 000 tokens, zéro Opus ; reviewer et passe Unity du lead dev comme au test A/B. Durée 20 à 25 min : feu vert client requis au-delà de 15 min. Alternative moins chère : ne livrer que C (le client penche pour un décor peint lisible) puis D plus tard, environ -30 %.

## Passe lumière du look C (retour client du 2026-12-15)

Le client a choisi le look C (décor peint en coordonnées monde, persos toon). Son retour : la rampe à l'ombre ne se voit pas du tout ; peut-être déplacer la lumière ; sinon « ça rend super bien ». Priorité : lisibilité gameplay avant ambiance (bible §4). Toute la passe vise l'écran en vue iso de jeu.

```
Rôle : tech-artist. Modèle : sonnet. Effort : medium. Limite : 20 min (au-delà de 15 min : feu vert client à demander par le boss). Le tech-artist ne lance jamais Unity. Ensuite : lead dev (seul à lancer Unity).
Objectif : en look C, la rampe et tous les bords de chute restent visibles même à l'ombre, sans perdre le rendu actuel que le client aime.
Lis (et rien d'autre) : docs/art/BIBLE_DA.md §3 et §4 ; coordination/INTEGRATION.md, section « Test de rendu hybride » (dernier paragraphe « Reste » compris) ; Art/LookTest/ (Shaders/LookA_PaintedWorld.shader, Runtime/LookMaterials.cs, LookSwitcher.cs, LookPostFx.cs, Editor/LookTestSetup.cs) ; grep « Light », « shadow » dans Art/LookTest/ et dans l'asset URP (Settings/*URP*.asset) avant tout Read.
Livrable (sous game/Assets/_Project/Art/LookTest/, avec .meta) :
 1. Lumière clé réorientée : azimut et hauteur choisis pour qu'en vue iso de jeu (y compris après la rotation de caméra de +90°, donc éviter un cas où une face utile est toujours dans l'ombre) les rampes et les bords de chute aient au moins une face éclairée. Valeurs en constantes nommées dans LookSwitcher ou LookTestSetup, jamais en dur dans plusieurs fichiers.
 2. Ombres plus claires : le fill froid violet (#2B2A3A, bible §3) relève les ombres du décor ; la texture peinte reste lisible dedans (contraste du sol et de la rampe mesurable à l'ombre). Ombre jamais noire.
 3. Liseré clair sur les arêtes des rampes et des bords de chute, visible même à l'ombre : terme émissif ou « rim » de bord dans LookA_PaintedWorld, lu depuis les marques de bloc existantes (_MarksMap) ou la position monde ; il ne dépend pas de la lumière clé.
 4. Acné et dents de scie des ombres : bias de profondeur et de normale, cascades, distance d'ombre et résolution ajustés pour le look C. Les réglages passent par les composants de la scène LookTest ou par LookSwitcher à l'exécution. Un réglage de l'asset URP n'est fait que s'il est indispensable : le dire dans le rapport avec la raison, la valeur d'avant et d'après.
 5. Signe visuel des murs rebondissants (Bounces) en look C : un teint ou un motif lisible à 3 m (pierre froide plus claire, bande ou chevrons discrets), distinct des murs normaux, sans rouge (bible §3). Un seul code partout.
Contraintes :
 - Le décor reste calme : sol clair, murs plus foncés et saturés que le sol (§4), pas de rouge dominant. Persos, contour et couleurs joueurs inchangés. Les looks A, B, D et Default ne changent pas de rendu (un changement partagé doit être neutre pour eux).
 - Aucune lumière dynamique ajoutée, pas d'AO, pas de profondeur de champ. Budget 60 i/s à 4 joueurs : pas d'échantillon de texture ajouté par pixel au-delà d'un seul ; le noter.
 - Unity : règle 18 de coordination/PROMPTS.md. Tu n'ouvres pas Unity ; le lead dev le lance en -batchmode sans -nographics, sans fenêtre sur l'écran principal, et si une fenêtre est inévitable il lance en fond C:\Users\alexa\AppData\Local\Temp\claude\s\018729565649\scratchpad\move-unity.ps1.
 - Pas de commit.
Hors périmètre : modèles, VFX, UI, sons, ArenaBuilder, autres looks, refactor, nouvelles textures de décor.
Arrêt : fichiers livrés avec .meta, code et HLSL relus pour la compilation, rapport (10 lignes) : fichiers touchés, valeurs de lumière retenues, réglages d'ombre, tout réglage URP (raison), échantillons par pixel, risques.
Si on coupe : d'abord le signe des murs rebondissants (à refaire en passe suivante), puis le réglage fin des cascades. Jamais : lumière clé, ombres plus claires, liseré des bords et de la rampe.
```

### Pour le lead dev (après le tech-artist, copie du scratchpad)
Règle 18 : `-batchmode`, sans `-nographics`, aucune fenêtre ni vol de focus sur l'écran principal ; fenêtre inévitable = `move-unity.ps1` lancé en fond.
1. Compiler ; erreur de shader ou de C# : un seul renvoi au tech-artist.
2. Captures en look C de la caméra de jeu (`-look C`, voir « Test de rendu hybride », étape 2, avec post-process si la méthode le permet en batch ; sinon capture sans post-process, notée) dans `docs/art/lookTest/C-lumiere.png`, plus un gros plan de la rampe dans `docs/art/lookTest/rampe-gros-plan.png`, et la même vue après rotation de +90° (`C-lumiere-90.png`).
3. EditMode 439, PlayMode 4, validateur à 0 erreur.
4. Critère d'acceptation, jugé sur la capture : la rampe et tous les bords de chute se voient, même à l'ombre ; la texture reste lisible dans l'ombre ; plus d'acné ni de dents de scie visibles ; les murs rebondissants se distinguent. Le boss montre les captures au client et note sa réponse dans `DECISIONS.md`.

### Coût
1 agent neuf tech-artist Sonnet medium, environ 100 000 à 180 000 tokens, zéro Opus ; 1 passe Unity du lead dev (compilation, 3 captures, 3 suites). Durée 15 à 20 min : feu vert client requis au-delà de 15 min. Alternative moins chère : le boss ou le lead dev ne règle que la lumière et le fill dans la scène (items 1, 2 et 4, environ 3 appels, sans shader) et reporte le liseré et les murs rebondissants ; environ -60 %, mais le liseré garantit la lisibilité à l'ombre.
