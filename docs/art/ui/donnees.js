// Contenu commun aux 3 directions : textes, joueurs, éléments, icônes. Rien de visuel propre à une direction ici.
const PL=[{n:'Rouge',c:'#D8403A',h:'rouge'},{n:'Bleu',c:'#2F7FE0',h:'bleu'},{n:'Jaune',c:'#F2B91E',h:'jaune'},{n:'Vert',c:'#2FB58A',h:'vert'}];
// tons de la DA magie : coeur, chaud, moyen, sombre, profond
const EL={feu:['#FFF1B8','#FFB72E','#FF6A14','#CF2F1C','#4A1D2C'],glace:['#FFFFFF','#CDF5FF','#78D2F4','#3A8FDB','#274C9C'],foudre:['#FFFFFF','#E3C4FF','#A050FF','#5A2BD0','#26155C'],pure:['#FFFFFF','#D2FFDC','#5FE0AE','#1E9C88','#1B5D6C'],rien:['#FFFFFF','#E9E4F2','#B7AFCB','#6E6688','#332D49']};
// menus de C : au titre, l'élément du logo ; ailleurs la foudre, le seul élément qui ne ressemble à la couleur d'aucun joueur
const CALME='foudre';
const MAPS=[['rue','Rue des lanternes','Deux rues à deux hauteurs. Les maisons se cassent.'],['main','La main géante','Cinq doigts, cinq ponts. Regarde où tu mets les pieds.'],['carriere','La carrière','Une seule route, en spirale, jusqu’au fond.'],['barrage','Le barrage','Tout le lac est derrière le mur.'],['dragon','Le dragon','Creuse la colline, tu tomberas sur des os.'],['epave','L’épave','Le pont s’effondre par morceaux.'],['ruche','La ruche','Ouvre tes propres portes dans la cire.']];
const REG=[['Carte',MAPS.map(m=>m[1]),0],['Bots',['0','1','2','3'],0],['Événements',['Oui','Non'],0],['Rounds à gagner',['3','5','7'],1]];
const OPT=[['Volume',['0 %','20 %','40 %','60 %','80 %','100 %'],4],['Tremblement de caméra',['Oui','Non'],0],['Rotation de caméra',['Oui','Non'],0],['Flashs réduits',['Oui','Non'],1],['Plein écran',['Oui','Non'],0]];
// la 7e arme validée, le disque, n'est pas encore dessinée : elle n'apparaît pas ici
const ARM=[['Épée légère','3 coups de suite. Le 3e envoie valser.'],['Épée lourde','Lente, mais rien ne t’arrête. Casse les caisses.'],['Dague','Très courte. Dégâts doublés dans le dos.'],['Lance','Une ligne de 3 m. Dégâts doublés à la pointe.'],['Arc','Maintiens, lâche au flash : ça traverse tout.'],['Arbalète','3 carreaux, puis recharge. Un dash recharge tout.']];
const CHOIXA=[[0,3,5],[1,4,2],[5,0,2],[3,5,4]];
const SORTS={bdf:['Boule de feu','feu'],souffle:['Souffle','feu'],pique:['Pique de glace','glace'],mur:['Mur de givre','glace'],eclair:['Éclair','foudre'],orbe:['Orbe d’orage','foudre'],onde:['Onde','pure'],puits:['Puits','pure']};
// icône, nom, genre, texte, élément ; la rareté dépend de la place (règle du jeu : la même pour tous)
const RAR=['Argent','Or','Prismatique'];
const CARTES=[
 [['meche','Mèche','À poser','L’effet arrive 1 s plus tard. Dégâts +60 %.','rien'],['ricochet','Ricochet','À poser','L’action rebondit une fois de plus.','rien'],['toutourien','Tout ou rien','À poser','Dégâts ×2,5. Recharge doublée.','rien']],
 [['puits','Puits','Sort','Une zone qui attire joueurs et projectiles.','pure'],['sangsue','Sangsue','À poser','L’action te soigne quand elle touche.','rien'],['echo','Écho','À poser','L’action repart toute seule 0,35 s après.','rien']],
 [['mur','Mur de givre','Sort','Un mur qui bloque les tirs. Il fond au feu.','glace'],['grappin','Grappin','À poser','Attire la cible au lieu de la repousser.','rien'],['echange','Échange','À poser','Toucher échange vos deux places.','rien']],
 [['orbe','Orbe d’orage','Sort','Un orbe lent qui frappe autour de lui.','foudre'],['cac','Corps à corps','Pour toi','Toucher à l’arme retire 0,4 s à toutes tes recharges.','rien'],['relais','Relais','À poser','Quand l’action touche, un autre sort part de la cible.','rien']]];
