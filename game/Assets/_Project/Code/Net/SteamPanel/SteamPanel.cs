using System.Collections.Generic;
using CanapRena.Match.Lobby;
using CanapRena.Net.Game;
using CanapRena.Net.Session;
using CanapRena.Net.Steam;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace CanapRena.Net.SteamPanel
{
    /// <summary>
    /// A bare test panel for Steam, on F1, until the true "En ligne" screens: text and function keys, no style on purpose. To delete with
    /// its assembly the day they exist. Steam starts at the first F1, never before.
    /// </summary>
    public sealed class SteamPanel : MonoBehaviour
    {
        const int Width = 620, Line = 24;

        SteamOnline _online;
        ISteamWorld _steam;
        OnlineGame _game;
        List<OpenGame> _friends = new List<OpenGame>();
        List<MatchSetup.Map> _maps;
        readonly List<int[]> _setups = new List<int[]>();
        int _setup, _y;
        float _friendsAt;
        bool _shown;
        string _news = "";
        GUIStyle _text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Application.isBatchMode) return;
            var go = new GameObject("SteamPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<SteamPanel>();
        }

        bool Playing => _online?.Session != null && (_online.Session.Phase == SessionPhase.Playing || _online.Session.Phase == SessionPhase.Loading);

        void Update()
        {
            _online?.Update(Time.realtimeSinceStartupAsDouble);
            var k = Keyboard.current;
            if (k == null || Playing) return;
            if (k.f1Key.wasPressedThisFrame) { _shown = !_shown; if (_shown && _online == null) OpenSteam(); }
            if (!_shown || _online == null) return;
            var s = _online.Session;
            if (s == null) Outside(k);
            else if (s.Phase == SessionPhase.Lobby) InLobby(k, s);
            else if (k.f8Key.wasPressedThisFrame) _online.Leave();
        }

        void OpenSteam()
        {
            var steam = SteamWorld.Open(out var trouble, out string detail);
            if (steam == null)
            {
                _news = (trouble == SteamTrouble.NotRunning ? "Ouvre Steam pour jouer en ligne, puis F1 deux fois." : "Steam ne répond pas.") + " " + detail;
                Debug.LogWarning("[Steam] " + trouble + " " + detail);
                return;
            }
            _steam = steam;
            // The same build on both sides: the version is the build itself.
            _online = new SteamOnline(steam, Application.isEditor ? "editor " + Application.version : Application.buildGUID);
            _online.Began += SessionBegan;
            _online.Ended += reason => { _news = Text(reason); BackToMenu(); };
            _online.Invited += lobby => { _shown = true; if (Playing) _news = "Invitation reçue : quitte d'abord la partie."; else _online.JoinLobby(lobby, Devices.Length); };
            _news = "";
        }

        void SessionBegan(NetSession session)
        {
            _news = "";
            if (_game != null) Destroy(_game.gameObject);
            _game = OnlineGame.Begin(session, Devices);
            session.BackInLobby += () => LoadMenu();
            session.Noticed += n => _news = Text(n);
        }

        void BackToMenu()
        {
            if (_game == null) return;
            bool inMatch = _game.Session.Recipe != null;
            Destroy(_game.gameObject);
            _game = null;
            if (inMatch) LoadMenu();
        }

        void LoadMenu()
        {
            _shown = true;
            MenuSession.Clear();
            if (Application.CanStreamedLevelBeLoaded(MenuSession.BootScene)) SceneManager.LoadScene(MenuSession.BootScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // ---- keys ----

        void Outside(Keyboard k)
        {
            if (Time.unscaledTime > _friendsAt) { _friendsAt = Time.unscaledTime + 3f; _friends = _online.FriendGames(); }
            if (k.f2Key.wasPressedThisFrame) _online.Create(true, Devices.Length);
            else if (k.f3Key.wasPressedThisFrame) _online.Create(false, Devices.Length);
            else if (k.f4Key.wasPressedThisFrame) _online.JoinByCode(GUIUtility.systemCopyBuffer, Devices.Length);
            else if (k.f5Key.wasPressedThisFrame && _friends.Count > 0) _online.JoinLobby(_friends[0].Lobby, Devices.Length);
            else if (k.f6Key.wasPressedThisFrame) NextSetup();
        }

        void InLobby(Keyboard k, NetSession s)
        {
            var me = s.Roster.Computers[s.LocalPeer];
            if (k.f2Key.wasPressedThisFrame)
            {
                if (!s.IsHost) s.SetReady(!me.Ready);
                else if (!s.Launch(System.Environment.TickCount)) _news = "Il faut au moins deux joueurs, tous prêts.";
            }
            else if (k.f3Key.wasPressedThisFrame) s.SetColor(0, s.Roster.Seats.Find(x => x.Peer == s.LocalPeer).Color + 1);
            else if (k.f4Key.wasPressedThisFrame) { if (!_online.ShowInvite()) _news = "Steam ne peut pas s'afficher ici : donne le code (F5) à ton ami."; }
            else if (k.f5Key.wasPressedThisFrame) { GUIUtility.systemCopyBuffer = _online.Code; _news = "Code copié."; }
            else if (k.f6Key.wasPressedThisFrame) { NextSetup(); _game.SetDevices(Devices); }
            else if (k.f7Key.wasPressedThisFrame && s.IsHost) NextMap(s);
            else if (k.f8Key.wasPressedThisFrame) _online.Leave();
        }

        void NextMap(NetSession s)
        {
            _maps = _maps ?? MatchSetup.LoadMaps();
            if (_maps.Count == 0) return;
            var o = s.Roster.Options;
            int at = _maps.FindIndex(m => m.Id == o.MapId);
            s.SetOptions(new LobbyOptions { MapId = _maps[(at + 1) % _maps.Count].Id, Bots = o.Bots, Events = o.Events, TargetScore = o.TargetScore });
        }

        int[] Devices { get { if (_setups.Count == 0) FindSetups(); return _setups[_setup % _setups.Count]; } }

        void NextSetup() { FindSetups(); _setup = (_setup + 1) % _setups.Count; }

        // Who plays on this computer: the keyboard, a gamepad, or several of them.
        void FindSetups()
        {
            _setups.Clear();
            _setups.Add(new[] { LobbyRoster.KeyboardDevice });
            var devices = new List<int>();
            foreach (var pad in Gamepad.all) if (devices.Count < 4) devices.Add(pad.deviceId);
            for (int n = 1; n <= devices.Count; n++) _setups.Add(devices.GetRange(0, n).ToArray());
            devices.Insert(0, LobbyRoster.KeyboardDevice);
            for (int n = 2; n <= devices.Count && n <= 4; n++) _setups.Add(devices.GetRange(0, n).ToArray());
        }

        // ---- text ----

        static string Text(CloseReason r)
        {
            switch (r)
            {
                case CloseReason.OtherVersion: return "Vous n'avez pas la même version du jeu.";
                case CloseReason.Full: return "Cette partie est déjà pleine.";
                case CloseReason.MatchRunning: return "La partie a déjà commencé. Réessaie après le podium.";
                case CloseReason.NoAnswer: return "La partie ne répond pas. Elle est peut-être fermée.";
                case CloseReason.WrongCode: return "Aucune partie avec ce code.";
                case CloseReason.NotOurs: return "Ce n'est pas une partie de Respell.";
                case CloseReason.ConnectionLost: return "Connexion perdue.";
                case CloseReason.Unsupported: return "Le jeu en ligne ne marche pas sur ce PC.";
                default: return "";
            }
        }

        static string Text(SessionNotice n)
        {
            switch (n.Kind)
            {
                case NoticeKind.Joined: return n.Name + " est là.";
                case NoticeKind.PlayerLeft: return n.Name + " a quitté la partie.";
                case NoticeKind.NewHost: return n.Name + " est maintenant l'hôte.";
                default: return "";
            }
        }

        static string Text(int[] devices)
        {
            int pads = 0;
            bool keyboard = false;
            foreach (int d in devices) if (d == LobbyRoster.KeyboardDevice) keyboard = true; else pads++;
            string p = pads == 0 ? "" : pads == 1 ? "1 manette" : pads + " manettes";
            return keyboard ? pads == 0 ? "clavier" : "clavier + " + p : p;
        }

        void OnGUI()
        {
            if (!_shown || Playing || Event.current.type != EventType.Repaint) return;
            _text = _text ?? new GUIStyle(GUI.skin.label) { fontSize = 16, richText = false };
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.DrawTexture(new Rect(10, 10, Width, Line * 15), Texture2D.whiteTexture);
            GUI.color = Color.white;
            _y = 18;
            Write("RESPELL EN LIGNE, ESSAI STEAM   (F1 : fermer)");
            var s = _online?.Session;
            if (_online == null) { }
            else if (_online.Entering || s != null && s.Phase == SessionPhase.Joining) Write("Connexion…   F8 : annuler");
            else if (s == null)
            {
                Write("F2 : créer une partie, amis seulement");
                Write("F3 : créer une partie privée");
                Write("F4 : rejoindre avec le code copié");
                Write(_friends.Count == 0 ? "Aucun ami n'a de partie ouverte." : $"F5 : rejoindre {_friends[0].Friend}" + (_friends[0].SameVersion ? "" : " (autre version)"));
                Write("F6 : je joue avec " + Text(Devices));
            }
            else Lobby(s);
            _y += Line / 2;
            Write(_news);
        }

        void Lobby(NetSession s)
        {
            Write($"Code : {_online.Code}   {(_online.FriendsOnly ? "amis seulement" : "privée")}   carte : {s.Roster.Options.MapId}");
            foreach (var seat in s.Roster.Seats)
            {
                var c = s.Roster.Computers[seat.Peer];
                var picture = _steam.Avatar(c.Id);
                if (picture != null) GUI.DrawTexture(new Rect(20, _y, Line - 2, Line - 2), picture);
                Write($"      {seat.Name}   couleur {seat.Color + 1}   {(seat.Peer == s.Roster.Host ? "hôte" : c.Ready ? "prêt" : "pas prêt")}");
            }
            Write(s.IsHost ? "F2 : lancer   F7 : carte suivante" : "F2 : prêt / pas prêt");
            Write("F3 : couleur   F4 : inviter   F5 : copier le code");
            Write("F6 : je joue avec " + Text(Devices) + "   F8 : quitter");
        }

        void Write(string line) { GUI.Label(new Rect(20, _y, Width - 20, Line), line, _text); _y += Line; }

        void OnApplicationQuit() { _online?.Dispose(); _online = null; }
        void OnDestroy() { _online?.Dispose(); _online = null; }
    }
}
