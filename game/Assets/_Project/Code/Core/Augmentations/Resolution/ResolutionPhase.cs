using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Core.Augmentations
{
    public enum PhaseDomain
    {
        /// <summary>Orders stat modifiers inside StatSheet.Get.</summary>
        Stat = 0,
        /// <summary>Orders the effects of different augmentations on a same trigger.</summary>
        Effect = 1,
    }

    /// <summary>
    /// A step of the resolution order, as data. Placing a category before or after another = creating
    /// a phase asset and filling its before/after lists, no code. The global order is a deterministic
    /// topological sort (ties broken by id, ordinal); cycles are refused (see ResolutionOrder).
    /// </summary>
    [CreateAssetMenu(menuName = "CanapRena/Augmentations/Resolution Phase", fileName = "PHASE_")]
    public sealed class ResolutionPhase : ScriptableObject
    {
        [Tooltip("Unique id. Also breaks ties between phases with no constraint between them (ordinal order).")]
        public string id;
        public PhaseDomain domain;
        [Tooltip("This phase resolves before these phases.")]
        public List<ResolutionPhase> before = new List<ResolutionPhase>();
        [Tooltip("This phase resolves after these phases.")]
        public List<ResolutionPhase> after = new List<ResolutionPhase>();
        [Header("Stat domain")]
        [Tooltip("How the modifiers of this phase combine with the running value: Add v += sum, PercentAdd v *= 1 + sum, Multiply v *= product.")]
        public StatOp statOp;
        [Tooltip("Default phase of its domain (and of its statOp for Stat): used by modifiers or categories that name no phase.")]
        public bool isDefault;
    }
}
