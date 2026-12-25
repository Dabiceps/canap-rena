using CanapRena.Match.Lobby;
using CanapRena.Net.Game;
using CanapRena.Net.Steam;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace CanapRena.Net.Door
{
    /// <summary>Opens the door of the online game when the game starts and keeps it alive across the scenes. Steam starts at OnlineDoor.Open, never here.</summary>
    [DefaultExecutionOrder(-50)] // before OnlineGame
    public sealed class OnlineRunner : MonoBehaviour
    {
        SteamDoor _door;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (Application.isBatchMode) return; // tests and builds never touch the account of whoever runs them
            var go = new GameObject("OnlineRunner");
            DontDestroyOnLoad(go);
            go.AddComponent<OnlineRunner>();
        }

        void Awake()
        {
            // The same build on both sides: the version is the build itself.
            string version = Application.isEditor ? "editor " + Application.version : Application.buildGUID;
            OnlineDoor.Current = _door = new SteamDoor(StartSteam, version, (session, devices) => OnlineGame.Begin(session, devices), ShowMenu);
        }

        static ISteamWorld StartSteam(out OnlineError error)
        {
            var steam = SteamWorld.Open(out var trouble, out string detail);
            error = trouble == SteamTrouble.None ? OnlineError.None : trouble == SteamTrouble.NotRunning ? OnlineError.SteamClosed : OnlineError.SteamSilent;
            if (steam == null) Debug.LogWarning("[Steam] " + trouble + " " + detail);
            return steam;
        }

        static void ShowMenu()
        {
            MenuSession.Clear();
            if (Application.CanStreamedLevelBeLoaded(MenuSession.BootScene)) SceneManager.LoadScene(MenuSession.BootScene);
            else SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void Update() => _door.Update(Time.realtimeSinceStartupAsDouble);
        void OnApplicationQuit() => _door.Dispose();

        void OnDestroy()
        {
            _door.Dispose();
            if (OnlineDoor.Current == _door) OnlineDoor.Current = null;
        }
    }
}
