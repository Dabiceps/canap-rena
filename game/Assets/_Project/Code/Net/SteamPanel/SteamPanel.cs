using System.Collections.Generic;
using CanapRena.Match.Lobby;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CanapRena.Net.SteamPanel
{
    /// <summary>
    /// A bare test panel for the online game, on F1, until the true "En ligne" screens: text and function keys, no style on purpose. It
    /// only speaks to OnlineDoor, as the screens do. To delete with its assembly the day they exist.
    /// </summary>
    public sealed class SteamPanel : MonoBehaviour
    {
        const int Width = 620, Line = 24;

        OnlineDoor _door;
        List<OnlineRoom> _rooms = new List<OnlineRoom>();
        List<MatchSetup.Map> _maps;
        readonly List<int[]> _setups = new List<int[]>();
        int _setup, _y;
        float _roomsAt;
        bool _shown;
        string _news = "";
        GUIStyle _text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Application.isBatchMode || OnlineDoor.Current == null) return;
            var go = new GameObject("SteamPanel");
            DontDestroyOnLoad(go);
            go.AddComponent<SteamPanel>();
        }

        void Awake()
        {
            _door = OnlineDoor.Current;
            _door.Failed += e => _news = Text(e);
            _door.News += (n, name) => _news = Text(n, name);
        }

        bool Playing => _door.State == OnlineState.Playing || _door.State == OnlineState.Loading;

        void Update()
        {
            var k = Keyboard.current;
            if (k == null || Playing) return;
            if (k.f1Key.wasPressedThisFrame) { _shown = !_shown; if (_shown) _news = _door.Open() ? "" : Text(_door.Error); }
            if (!_shown) return;
            if (_door.State == OnlineState.Outside) Outside(k);
            else if (_door.State == OnlineState.Lobby) InLobby(k);
            else if (k.f8Key.wasPressedThisFrame) _door.Leave();
        }

        void Outside(Keyboard k)
        {
            if (Time.unscaledTime > _roomsAt) { _roomsAt = Time.unscaledTime + 3f; _rooms = _door.FriendRooms(); }
            if (k.f2Key.wasPressedThisFrame) _door.Create(true, Devices);
            else if (k.f3Key.wasPressedThisFrame) _door.Create(false, Devices);
            else if (k.f4Key.wasPressedThisFrame) _door.JoinByCode(GUIUtility.systemCopyBuffer, Devices);
            else if (k.f5Key.wasPressedThisFrame && _rooms.Count > 0) _door.Join(_rooms[0].Id, Devices);
            else if (k.f6Key.wasPressedThisFrame) NextSetup();
        }

        void InLobby(Keyboard k)
        {
            if (k.f2Key.wasPressedThisFrame)
            {
                if (_door.IsHost) { if (!_door.Launch()) _news = "Il faut au moins deux joueurs, tous prêts."; }
                else foreach (var s in _door.Seats) if (s.LocalIndex == 0) _door.SetReady(!s.Ready);
            }
            else if (k.f3Key.wasPressedThisFrame) _door.CycleColor(0, 1);
            else if (k.f4Key.wasPressedThisFrame) { if (!_door.ShowInvite()) _news = "Steam ne peut pas s'afficher ici : donne le code (F5) à ton ami."; }
            else if (k.f5Key.wasPressedThisFrame) { GUIUtility.systemCopyBuffer = _door.Code; _news = "Code copié."; }
            else if (k.f6Key.wasPressedThisFrame) { NextSetup(); _door.SetDevices(Devices); }
            else if (k.f7Key.wasPressedThisFrame && _door.IsHost) NextMap();
            else if (k.f8Key.wasPressedThisFrame) _door.Leave();
        }

        void NextMap()
        {
            _maps = _maps ?? MatchSetup.LoadMaps();
            if (_maps.Count == 0) return;
            var o = _door.Options;
            o.MapId = _maps[(_maps.FindIndex(m => m.Id == o.MapId) + 1) % _maps.Count].Id;
            _door.SetOptions(o);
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

        static string Text(OnlineError e)
        {
            switch (e)
            {
                case OnlineError.SteamClosed: return "Ouvre Steam pour jouer en ligne, puis F1 deux fois.";
                case OnlineError.SteamSilent: return "Steam ne répond pas.";
                case OnlineError.OtherVersion: return "Vous n'avez pas la même version du jeu.";
                case OnlineError.Full: return "Cette partie est déjà pleine.";
                case OnlineError.MatchRunning: return "La partie a déjà commencé. Réessaie après le podium.";
                case OnlineError.NoAnswer: return "La partie ne répond pas. Elle est peut-être fermée.";
                case OnlineError.WrongCode: return "Aucune partie avec ce code.";
                case OnlineError.NotOurs: return "Ce n'est pas une partie de Respell.";
                case OnlineError.ConnectionLost: return "Connexion perdue.";
                case OnlineError.Unsupported: return "Le jeu en ligne ne marche pas sur ce PC.";
                default: return "";
            }
        }

        static string Text(OnlineNews n, string name)
        {
            switch (n)
            {
                case OnlineNews.Joined: return name + " est là.";
                case OnlineNews.PlayerLeft: return name + " a quitté la partie.";
                case OnlineNews.NewHost: return name + " est maintenant l'hôte.";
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
            if (_door.State == OnlineState.Entering) Write("Connexion…   F8 : annuler");
            else if (_door.State == OnlineState.Outside)
            {
                Write("F2 : créer une partie, amis seulement");
                Write("F3 : créer une partie privée");
                Write("F4 : rejoindre avec le code copié");
                Write(_rooms.Count == 0 ? "Aucun ami n'a de partie ouverte." : $"F5 : rejoindre {_rooms[0].Friend}" + (_rooms[0].SameVersion ? "" : " (autre version)"));
                Write("F6 : je joue avec " + Text(Devices));
            }
            else if (_door.State == OnlineState.Lobby) Lobby();
            _y += Line / 2;
            Write(_news);
        }

        void Lobby()
        {
            Write($"Code : {_door.Code}   {(_door.FriendsOnly ? "amis seulement" : "privée")}   carte : {_door.Options.MapId}");
            foreach (var seat in _door.Seats)
            {
                if (seat.Avatar != null) GUI.DrawTexture(new Rect(20, _y, Line - 2, Line - 2), seat.Avatar);
                Write($"      {seat.Name}   couleur {seat.Color + 1}   {(seat.IsHost ? "hôte" : seat.Ready ? "prêt" : "pas prêt")}");
            }
            Write(_door.IsHost ? "F2 : lancer   F7 : carte suivante" : "F2 : prêt / pas prêt");
            Write("F3 : couleur   F4 : inviter   F5 : copier le code");
            Write("F6 : je joue avec " + Text(Devices) + "   F8 : quitter");
        }

        void Write(string line) { GUI.Label(new Rect(20, _y, Width - 20, Line), line, _text); _y += Line; }
    }
}
