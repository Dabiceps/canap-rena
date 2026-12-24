# Steamworks.NET 2025.165.0 dans Respell

Source : https://github.com/rlabrecque/Steamworks.NET (licence MIT, voir `LICENSE.md`). Paquet `.unitypackage` de la version, sha256 `96af00810e33199ea251715ed1a6318c4a5ee17ff519c66ee359f118b2ab466c`.

Gardé : `Runtime` et `Plugins/steam_api64.dll` (Windows 64 bits, bibliothèque de Valve).

Retiré :
- `Editor` : écrit `steam_appid.txt` et un symbole dans les réglages du projet. Le jeu donne son numéro lui-même.
- `SteamManager.cs` : démarre Steam avec le jeu. Chez nous, Steam ne démarre que si on ouvre le jeu en ligne.
- Linux, macOS, Android, Windows 32 bits.

Changé : l'asmdef (Windows 64 bits et éditeur seulement, jamais référencé tout seul) et les plateformes de la DLL. Seul `CanapRena.Net.Steam` s'en sert.
