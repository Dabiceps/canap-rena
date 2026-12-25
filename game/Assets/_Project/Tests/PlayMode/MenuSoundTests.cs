using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CanapRena.Core;
using CanapRena.Gameplay;
using CanapRena.Match;
using CanapRena.Match.Lobby;
using CanapRena.Presentation;
using CanapRena.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace CanapRena.Tests.PlayMode
{
    /// <summary>
    /// Logo, title, lobby, choices, vote and podium with four gamepads: each screen answers with its own sound, and somebody listens
    /// in the match scene. Silent: the listener is at zero. MENU_VIDEO = folder: writes the images and the moment of each sound.
    /// </summary>
    public class MenuSoundTests : MatchTestBase
    {
        protected override bool UseKit => true;
        protected override string CaptureFolder => null;

        readonly Gamepad[] _pads = new Gamepad[4];
        readonly HashSet<string> _heard = new HashSet<string>();
        readonly List<string> _log = new List<string>();
        readonly List<Task> _writes = new List<Task>();
        string _video;
        int _image;
        float _clock;
        MusicPlayer _music;

        [TearDown]
        public void Forget()
        {
            SfxPlayer.Started -= OnSound;
            foreach (var p in Object.FindObjectsByType<SfxPlayer>(FindObjectsSortMode.None)) Object.Destroy(p.gameObject);
            AudioListener.volume = CanapRena.Core.GameOptions.Heard(1f);
            if (_music != null) Object.Destroy(_music.gameObject);
            Time.timeScale = 1f;
            ScreenCut.Skip = false;
            MenuSession.Clear();
        }

        void OnSound(string clip, float volume, float delay)
        {
            _heard.Add(clip);
            _log.Add(string.Format(CultureInfo.InvariantCulture, "S {0} {1} {2:0.000} {3:0.000}", Time.frameCount, clip, volume, delay));
        }

        // One image, written with its own duration: the menus run in real time, so nothing is slowed down for the capture.
        IEnumerator Frame()
        {
            yield return null;
            var cam = Camera.main;
            if (_video == null || cam == null) yield break;
            if (Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Any(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay)) CanvasesToCamera(cam);
            var rt = RenderTexture.GetTemporary(1920, 1080, 24, RenderTextureFormat.ARGB32);
            var target = cam.targetTexture;
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = target;
            RenderTexture.active = rt;
            var tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
            RenderTexture.active = null;
            byte[] raw = tex.GetRawTextureData();
            Object.Destroy(tex);
            RenderTexture.ReleaseTemporary(rt);
            string path = Path.Combine(_video, $"{_image:00000}.jpg");
            _writes.Add(Task.Run(() => File.WriteAllBytes(path, ImageConversion.EncodeArrayToJPG(raw, GraphicsFormat.R8G8B8_SRGB, 1920, 1080, 0, 90))));
            _clock += Time.unscaledDeltaTime;
            _log.Add(string.Format(CultureInfo.InvariantCulture, "I {0} {1} {2:0.0000}", Time.frameCount, _image++, _clock));
        }

        IEnumerator Wait(float seconds)
        {
            for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) yield return Frame();
        }

        // Queued, so that several gamepads can press during the same image.
        IEnumerator Tap(ButtonControl button, float after = 0.25f)
        {
            Press(button, queueEventOnly: true);
            yield return Frame(); yield return Frame();
            Release(button, queueEventOnly: true);
            yield return Wait(after);
        }

        IEnumerator TapUntil(ButtonControl button, Func<bool> done)
        {
            for (int i = 0; i < 3 && !done(); i++)
            {
                yield return Tap(button, 0f);
                for (float end = Time.realtimeSinceStartup + 1.5f; !done() && Time.realtimeSinceStartup < end;) yield return Frame();
            }
            Assert.IsTrue(done(), "the menu must answer " + button.path);
        }

        // Each gamepad at its own pace: looks at a card or two, takes one, then puts it on the first action that accepts it.
        IEnumerator Choose(RoundController round, bool film)
        {
            var next = new float[4]; var count = new int[4]; var step = new DraftStep[4]; var held = new ButtonControl[4];
            for (int i = 0; i < 4; i++) next[i] = Time.realtimeSinceStartup + (film ? 0.7f + 0.23f * i : 0f);
            while (round.Phase == RoundPhase.Draft)
            {
                for (int i = 0; i < 4; i++)
                {
                    if (held[i] != null) { Release(held[i], queueEventOnly: true); held[i] = null; continue; }
                    var d = round.GetDraft(i);
                    bool where = d != null && (d.Step == DraftStep.Carrier || d.Step == DraftStep.SpellSlot);
                    if (d == null || (d.HasChosen && !where) || Time.realtimeSinceStartup < next[i]) continue;
                    var p = _pads[i];
                    if (d.Step != step[i]) { step[i] = d.Step; count[i] = 0; }
                    var tries = new[] { p.leftShoulder, p.buttonWest, p.buttonSouth, p.rightShoulder, p.leftTrigger, p.rightTrigger };
                    held[i] = where ? tries[count[i] % tries.Length] : count[i] % 3 < 1 + i % 2 ? p.dpad.right : p.buttonSouth;
                    count[i]++;
                    Press(held[i], queueEventOnly: true);
                    next[i] = Time.realtimeSinceStartup + (film ? 0.42f + 0.07f * i : 0.05f);
                }
                if (film) yield return Frame(); else yield return null;
            }
            for (int i = 0; i < 4; i++) if (held[i] != null) Release(held[i], queueEventOnly: true);
        }

        static void KillAllBut(int winner)
        {
            for (int i = 0; i < 4; i++)
                if (i != winner) GameplayWorldHost.Instance.World.DealDirectDamage(winner, i, 100000f, CanapRena.Core.Augmentations.AugTag.MELEE);
        }

        IEnumerator Until(RoundController round, RoundPhase phase, bool film)
        {
            for (float end = Time.realtimeSinceStartup + 60f; round.Phase != phase && Time.realtimeSinceStartup < end;) { if (film) yield return Frame(); else yield return null; }
            Assert.AreEqual(phase, round.Phase);
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator Menus_Choices_Vote_Podium_AnswerWithTheirOwnSound()
        {
            _video = Environment.GetEnvironmentVariable("MENU_VIDEO");
            if (string.IsNullOrEmpty(_video)) _video = null; else Directory.CreateDirectory(_video);
            AudioListener.volume = 0f;
            foreach (var old in Object.FindObjectsByType<SfxPlayer>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            yield return null;
            SfxPlayer.Started += OnSound;
            var sfx = new GameObject("SfxPlayer (test)").AddComponent<SfxPlayer>();
            Object.DontDestroyOnLoad(sfx.gameObject);
            var themes = new System.Collections.Generic.List<string>(); // the fight theme of each round
            _music = MusicPlayer.Create(Resources.Load<AudioClip>(GameOptions.MenuMusic), Resources.LoadAll<AudioClip>(GameOptions.FightMusic)); // -mute: the game makes none
            MatchSettings.KitEnabled = true;
            BootMenu.ResetIntro();
            for (int i = 0; i < 4; i++) _pads[i] = InputSystem.AddDevice<Gamepad>();
#if UNITY_EDITOR
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Boot.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
            var menu = Object.FindFirstObjectByType<BootMenu>();
            yield return Wait(2.2f);
            Assert.AreEqual(1, Listeners(), "the menu has its own listener");
            Assert.IsTrue(_music.MenuSource.volume > 0f && _music.FightSource.volume == 0f, "the menu theme alone");

            yield return TapUntil(_pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Title);
            yield return Wait(1f);
            yield return Tap(_pads[0].dpad.down);
            yield return Tap(_pads[0].dpad.down);
            yield return Tap(_pads[0].dpad.up);
            yield return Tap(_pads[0].dpad.down); // Jouer, En ligne, Options
            yield return TapUntil(_pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Options);
            yield return Wait(0.5f);
            yield return TapUntil(_pads[0].buttonEast, () => menu.Current == BootMenu.Page.Title);
            yield return Wait(0.4f);
            yield return Tap(_pads[0].dpad.up);
            yield return Tap(_pads[0].dpad.up);
            yield return TapUntil(_pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Lobby);
            yield return Wait(0.5f);
            for (int i = 0; i < 4; i++) { int n = i; yield return TapUntil(_pads[i].buttonSouth, () => menu.Lobby.Decor.Stage.HeroCount > n); yield return Wait(0.4f); }
            MatchSettings.MapId = "RUE";
            MatchSettings.TargetScore = 3; // read by the settings page
            yield return TapUntil(_pads[0].startButton, () => menu.Current == BootMenu.Page.Setup);
            yield return Wait(0.6f);
            yield return TapUntil(_pads[0].startButton, () => menu.Current == BootMenu.Page.Loading);
            MatchHost host = null;
            for (float end = Time.realtimeSinceStartup + 60f; (host == null || host.Round == null || host.Round.Phase == RoundPhase.Idle) && Time.realtimeSinceStartup < end;) { yield return Frame(); host = Object.FindFirstObjectByType<MatchHost>(); }
            Assert.IsNotNull(host);
            var round = host.Round;
            Assert.AreEqual(1, Listeners(), "the match scene has no listener of its own: the player of sounds listens, or the match is silent");

            Assert.IsFalse(_heard.Contains("chute"), "nobody falls while the match is being set up");

            // round 1 on film: weapon, spell, countdown, a few blows; then the score
            if (round.Phase == RoundPhase.Draft) yield return Choose(round, true);
            yield return Until(round, RoundPhase.Active, true);
            yield return Wait(0.5f);
            Assert.IsTrue(_music.FightSource.volume > 0f && _music.MenuSource.volume == 0f, "the fight theme alone");
            themes.Add(_music.FightSource.clip.name);
            yield return TapUntil(_pads[2].startButton, () => Time.timeScale == 0f);
            yield return Wait(0.7f);
            yield return TapUntil(_pads[2].buttonEast, () => Time.timeScale == 1f);
            yield return Wait(0.5f);
            yield return Tap(_pads[0].buttonWest, 0.3f);
            for (int i = 0; i < 4; i++)
            {
                GameplayWorldHost.Instance.World.DealDirectDamage((i + 1) % 4, i, 5f, CanapRena.Core.Augmentations.AugTag.MELEE);
                yield return Wait(0.35f);
            }
            KillAllBut(1);
            yield return Until(round, RoundPhase.RoundEnd, true);
            yield return Wait(1.8f);

            // rounds 2 and 3 off film: player 0 wins both and takes the crown
            for (int r = 0; r < 2; r++)
            {
                for (float end = Time.realtimeSinceStartup + 90f; round.Phase != RoundPhase.Active && Time.realtimeSinceStartup < end;)
                {
                    Time.timeScale = 4f;
                    if (round.Phase == RoundPhase.Draft) yield return Choose(round, false); else yield return null;
                }
                Time.timeScale = 1f;
                themes.Add(_music.FightSource.clip.name);
                KillAllBut(0);
                yield return Until(round, RoundPhase.RoundEnd, false);
            }
            Assert.AreEqual(0, round.CrownHolder, "two wins in a row: the crown");
            yield return Until(round, RoundPhase.Vote, false);
            yield return Wait(0.6f);
            yield return Tap(_pads[1].dpad.right);
            yield return Tap(_pads[2].dpad.right);
            yield return TapUntil(_pads[1].buttonSouth, () => round.GetVoteOf(1) >= 0 || round.Phase != RoundPhase.Vote);
            yield return Tap(_pads[3].buttonSouth);
            yield return Tap(_pads[2].buttonSouth);
            for (float end = Time.realtimeSinceStartup + 20f; round.Phase == RoundPhase.Vote && Time.realtimeSinceStartup < end;) yield return Frame();
            if (round.Phase == RoundPhase.Draft) yield return Choose(round, true);
            yield return Until(round, RoundPhase.Active, false);
            yield return Wait(0.5f);
            themes.Add(_music.FightSource.clip.name);
            KillAllBut(0);
            yield return Until(round, RoundPhase.MatchEnd, true);
            yield return Wait(3f);
            Assert.IsTrue(_music.MenuSource.volume > 0f && _music.FightSource.volume == 0f, "the calm theme comes back on the podium");
            Debug.Log("[Music] rounds: " + string.Join(", ", themes));
            Assert.AreEqual(4, themes.Count);
            for (int i = 1; i < themes.Count; i++) Assert.AreNotEqual(themes[i - 1], themes[i], "never the same theme twice in a row");
            Task.WaitAll(_writes.ToArray());
            if (_video != null) File.WriteAllLines(Path.Combine(_video, "journal.txt"), _log);
            Debug.Log("[MenuSound] heard: " + string.Join(" ", _heard.OrderBy(n => n)));

            foreach (string name in new[] { "logo_arrivee", "logo_coupe", "ui_valider", "ui_retour", "ui_entree", "ui_pret", "ui_lancement", "ui_pause", "ui_choisie", "ui_pose",
                "ui_vote", "ui_resultat", "ui_score", "ui_podium", "compte", "depart" })
                Assert.IsTrue(_heard.Contains(name), name + " was never heard");
            Assert.GreaterOrEqual(_heard.Count(n => n.StartsWith("corps_")), 2, "the body has variants");
            Assert.GreaterOrEqual(_heard.Count(n => n.StartsWith("ui_lame")), 2, "the move has variants");
            Assert.GreaterOrEqual(_heard.Count(n => n.StartsWith("ui_carte")), 2, "the aim has variants");
            yield return Unload();
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator Logo_IceFireAndLightning_EachRingWithTheirImage_AtTheLaunchAndBackOnTheTitle()
        {
            AudioListener.volume = 0f; ScreenCut.Skip = true; BootMenu.ResetIntro();
            foreach (var old in Object.FindObjectsByType<SfxPlayer>(FindObjectsSortMode.None)) Object.Destroy(old.gameObject);
            yield return null;
            var sfx = new GameObject("SfxPlayer (test)").AddComponent<SfxPlayer>();
            Object.DontDestroyOnLoad(sfx.gameObject);
            _pads[0] = InputSystem.AddDevice<Gamepad>();
            BootMenu menu = null;
            var rung = new List<(string clip, float volume, float at)>();
            void Note(string clip, float volume, float delay)
            {
                if (clip.StartsWith("logo_")) rung.Add((clip, volume, (menu != null ? menu : menu = Object.FindFirstObjectByType<BootMenu>()).Logo.Time01 + delay));
            }
            SfxPlayer.Started += Note;
            try
            {
                foreach (bool launch in new[] { true, false })
                {
                    rung.Clear(); menu = null;
#if UNITY_EDITOR
                    yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/_Project/Scenes/Boot.unity", new UnityEngine.SceneManagement.LoadSceneParameters(UnityEngine.SceneManagement.LoadSceneMode.Single));
#endif
                    yield return null;
                    menu = Object.FindFirstObjectByType<BootMenu>();
                    Assert.AreEqual(launch ? BootMenu.Page.Intro : BootMenu.Page.Title, menu.Current);
                    var expected = launch
                        ? new[] { ("logo_arrivee", 0f), ("logo_coupe", 0.8f), ("logo_glace", 0.9f), ("logo_feu", 3.9f), ("logo_foudre", 6.9f) }
                        : new[] { ("logo_feu", 3.9f), ("logo_foudre", 6.9f), ("logo_glace", 9.9f) };
                    foreach (var (_, at) in expected)
                    {
                        if (at > 3f) menu.Logo.SeekTo(at - 0.2f); // the calm between two elements is skipped
                        for (float end = Time.realtimeSinceStartup + 10f; menu.Logo.Time01 < at + 0.3f && Time.realtimeSinceStartup < end;) yield return null;
                    }
                    Debug.Log($"[LogoSound] {(launch ? "launch" : "title")}: " + string.Join(", ", rung.Select(r => string.Format(CultureInfo.InvariantCulture, "{0} {1:0.000} s x{2:0.00}", r.clip, r.at, r.volume))));
                    CollectionAssert.AreEqual(expected.Select(e => e.Item1).ToArray(), rung.Select(r => r.clip).ToArray(), "each one once, in the order of the images");
                    for (int i = 0; i < expected.Length; i++) Assert.That(rung[i].at, Is.InRange(expected[i].Item2, expected[i].Item2 + 0.051f), rung[i].clip + " starts with its image"); // one step of the logo at most
                    var elements = rung.Where(r => r.clip != "logo_arrivee" && r.clip != "logo_coupe").ToArray();
                    foreach (var r in elements) Assert.AreEqual(elements[0].volume, r.volume, 1e-4f, "the three elements at the same volume");
                    if (launch) yield return TapUntil(_pads[0].buttonSouth, () => menu.Current == BootMenu.Page.Title); // the intro is seen: next time, straight to the title
                }
            }
            finally { SfxPlayer.Started -= Note; }
            yield return Unload();
        }

        static int Listeners() => Object.FindObjectsByType<AudioListener>(FindObjectsInactive.Exclude, FindObjectsSortMode.None).Count(l => l.enabled);
    }
}
