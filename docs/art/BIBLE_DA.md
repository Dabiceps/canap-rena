# Bible de DA v1 : Canap'Rena (titre de travail)

Statut : proposition du concept artiste, à valider par le client. Les références sont citées par `id` (source : 50 références du moodboard adulte).

## 0. Ce que le tri du client dit (lecture, pas certitude)

- **Gardé (30)** : héros anime-fantasy allongés et adultes (waven-*, wakfu-artbook-s4, wakfu-twinfinite, dofus-classes), peinture dramatique de Supergiant (hades-*, jenzee-cwa), 3D peinte façon Arcane (arcane-backgrounds, -texturing, -vfx), séries adultes d'aventure (castlevania-*, vox-*), splash arts Riot (lol-artblast, lor-*), exemples de pipeline 3D peint (belmonts-curse, shauniraven, diorama-80lv, blightbound-vfx), 3 packs Unity peints.
- **Retiré (20)** : Darkest Dungeon (sinistre), Ori (doux, éthéré, brume), Synty (low-poly générique), bastion-kotaku et transistor-cwa, 3 ArtStation réalistes ou trop chargés, wakfu-tv-wiki (cut-out plat), wakfu-artbook-6, lol-login, castlevania-gizmodo, arcane-s2-creativebloq.
- **Hypothèses à confirmer** : (a) « adulte » veut dire proportions et ton, pas gore ni noirceur ; (b) le rejet de Bastion et Transistor vient du pastel / du futurisme, pas des îlots flottants ; (c) le rejet de castlevania-gizmodo et darkest-* confirme : pas de gothique extrême ; (d) retirer lol-login et arcane-s2-creativebloq ne dit rien de fort (animation d'écran fixe, ruptures de style).
- **Le client n'a écrit aucune note** : rien n'est dit sur la part de 3D peinte « à la Arcane » contre un rendu plus lisse ; c'est la question 1 du §9.

## 1. Ton

**Aventure fantasy adulte et peinte, un duel de héros élancés dans une arène chaude, lisible, où la magie est la chose la plus lumineuse à l'écran.**

| Oui | Non |
|---|---|
| peint (coups de pinceau visibles) | chibi, capsules, grosses têtes |
| élancé, mature | sinistre, gore, mélancolique (Darkest Dungeon) |
| contraste dramatique | pastel, féerique, brume (Ori) |
| couleur franche par joueur | low-poly facetté générique (Synty) |
| magie lumineuse | réalisme sale, hyper-détail |

## 2. Personnages

- **Proportions** : 6,5 à 7 têtes de haut (pas 2 à 3). Jambes longues, épaules marquées, mains et pieds un peu grands pour se lire de loin. Pas de chibi (rejet du client). Piste : waven-steam, vox-titmouse (proportions variées).
- **Variété de corpulence** : 4 gabarits (élancé, massif, moyen, petit et vif) pour la silhouette, pas de races ni classes copiées (dofus-classes : modèle de méthode seulement).
- **Visages** : lisibles, adultes, peu de traits : yeux marqués, nez et bouche simples, un trait fort (cicatrice, sourcil, mâchoire) par perso. Pas de caricature BD (évite de dofus-classes). Inspiration : jenzee-cwa, hades-ii-creativebloq. En iso, le visage fait 10 à 14 px : il compte moins que la silhouette.
- **Silhouette iso** : un accessoire surdimensionné par perso (cape, capuche haute, épaulière, queue de tissu, coiffe), reconnaissable en noir plein. Test obligatoire : les 4 persos en aplat noir à 64 px de haut doivent rester distincts. Épée lisible comme lame longue et claire.
- **Tenues et matières** : 3 matières maximum par perso (cuir, tissu, métal mat), aplats peints avec 2 tons d'ombre, usure légère (plis, couture, patine) mais pas de couches empilées (évite artstation-alvati) ni armures hyper-détaillées (lol-artblast). Un seul métal brillant par perso (la lame).
- **Distinction des 4 joueurs** : la **couleur de joueur** est portée par le grand aplat (cape, tunique ou écharpe, au moins 30 % de la surface) plus le halo au sol ; le reste de la tenue est désaturé (bruns, gris chauds, crème). La **silhouette** (accessoire, gabarit) double la couleur pour le daltonisme.

## 3. Palette et lumière

Décor calme, tons chauds terreux peu saturés ; personnages et sorts plus saturés ; sorts les plus lumineux. Ordre de saturation : décor 25 à 40 %, persos 55 à 75 %, sorts 85 à 100 % avec cœur blanc chaud.

| Rôle | Code | Rôle | Code |
|---|---|---|---|
| Sol clair (pierre chaude) | `#B9A58A` | Ombre froide du décor | `#2B2A3A` |
| Sol sombre / joints | `#6F6254` | Fond / vide (nuit bleu-violet) | `#14131F` |
| Mur, ruine | `#8A7D70` | Lumière chaude principale | `#FFC77A` |
| Accent décor (mousse sourde) | `#6E7F5A` | Cœur de sort | `#FFF3D6` |
| Joueur 1 rouge brique | `#D8403A` | Joueur 2 bleu azur | `#2F7FE0` |
| Joueur 3 jaune or | `#F2B91E` | Joueur 4 vert jade | `#2FB58A` |

- **Lumière** : clé chaude oblique (contre-jour discret, hades-showcase, lor-inven), remplissage froid violet dans les ombres. Un liseré de lumière sur le bord des persos pour les décoller du sol. Les sorts éclairent le sol (couleur du joueur).
- **Garde-fous** : le rouge dominant de hades-showcase noierait le joueur 1 : le décor reste neutre et ocre, jamais rouge. Sol jamais plus sombre que `#6F6254` (évite castlevania-kotaku).
- Les 4 couleurs de joueur sont une **hypothèse** à tester en daltonisme avec la silhouette (§2).

## 4. Arènes et props

- Îlot de blocs de 1 m (D1 du GDD) flottant dans un vide sombre bleu-violet, avec des textures riches mais pas féeriques (piste : shauniraven, arcane-backgrounds, diorama-80lv). Pas de brume épaisse.
- **Matières** : pierre et bois peints à la main, un coup de pinceau lisible à 4 m de caméra, bords des blocs usés (arêtes éclaircies) et un peu de mousse. Une texture unifiée par kit, pas de matte painting par plan.
- **Niveau de détail** : détail fin en bordure et en décor périphérique, **sol de jeu calme** (variation de teinte douce, pas de motif contrasté).
- **Lisibilité gameplay** (priorité sur la beauté) : sol praticable clair, bord de chute sombre et liseré clair ; murs et couverts plus foncés et plus saturés que le sol ; blocs destructibles marqués par des fissures et un liseré chaud (même code partout) ; aucun prop décoratif sur la zone de combat.

## 5. VFX de sorts

Style : formes graphiques peintes (aplats, arêtes dures) sur cœur lumineux, 2D dessinée sur plans inclinés plus particules (arcane-vfx-fan, blightbound-vfx, arcane-s2-vfxvoice), éclat doux inspiré de hades-showcase. Signature par sort : une forme et une couleur uniques, teinte du joueur au cœur.

| Couche (`docs/vfx/REFERENCES.md`) | Consigne DA |
|---|---|
| 1 Charge | filets de lumière aspirés vers la main, 0,15 s, anneau au sol |
| 2 Cœur | boule à cœur `#FFF3D6`, bord couleur joueur, lumière portée au sol |
| 3 Traînée | ruban peint à bords nets plus 4 à 6 étincelles |
| 4 Impact | éclat 2D en étoile, anneau de choc au sol, flash 2 frames |
| 5 Réaction | flash blanc de la cible, recul, étincelles de sa couleur |
| 6 Son | hors DA (sfx-designer) |
| 7 Après-coup | braises et lueur au sol 1 à 2 s qui s'éteignent |
| 8 Chiffres | petits, secs, contour sombre ; critique plus gros et doré |

Trois temps par sort : anticipation, impact, dissipation (storyboard à produire). Lisibilité : jamais plus de 2 teintes par sort ; un sort adverse reste distinct du décor, donc plus saturé et plus clair que toute surface.

## 6. UI

Point de départ : hades-menus (piste seulement : article de fan). Chaque écran prend le thème de ce qu'il présente (carte de choix = parchemin et enluminure, vote de la Couronne = métal doré).
- **Cadres** : bords sculptés peints, coins ornés, fond sombre `#14131F` à 85 %, filet doré `#C9A24A`.
- **Matières** : parchemin sombre, métal patiné, un peu de grain peint ; lueur de la couleur du joueur sur son élément.
- **Typographie** : titres serif à empattements élégants (type Cinzel ou équivalent libre à valider), chiffres et corps en sans-serif lisible, très gros (lecture sur canapé à 3 m). Contraste fort, pas de petit texte.
- Pictos de sorts conservés (décision client).

## 7. Rendu Unity URP 3D

- **Textures** : peintes à la main plus filtre Substance (arcane-environment-ue), pas de PBR réaliste ; albedo seul, la lumière est peinte et cuite dans le base color, normal map légère optionnelle. Une atlas 1024 à 2048 par kit.
- **Toon shading** : cel shading à 2 à 3 bandes avec seuil adouci, rampe de couleur chaude et ombre violet froid, spéculaire stylisé sur la lame seulement.
- **Contours** : contour inversé (shell) sur les persos, 2 à 3 px, couleur sombre teintée (pas noir pur) ; pas de contour sur le décor. Simplifier le pipeline de hades-3d-persos : pas de contour peint à la main.
- **Post-process** : bloom maîtrisé (cœurs de sorts), color grading chaud/froid, vignette légère, pas de profondeur de champ ni d'AO coûteux.
- **Budget (à valider avec le tech artist et le perf-dev)** : 60 i/s à 4 joueurs. Persos 8 à 12 k triangles, 1 matériau, 1 texture 1024 chacun ; arène 150 k triangles, 4 matériaux ; sorts : particules en sprites peints, 3 000 maximum à l'écran, lumières dynamiques en nombre limité (2 à 4 simultanées). Chiffres initiaux à mesurer.
- **Packs à évaluer** : handpainted-dungeon-free (test gratuit sol et murs), stylized-dungeon-modular (descriptif vide : vérifier l'esthétique avant achat), handpainted-fantasy-pack (thème forêt cartoon : risque enfantin, ne prendre que si adaptable en teinte). Les deux derniers sont à tester sur un bloc avant tout achat.

## 8. Règles d'originalité

On reprend un **ton et un niveau de rendu**. Jamais de personnage, race, classe, nom, logo, accessoire, blason ou design reconnaissable de Waven, Wakfu, Dofus, Hades, Arcane, Castlevania, Vox Machina, Riot ou autre. Les `id` du moodboard servent d'inspiration d'ambiance. Tout perso est dessiné de zéro et passe un contrôle : « pourrait-on le confondre avec un perso existant ? » Si oui, on le change.

## 9. Questions au client

**Réponses du client (2026-12-14)** :
1. Rendu : tester les deux en vrai dans Unity (passes « Test de rendu A/B » et « hybride »). **Choix : look C, décor peint en coordonnées monde + persos toon avec contour.** À corriger : les zones à l'ombre doivent rester lisibles (rampe, bords).
2. Ton : adulte mais avec de la couleur, plus proche de Waven que de Castlevania (la proposition du §1 et du §3 est confirmée).
3. Persos : on part sur 4 gabarits différents et on teste aussi la variante à un seul gabarit ; on jugera ensuite l'intérêt et l'équilibrage. En attendant, la hitbox de gameplay reste la même pour les 4 (le gabarit est visuel), pour ne rien déséquilibrer. Couleurs des joueurs : pas encore tranché, la proposition rouge / bleu / jaune / vert reste en place.

Questions posées :

1. **Rendu** : 3D peinte à la Arcane (coups de pinceau visibles, plus riche, plus long à produire) ou 3D toon plus propre à la Hades et Wakfu (contours nets, aplats) ?
2. **Ton** : quel dosage de sombre et de chaud ? Adulte mais plein d'aventure et de couleurs (proposé), ou plus dramatique et contrasté, proche de Castlevania ?
3. **Persos** : 4 gabarits très différents (proposé), ou un même gabarit avec tenues et accessoires qui changent ? Et les 4 couleurs rouge / bleu / jaune / vert te conviennent-elles ?