// touche, icône, nom, places prises, places
const PORT=[['l2','eclair','Éclair',0,3,'foudre'],['r2','','Vide',0,0,'rien'],['l1','bdf','Boule de feu',2,3,'feu'],['r1','mur','Mur de givre',3,3,'glace'],['carre','frappe','Frappe',1,3,'rien'],['croix','dash','Dash',1,2,'rien'],['rond','parade','Parade',0,1,'rien']];
const MAINS=[['eclair','bdf','mur','puits'],['pique','onde','orbe','mur'],['souffle','puits','eclair','bdf'],['orbe','pique','onde','souffle']];
// Icônes 64 x 64, trois tons : a (masse), b (lumière), c (coeur) ; s = trait
const IC={
bdf:'<path class="a" d="M3 27C16 9 33 5 45 11C58 18 63 33 56 45C49 58 31 61 20 51C25 50 28 48 29 45C19 48 9 46 2 40C10 40 15 38 17 34C11 34 6 31 3 27Z"/><circle class="b" cx="42" cy="33" r="14"/><circle class="c" cx="45" cy="30" r="7"/>',
souffle:'<path class="a" d="M2 32C16 27 22 8 42 5C37 12 39 17 45 17C53 17 58 12 61 9C62 20 57 26 51 28L63 32L50 37C57 40 62 46 61 56C55 48 49 47 44 48C39 50 40 55 43 60C24 56 16 38 2 32Z"/><path class="b" d="M13 32C25 28 31 18 41 20C39 27 45 30 51 32C44 35 41 38 42 45C31 46 25 36 13 32Z"/><path class="c" d="M23 32L36 27L42 32L36 37Z"/>',
pique:'<path class="a" d="M62 2L50 40L28 56L6 60L8 38L24 14Z"/><path class="b" d="M62 2L24 14L8 38L32 33Z"/><path class="c" d="M62 2L32 33L50 40Z"/><path class="a" d="M50 46L60 44L56 60L46 56Z"/>',
mur:'<path class="a" d="M2 61V32L12 18L23 32V61ZM20 61V20L33 3L46 20V61ZM43 61V34L53 22L62 34V61Z"/><path class="b" d="M12 18L2 32V61H11ZM33 3L20 20V61H31ZM53 22L43 34V61H52Z"/><path class="c" d="M33 3L20 20L31 26ZM12 18L2 32L11 36ZM53 22L43 34L52 38Z"/>',
eclair:'<path class="a" d="M36 1L8 37H26L17 63L56 25H37L51 1Z"/><path class="b" d="M37 7L18 32H34L28 49L44 30H29L42 7Z"/>',
orbe:'<circle class="a" cx="32" cy="32" r="19"/><circle class="b" cx="29" cy="28" r="11"/><path class="c" d="M31 18L22 31H29L26 40L38 27H31L35 18Z"/><path class="sa" d="M10 22L3 17L8 13L4 5M54 42L61 47L56 51L60 59M42 10L47 3L51 8L59 4M22 54L17 61L13 56L5 60"/>',
onde:'<path class="sa" d="M42 5Q66 32 42 59"/><path class="sb" d="M26 13Q43 32 26 51"/><path class="sc" d="M11 22Q20 32 11 42"/>',
puits:'<path class="sa" d="M61 32A29 29 0 1 1 32 3"/><path class="sb" d="M50 32A18 18 0 1 1 32 14"/><circle class="c" cx="32" cy="32" r="8"/><path class="a" d="M30 -4L44 4L30 13Z"/>',
frappe:'<path class="a" d="M60 3L56 24L27 48L17 38L40 8Z"/><path class="b" d="M60 3L40 8L17 38L22 43Z"/><path class="sa" d="M10 35L29 54M19 45L6 58"/>',
dash:'<path class="a" d="M30 8H46L62 32L46 56H30L46 32Z"/><path class="b" d="M12 8H25L41 32L25 56H12L27 32Z"/><path class="sc" d="M2 22H10M2 42H10"/>',
parade:'<path class="a" d="M8 8L32 2L56 8V30C56 46 46 56 32 62C18 56 8 46 8 30Z"/><path class="b" d="M32 2L8 8V30C8 46 18 56 32 62Z"/><path class="sc" d="M20 32L29 41L46 21"/>',
ricochet:'<path class="sb" d="M4 6L24 44L44 16"/><path class="a" d="M58 -2L55 21L37 9Z"/><path class="sa" d="M4 56H60"/><circle class="c" cx="24" cy="44" r="6"/>',
meche:'<circle class="a" cx="26" cy="40" r="21"/><circle class="b" cx="20" cy="34" r="8"/><path class="sa" d="M38 22C42 12 48 12 52 16"/><path class="c" d="M54 2L57 11L64 13L57 18L55 26L50 18L43 15L51 11Z"/>',
toutourien:'<path class="a" d="M32 2A30 30 0 0 0 32 62L26 44L36 34L25 24Z"/><path class="b" d="M38 3A30 30 0 0 1 38 61L33 45L44 33L32 23Z"/>',
sangsue:'<path class="a" d="M32 1C44 18 54 28 54 41A22 22 0 0 1 10 41C10 28 20 18 32 1Z"/><path class="b" d="M32 1C20 18 10 28 10 41A22 22 0 0 0 18 58C16 40 26 22 32 1Z"/><path class="sc" d="M34 32V52M24 42H44"/>',
echo:'<circle class="a" cx="44" cy="32" r="18"/><path class="b" d="M28 14A18 18 0 0 0 28 50A24 24 0 0 1 28 14Z"/><path class="c" d="M14 17A16 16 0 0 0 14 47A22 22 0 0 1 14 17Z"/>',
grappin:'<path class="sa" d="M56 4L30 30"/><path class="sb" d="M30 30C40 44 28 60 14 54C4 50 4 38 10 32"/><path class="a" d="M2 38L12 22L20 38Z"/><circle class="c" cx="56" cy="6" r="6"/>',
echange:'<path class="a" d="M4 24C10 8 30 2 44 12L50 4L56 28L32 26L39 19C28 13 16 16 12 26Z"/><path class="b" d="M60 40C54 56 34 62 20 52L14 60L8 36L32 38L25 45C36 51 48 48 52 38Z"/>',
cac:'<path class="a" d="M60 3L56 18L28 44L20 36L46 8Z"/><path class="b" d="M4 3L8 18L36 44L44 36L18 8Z"/><path class="sa" d="M14 36L30 52M20 46L9 58M50 36L34 52M44 46L55 58"/>',
relais:'<circle class="a" cx="13" cy="45" r="12"/><path class="sb" d="M20 34L30 20"/><path class="a" d="M38 -1L22 20H34L28 36L52 12H39L46 -1Z"/><circle class="c" cx="53" cy="50" r="7"/><path class="sb" d="M44 30L50 40"/>'};
const TX={bas:['Stick : choisir','Valider','Retour']};
const DIR={
A:{n:'La lame',p:'Tout ce que tu vises devient une épée : l’acier sort de la garde, et la garde est à ta couleur, comme dans le jeu.'},
B:{n:'L’anneau',p:'Aucun panneau. Ce que tu vises est posé au sol dans ton anneau, le même que sous ton perso.'},
C:{n:'Le sort',p:'Tout est calme et noir. Ce que tu vises prend feu, gèle ou claque, avec la magie peinte du jeu.'}};
const ECR=['Titre','Lobby','La partie','Ton arme','Tes cartes','Combat','Pause','Podium','Planche'];
