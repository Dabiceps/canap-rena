# Sons J1 (placeholders)

Synthétisés par `tools/audio-pipeline/gen_j1_sfx.py` (déterministe, numpy). WAV 16 bits, 44,1 kHz, mono, crête -3 dBFS, sans clipping. Dossier : `game/Assets/_Project/Resources/Sfx/`. Lecteur : `Code/Presentation/Sfx/SfxPlayer.cs`. La vraie passe son est au J2.

| Fichier | Durée | Déclencheur | Description |
|---|---|---|---|
| strike.wav | 0,22 s | `GameplayEventKind.Strike` | Claque d'air filtré aigu + corps court, coup d'épée sec. |
| hit.wav | 0,30 s | `Hit` | Craquement + sub court qui chute (impact). |
| dash.wav | 0,28 s | `Dash` | Souffle de bruit dont la brillance monte puis retombe. |
| spell.wav | 0,45 s | `Cast` | Glissando montant harmonique + scintillement. |
| death.wav | 0,55 s | `Death` | Chute grave longue + grain. |
| explosion.wav | 0,60 s | `Explosion` | Boom grave + grondement + craquement d'attaque. |
| countdown.wav | 0,16 s | Phase `Countdown` : un tic par seconde ; même clip une quinte plus haut au passage en `Active` (go) | Bip net. |
| pick.wav | 0,28 s | Un joueur confirme sa carte au tirage (`PlayerDraft.HasChosen` passe à vrai) | Deux notes montantes. |
| (aucun) | | `ProjectileImpact`, `ZoneStarted`, statuts, `Fall` | Volontairement muets au J1. |

## Règles de déclenchement et anti-fatigue
- 8 `AudioSource` en pool, 2D, tourniquet (le plus ancien est volé si tout est occupé). Volume maître 0,6, volume propre à chaque clip.
- Hauteur aléatoire de ±5 % (graine fixe) sur les sons de combat ; décompte à hauteur fixe.
- Même clip refusé s'il est rejoué moins de 40 ms après (pas d'empilement sur les coups multiples).
- `-mute` : `SfxPlayer` ne se crée pas (rien chargé, rien joué) ; `LaunchOptions` coupe aussi `AudioListener`.
- Sens unique : le lecteur s'abonne à `GameplayWorldHost.GameplayEventRaised` et lit `Round.Phase` par sondage ; la simulation ne le connaît pas. Aucun asmdef modifié (Presentation ne référence pas Match, d'où le sondage au lieu de `MatchHost.RoundEventRaised`).

## Reste
Mixage, musique, sons de mort subite / anneaux / zones / statuts, variations multiples par son : J2 et J3. Réglage au casque à faire par le client.
