namespace CanapRena.Core.Augmentations
{
    /// <summary>
    /// The single effect interface. A new effect = one [Serializable] class implementing this, in one file.
    /// Effects are shared data inside the ScriptableObject: keep them stateless, put state in the context or the world.
    /// </summary>
    public interface IAugmentationEffect
    {
        void Execute(EffectContext context);
    }
}
