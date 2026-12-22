using System.Collections.Generic;
using CanapRena.Gameplay;
using CanapRena.MapArt;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>The arrows, the bolts and the discs in the air, with the models of the weapons. An object keeps its look until it is gone.</summary>
    sealed class WeaponFlight
    {
        sealed class Body { public GameObject Go; public string Key; public bool Seen; }

        readonly Transform _root;
        readonly Dictionary<int, Body> _live = new Dictionary<int, Body>();
        readonly Dictionary<string, Stack<Body>> _free = new Dictionary<string, Stack<Body>>();
        readonly List<int> _gone = new List<int>();

        public WeaponFlight(Transform root) { _root = root; }

        public void Begin() { foreach (var b in _live.Values) b.Seen = false; }

        /// <summary>Hides what was not drawn since Begin.</summary>
        public void End()
        {
            _gone.Clear();
            foreach (var pair in _live) if (!pair.Value.Seen) _gone.Add(pair.Key);
            foreach (int id in _gone)
            {
                var b = _live[id];
                _live.Remove(id);
                b.Go.SetActive(false);
                if (!_free.TryGetValue(b.Key, out var pool)) _free[b.Key] = pool = new Stack<Body>();
                pool.Push(b);
            }
        }

        /// <summary>True when the shot is an arrow or a bolt and was drawn.</summary>
        public bool Shot(ProjectileState p, WeaponDefinition weapon, Vector3 position, Vector3 direction)
        {
            bool known = _live.ContainsKey(p.Id);
            bool shot = weapon != null && (weapon.kind == WeaponKind.Bow || weapon.kind == WeaponKind.Crossbow);
            if (!known && !shot) return false;
            bool bow = shot && weapon.kind == WeaponKind.Bow;
            var t = Take(p.Id, p.OwnerId, bow ? WeaponModels.Bow : WeaponModels.Crossbow, bow ? WeaponModels.Arrow : WeaponModels.Bolt + "1");
            if (t == null) return false;
            t.SetPositionAndRotation(position, Facing(direction, Vector3.up));
            return true;
        }

        /// <summary>The disc spins flat in the air; planted, it stands on its edge in the ground.</summary>
        public bool Disc(DiscState d, Vector3 air, float time)
        {
            var t = Take(d.Id, d.OwnerId, WeaponModels.Disc, WeaponModels.Disc);
            if (t == null) return false;
            if (d.Phase == DiscPhase.Planted)
            {
                var dir = d.Direction.sqrMagnitude > 0.01f ? d.Direction.normalized : Vector3.forward;
                var down = (dir - Vector3.up).normalized;
                t.SetPositionAndRotation(d.Position + Vector3.up * 0.32f, Facing(down, Vector3.Cross(Vector3.Cross(down, Vector3.up), down)));
            }
            else t.SetPositionAndRotation(air, Quaternion.AngleAxis(time * 720f, Vector3.up) * Quaternion.Euler(90f, 0f, 0f));
            return true;
        }

        // The front of the models is -X, their upright axis +Y.
        static Quaternion Facing(Vector3 front, Vector3 up) => Quaternion.LookRotation(Vector3.Cross(-front, up), up);

        Transform Take(int id, int owner, string model, string part)
        {
            if (!_live.TryGetValue(id, out var b))
            {
                string key = part + owner;
                if (_free.TryGetValue(key, out var pool) && pool.Count > 0) b = pool.Pop();
                else
                {
                    var go = WeaponModels.CreateCentred(model, part, owner, _root);
                    if (go == null) return null;
                    b = new Body { Go = go, Key = key };
                }
                b.Go.SetActive(true);
                _live[id] = b;
            }
            b.Seen = true;
            return b.Go.transform;
        }
    }
}
