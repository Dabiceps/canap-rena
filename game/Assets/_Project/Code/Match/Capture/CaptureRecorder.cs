using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using CanapRena.Core.Augmentations;
using CanapRena.Gameplay;
using CanapRena.Match.Demo;
using UnityEngine;

namespace CanapRena.Match.Capture
{
    /// <summary>
    /// In-engine QA capture (tools-dev, J1 pass 5). Created only when the player is launched with -capture
    /// (or -quitAfter, which then only quits). Writes shot_0001.png... and events.log in the -capture folder:
    /// the engine photographs itself, so nothing depends on the desktop or the monitor.
    ///   -capture &lt;folder&gt;  -captureEvery &lt;s&gt; (default 5)  -quitAfter &lt;s&gt;
    /// Log lines: "[CAP] t=12.4 phase Active->RoundEnd round=1", "roundWon", "card", "trigger", "warn", "summary".
    /// Same lines go to Player.log. Never active under -nographics. Reads MatchHost's public events only.
    /// </summary>
    public sealed class CaptureRecorder : MonoBehaviour
    {
        const int Width = 1280;
        const int Height = 720;
        const string Prefix = "[CAP] ";

        MatchHost _host;
        GameplayWorldHost _world;
        StreamWriter _writer;
        string _folder;
        bool _graphics;
        float _every;
        float _quitAfter;
        float _t0;
        float _nextShot;
        float _nextSearch;
        int _shots;
        int _roundsPlayed;
        bool _finished;
        bool _fellBack;
        RoundPhase _lastPhase = RoundPhase.Idle;
        bool _phaseSeen;
        RenderTexture _rt;
        Texture2D _tex;
        readonly Dictionary<string, int> _triggers = new Dictionary<string, int>();
        readonly Dictionary<string, int> _cards = new Dictionary<string, int>();
        readonly List<int> _playerIds = new List<int>();
        readonly Dictionary<int, int> _wins = new Dictionary<int, int>();
        readonly StringBuilder _sb = new StringBuilder(256);
        readonly StringBuilder _sb2 = new StringBuilder(64); // ScoreText must not clobber _sb (summary, draft lines)

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            // LaunchOptions.Parse ran in BeforeSceneLoad.
            if (LaunchOptions.CaptureFolder == null && LaunchOptions.QuitAfter <= 0f) return;
            var go = new GameObject("CaptureRecorder");
            DontDestroyOnLoad(go);
            go.AddComponent<CaptureRecorder>();
        }

        void Awake()
        {
            _every = LaunchOptions.CaptureEvery;
            _quitAfter = LaunchOptions.QuitAfter;
            _t0 = Time.realtimeSinceStartup;
            _nextShot = _every;
            bool noGraphics = Application.isBatchMode && SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null;
            _graphics = !noGraphics;

            if (LaunchOptions.CaptureFolder != null)
            {
                try
                {
                    _folder = Path.GetFullPath(LaunchOptions.CaptureFolder);
                    Directory.CreateDirectory(_folder);
                    _writer = new StreamWriter(Path.Combine(_folder, "events.log"), false, new UTF8Encoding(false)) { AutoFlush = true };
                }
                catch (Exception e)
                {
                    Debug.LogError(Prefix + "cannot open the capture folder: " + e.Message);
                    _folder = null;
                }
                Log("start every=" + _every.ToString("0.#", CultureInfo.InvariantCulture)
                    + " quitAfter=" + _quitAfter.ToString("0.#", CultureInfo.InvariantCulture)
                    + " graphics=" + (_graphics ? "yes" : "no"));
            }
        }

        float Now => Time.realtimeSinceStartup - _t0;

        void Log(string message)
        {
            string line = Prefix + "t=" + Now.ToString("0.0", CultureInfo.InvariantCulture) + " " + message;
            Debug.Log(line);
            if (_writer != null) _writer.WriteLine(line);
        }

        void Update()
        {
            if (_finished) return;
            if (_host == null) TryBind();
            else PollPhase();

            if (_folder != null && _graphics && Now >= _nextShot)
            {
                _nextShot += _every;
                if (_nextShot <= Now) _nextShot = Now + _every;
                TakeShot();
            }
            if (_quitAfter > 0f && Now >= _quitAfter) Finish();
        }

