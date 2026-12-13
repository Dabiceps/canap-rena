using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// The project's resolution order, built from every ResolutionPhase asset (no list to maintain).
    /// Cached; invalidated by AugmentationRegistry.Discover(). Invalid assets (cycle...) log an error
    /// and fall back to the built-in default order.
    /// </summary>
    public static class ResolutionPhaseService
    {
        static ResolutionOrder _current;

        /// <summary>Last build error, null if the phase assets are valid.</summary>
        public static string LastError { get; private set; }

        public static ResolutionOrder Current => _current ?? (_current = Load());

        public static void Invalidate() => _current = null;

        static ResolutionOrder Load()
        {
            LastError = null;
            var assets = AssetDiscovery.FindAll<ResolutionPhase>();
            if (assets.Count == 0) return ResolutionOrder.CreateFallback();
            if (ResolutionOrder.TryBuild(assets, out var order, out string error)) return order;
            LastError = error;
            Debug.LogError("[ResolutionPhaseService] " + error + " Using the built-in default order.");
            return ResolutionOrder.CreateFallback();
        }
    }
}
