using CanapRena.MapArt;
using CanapRena.UI;
using UnityEngine;

namespace CanapRena.Match.Lobby
{
    /// <summary>Tells the menus how to build the hero of a seat: from its model and colour (the model of the hero will be replaced, and skins will come).</summary>
    static class MenuPuppets
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Register() => SeatStage.Spawn = Make;

        static GameObject Make(SeatLook look) => HeroBody.CreatePuppet(look.Model, look.Color, 0f);
    }
}
