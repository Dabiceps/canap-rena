using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>Runtime materials cloned from the engine's default primitive material, one per colour (shared, never per object).</summary>
    public static class FxMaterials
    {
        static Material _template;
        static readonly Dictionary<uint, Material> Cache = new Dictionary<uint, Material>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset()
        {
            _template = null;
            Cache.Clear();
        }

        public static Material Get(Color color)
        {
            Color32 c = color;
            uint key = ((uint)c.r << 24) | ((uint)c.g << 16) | ((uint)c.b << 8) | c.a;
            if (Cache.TryGetValue(key, out var m) && m != null) return m;
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            m = lit != null ? new Material(lit) : new Material(Template());
            m.name = "Fx_" + key.ToString("X8");
            m.color = color;
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", color);
            Cache[key] = m;
            return m;
        }

        static Material Template()
        {
            if (_template != null) return _template;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _template = go.GetComponent<Renderer>().sharedMaterial;
            if (Application.isPlaying) Object.Destroy(go); else Object.DestroyImmediate(go);
            return _template;
        }
    }
}
