# En ligne : proposition d'écrans

À valider avant tout code. Même style que les menus actuels (« La lame », « Le sol »), mêmes panneaux, aucune page existante redessinée. L'équipe UI fait les maquettes.

## Le chemin

Titre : **Jouer · En ligne · Options · Quitter**

1. **En ligne** (panneau de lignes)
   - Créer une partie
   - Rejoindre avec un code
   - Parties de mes amis (liste : nom de l'ami, places libres, carte)
   - Retour
2. **Lobby en ligne** : l'écran des quatre ronds d'aujourd'hui, avec en plus sous chaque perso le pseudo Steam, l'avatar et « prêt ».
   - Un rond vide propose « Inviter un ami ».
   - Un joueur sur la même machine appuie sur A pour s'asseoir, comme en local.
   - En haut : le code court, et « Amis seulement » ou « Privé ».
   - L'hôte voit les réglages de partie ; les autres les voient grisés.
   - Boutons : couleur (gauche / droite), prêt (A), lancer (hôte, quand tous sont prêts), quitter (B).
3. **Chargement** : « On attend Zoé » sous les joueurs qui ne sont pas là.
4. **En partie** : pseudo au-dessus du perso pendant le compte à rebours seulement. Un petit signe sur le joueur dont la connexion va mal. Rien d'autre.
5. **Pause** : « Zoé a mis en pause ». Seuls Zoé et l'hôte ont « Reprendre ». Chacun a « Quitter la partie ».
6. **Podium** : l'hôte a « Retour au lobby » ; les autres lisent « L'hôte choisit la suite » et peuvent quitter.

## Les messages

| Cas | Texte |
|---|---|
| Steam fermé | Ouvre Steam pour jouer en ligne. |
| Version différente | Vous n'avez pas la même version du jeu. Mettez-la à jour tous les deux. |
| Lobby plein | Cette partie est déjà pleine. |
| Partie en cours | La partie a déjà commencé. Réessaie après le podium. |
| Pas de réponse | La partie ne répond pas. Elle est peut-être fermée. |
| Code faux | Aucune partie avec ce code. |
| Coupure | Connexion perdue. |
| Un joueur part | Zoé a quitté la partie. |
| L'hôte part | Zoé a quitté. Max est maintenant l'hôte. |
| Attente | On attend Zoé… |

## À décider

1. Une place libre en cours de partie : attendre le podium (proposé), ou entrer au round suivant ?
2. Une pause peut-elle durer sans limite ? Proposé : oui entre amis, l'hôte peut toujours reprendre.
