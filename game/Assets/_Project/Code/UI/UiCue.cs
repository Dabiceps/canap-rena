using System;

namespace CanapRena.UI
{
    /// <summary>What a menu or a choice screen has just done, for whoever wants to answer it (sound). The UI itself plays nothing.</summary>
    public enum Cue { Move, Confirm, Back, Refused, Join, Ready, Launch, LogoArrive, LogoCut, Pause, Aim, Choose, Place, Vote, VoteResult, LogoIce, LogoFire, LogoBolt }

    /// <summary>One-way signal of the menus. Raised by the code that reads the devices, so a bot or a timeout says nothing.</summary>
    public static class UiCue
    {
        public static event Action<Cue> Raised;
        public static void Raise(Cue cue) => Raised?.Invoke(cue);
    }
}