        // The match host lives in the scene: look for it twice a second until it is there.
        void TryBind()
        {
            if (Now < _nextSearch) return;
            _nextSearch = Now + 0.5f;
            _host = FindAnyObjectByType<MatchHost>();
            if (_host == null) return;
            _host.RoundEventRaised += OnRoundEvent;
            _world = FindAnyObjectByType<GameplayWorldHost>();
            if (_world != null)
            {
                _world.AugmentationTriggered += OnTriggered;
                _world.AugmentationAcquired += OnAcquired;
            }
            Log("bound to MatchHost");
        }

        void PollPhase()
        {
            var round = _host.Round;
            if (round == null) return;
            var phase = round.Phase;
            if (_phaseSeen && phase == _lastPhase) return;
            if (_phaseSeen) Log("phase " + _lastPhase + "->" + phase + " round=" + round.RoundNumber);
            else Log("phase " + phase + " round=" + round.RoundNumber);
            _phaseSeen = true;
            _lastPhase = phase;
        }

        void OnRoundEvent(RoundEvent e)
        {
            switch (e.Kind)
            {
                case RoundEventKind.RoundWon:
                    _roundsPlayed++;
                    _wins.TryGetValue(e.PlayerId, out int w);
                    _wins[e.PlayerId] = w + 1;
                    Log("roundWon round=" + e.Round + " player=" + e.PlayerId + " score=" + ScoreText());
                    break;
                case RoundEventKind.RoundDrawn:
                    _roundsPlayed++;
                    Log("roundDrawn round=" + e.Round + " score=" + ScoreText());
                    break;
                case RoundEventKind.MatchWon:
                    Log("matchWon round=" + e.Round + " player=" + e.PlayerId + " score=" + ScoreText());
                    break;
                case RoundEventKind.SuddenDeathStarted:
                    Log("suddenDeath round=" + e.Round);
                    break;
                case RoundEventKind.DraftOpened:
                    LogDraft(e.Round);
                    break;
            }
        }

        // The 3 cards of each player, readable from the public RoundController.GetDraft.
        void LogDraft(int round)
        {
            var rc = _host != null ? _host.Round : null;
            if (rc == null) return;
            RefreshPlayers();
            for (int i = 0; i < _playerIds.Count; i++)
            {
                var draft = rc.GetDraft(_playerIds[i]);
                if (draft == null) continue;
                _sb.Clear();
                for (int c = 0; c < draft.Cards.Count; c++)
                {
                    if (c > 0) _sb.Append(',');
                    _sb.Append(draft.Cards[c].id);
                }
                Log("draft round=" + round + " player=" + _playerIds[i] + " cards=" + _sb);
            }
        }

        void OnAcquired(AugmentationAcquiredEvent e)
        {
            _cards.TryGetValue(e.AugmentationId, out int n);
            _cards[e.AugmentationId] = n + 1;
            Log("card player=" + e.OwnerId + " id=" + e.AugmentationId + " level=" + e.Level);
        }

        void OnTriggered(AugmentationTriggeredEvent e)
        {
            _triggers.TryGetValue(e.AugmentationId, out int n);
            n++;
            _triggers[e.AugmentationId] = n;
            if (n == 1 || n == 10 || n == 100 || n == 1000 || n == 10000)
                Log("trigger id=" + e.AugmentationId + " count=" + n);
        }

        void RefreshPlayers()
        {
            _playerIds.Clear();
            var agents = FindObjectsByType<PlayerAgent>(FindObjectsSortMode.None);
            for (int i = 0; i < agents.Length; i++)
                if (agents[i].Simulation != null) _playerIds.Add(agents[i].Simulation.Id);
            _playerIds.Sort();
        }

        string ScoreText()
        {
            RefreshPlayers();
            var round = _host != null ? _host.Round : null;
            _sb2.Clear();
            for (int i = 0; i < _playerIds.Count; i++)
            {
                if (i > 0) _sb2.Append('-');
                _sb2.Append(round != null ? round.GetScore(_playerIds[i]) : 0);
            }
            return _sb2.ToString();
        }

        // --- screenshots -------------------------------------------------------------------------------------

        // Where every player is at each shot: tells a frozen picture from a frozen match.
        void LogPositions()
        {
            var agents = FindObjectsByType<PlayerAgent>(FindObjectsSortMode.InstanceID);
            _sb2.Clear();
            for (int i = 0; i < agents.Length; i++)
            {
                var s = agents[i].Simulation;
                if (s == null) continue;
                if (_sb2.Length > 0) _sb2.Append(' ');
                _sb2.Append('p').Append(s.Id).Append("=(").Append(s.Position.x.ToString("0.0", CultureInfo.InvariantCulture)).Append(',')
                    .Append(s.Position.z.ToString("0.0", CultureInfo.InvariantCulture)).Append(") hp=").Append(s.Health.ToString("0", CultureInfo.InvariantCulture));
            }
            Log("shot " + _shots + " " + _sb2);
        }

        void TakeShot()
        {
            string path = Path.Combine(_folder, "shot_" + (++_shots).ToString("0000") + ".png");
            LogPositions();
            if (_fellBack) { Fallback(path); return; }
            try
            {
                var cam = Camera.main;
                if (cam == null)
                {
                    var all = Camera.allCameras;
                    if (all.Length > 0) cam = all[0];
                }
                if (cam == null) { Log("warn no camera, shot skipped"); return; }
                if (_rt == null)
                {
                    _rt = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32) { name = "CaptureRT" };
                    _tex = new Texture2D(Width, Height, TextureFormat.RGB24, false);
                }
                var prevTarget = cam.targetTexture;
                var prevActive = RenderTexture.active;
                cam.targetTexture = _rt;
                cam.Render();
                cam.targetTexture = prevTarget;
                RenderTexture.active = _rt;
                _tex.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                _tex.Apply(false);
                RenderTexture.active = prevActive;
                if (LooksBlack(_tex))
                {
                    Log("warn render texture is black, falling back to ScreenCapture");
                    _fellBack = true;
                    Fallback(path);
                    return;
                }
                File.WriteAllBytes(path, _tex.EncodeToPNG());
            }
            catch (Exception ex)
            {
                Log("warn render texture failed (" + ex.GetType().Name + ": " + ex.Message + "), falling back to ScreenCapture");
                _fellBack = true;
                Fallback(path);
            }
        }

        void Fallback(string path) => ScreenCapture.CaptureScreenshot(path);

        // 64 samples on a grid: a frame where every sample is almost black is a failed render.
        static bool LooksBlack(Texture2D t)
        {
            for (int y = 0; y < 8; y++)
                for (int x = 0; x < 8; x++)
                {
                    var c = t.GetPixel((x * 2 + 1) * Width / 16, (y * 2 + 1) * Height / 16);
                    if (c.r + c.g + c.b > 0.03f) return false;
                }
            return true;
        }

        // --- end ---------------------------------------------------------------------------------------------

        void Finish()
        {
            if (_finished) return;
            _finished = true;
            WriteSummary();
            Application.Quit(0);
        }

        void OnApplicationQuit()
        {
            if (!_finished) { _finished = true; WriteSummary(); }
        }

        void OnDestroy()
        {
            if (_host != null) _host.RoundEventRaised -= OnRoundEvent;
            if (_world != null)
            {
                _world.AugmentationTriggered -= OnTriggered;
                _world.AugmentationAcquired -= OnAcquired;
            }
            if (_rt != null) _rt.Release();
        }

        void WriteSummary()
        {
            _sb.Clear();
            _sb.Append("summary rounds=").Append(_roundsPlayed).Append(" shots=").Append(_shots);
            _sb.Append(" score=").Append(_host != null ? ScoreText() : "?");
            _sb.Append(" cards=").Append(Join(_cards));
            _sb.Append(" triggers=").Append(Join(_triggers));
            Log(_sb.ToString());
            if (_writer != null)
            {
                _writer.Flush();
                _writer.Dispose();
                _writer = null;
            }
        }

        static string Join(Dictionary<string, int> d)
        {
            if (d.Count == 0) return "none";
            var keys = new List<string>(d.Keys);
            keys.Sort(StringComparer.Ordinal);
            var s = new StringBuilder();
            for (int i = 0; i < keys.Count; i++)
            {
                if (i > 0) s.Append(',');
                s.Append(keys[i]).Append(':').Append(d[keys[i]]);
            }
            return s.ToString();
        }
    }
}
