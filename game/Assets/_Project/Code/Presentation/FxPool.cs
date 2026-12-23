using CanapRena.Core;
using UnityEngine;

namespace CanapRena.Presentation
{
    /// <summary>
    /// The short effects of the game: fixed arrays of <see cref="FxSprite"/> moved here and drawn in two draw calls (what lies on the
    /// ground, what is in the air), plus three real lights. Built once, no allocation per frame. A full pool silently drops the new sprite.
    /// The recipes are in <see cref="CombatFx"/>; Burst, Flash and Ring are the simple ones for everybody.
    /// </summary>
    public sealed class FxPool
    {
        public const int AirCount = 640, GroundCount = 96, StainMax = 26, LightCount = 3;
        const int AirQuads = 1500, GroundQuads = 96, CrownQuads = 24;
        const float StainLift = 0.03f;

        struct Lamp { public Light L; public float Age, Life, Power; }

        readonly FxSprite[] _air = new FxSprite[AirCount], _ground = new FxSprite[GroundCount];
        readonly Lamp[] _lamps = new Lamp[LightCount];
        readonly FxBatch _airBatch, _groundBatch;
        int _airUsed, _groundUsed;
        uint _seed = 12345u;

        /// <summary>The floor the drops fall on. Null = they never land.</summary>
        public ITerrain Terrain;
        /// <summary>The quads of the air layer: the trails add theirs between Tick and Draw.</summary>
        public FxBatch Air => _airBatch;
        /// <summary>Sprites alive (tests, budget).</summary>
        public int Alive => _airUsed + _groundUsed;
        public int Stains { get; private set; }

        public FxPool(Transform parent)
        {
            _groundBatch = new FxBatch(parent, "FxGround", GroundQuads, 2990, -2f);
            _airBatch = new FxBatch(parent, "FxAir", AirQuads, 3050, 0f);
            for (int i = 0; i < LightCount; i++)
            {
                var l = new GameObject("FxLight" + i).AddComponent<Light>();
                l.transform.SetParent(parent, false);
                l.type = LightType.Point;
                l.shadows = LightShadows.None;
                l.enabled = false;
                _lamps[i].L = l;
            }
        }

        public void Dispose()
        {
            _groundBatch.Dispose();
            _airBatch.Dispose();
        }

        /// <summary>0 to 1.</summary>
        public float Rand()
        {
            _seed = _seed * 1664525u + 1013904223u;
            return (_seed >> 8) / 16777216f;
        }

        public float Rand(float from, float to) => from + (to - from) * Rand();

        /// <summary>A colour of the palette as the shader wants it: linear, times its strength.</summary>
        public static Vector3 Linear(Color c, float strength = 1f)
        {
            var l = c.linear;
            return new Vector3(l.r, l.g, l.b) * strength;
        }

        // ---- adding ----

        public void Add(in FxSprite s)
        {
            if (s.Life <= 0f) return;
            if (s.OnGround)
            {
                if (s.Shape == FxShape.Stain) MakeRoomForStain();
                if (_groundUsed < GroundCount) _ground[_groundUsed++] = s;
            }
            else if (_airUsed < AirCount) _air[_airUsed++] = s;
        }

        /// <summary>Too many stains: the oldest starts to vanish now.</summary>
        void MakeRoomForStain()
        {
            int oldest = -1, count = 0;
            for (int i = 0; i < _groundUsed; i++)
            {
                if (_ground[i].Shape != FxShape.Stain || _ground[i].Age > _ground[i].Life * 0.62f) continue;
                count++;
                if (oldest < 0 || _ground[i].Age > _ground[oldest].Age) oldest = i;
            }
            if (count >= StainMax) { _ground[oldest].Life = 3f; _ground[oldest].Age = 1.9f; }
        }

        /// <summary>A stain at this place, only where the floor is flat under it. False = no floor, an edge or a step.</summary>
        public bool AddStain(Vector3 at, Vector3 direction, float radius, float life, Vector3 fresh, Vector3 dry, float thrown)
        {
            if (Terrain == null || !Terrain.TryGetGroundHeight(at.x, at.z, out float y) || Mathf.Abs(y - at.y) > 0.35f) return false;
            float r = radius * 0.75f;
            if (!Flat(at.x - r, at.z, y) || !Flat(at.x + r, at.z, y) || !Flat(at.x, at.z - r, y) || !Flat(at.x, at.z + r, y)) return false;
            Add(new FxSprite
            {
                Shape = FxShape.Stain, Place = FxPlace.Flat, OnGround = true, Position = new Vector3(at.x, y + StainLift, at.z), Axis = direction,
                Life = life, Size = radius * 0.8f, SizeEnd = radius, Stretch = 1f + 0.35f * thrown, Color = fresh, Second = dry, Alpha = 0.9f, Lit = 1f, Param = thrown, Seed = Rand(),
            });
            return true;
        }

        bool Flat(float x, float z, float y) => Terrain.TryGetGroundHeight(x, z, out float h) && Mathf.Abs(h - y) < 0.05f;

        /// <summary>A short real light on the stones. The weakest one left gives its place.</summary>
        public void Light(Vector3 at, Color color, float power, float range, float life)
        {
            int best = 0;
            float weakest = float.MaxValue;
            for (int i = 0; i < LightCount; i++)
            {
                float left = _lamps[i].L.enabled ? _lamps[i].L.intensity : 0f;
                if (left < weakest) { weakest = left; best = i; }
            }
            ref var lamp = ref _lamps[best];
            lamp.Age = 0f; lamp.Life = life; lamp.Power = power;
            lamp.L.transform.position = at;
            lamp.L.color = color;
            lamp.L.range = range;
            lamp.L.intensity = power;
            lamp.L.enabled = true;
        }

        /// <summary>Glowing specks thrown all around.</summary>
        public void Burst(Vector3 pos, Color color, int count, float speed, float size, float life)
        {
            Vector3 c = Linear(color, 1.5f), hot = Vector3.Lerp(c, Vector3.one * 2f, 0.45f);
            for (int n = 0; n < count; n++)
            {
                var dir = new Vector3(Rand() * 2f - 1f, Rand() * 0.8f + 0.2f, Rand() * 2f - 1f).normalized;
                Add(new FxSprite
                {
                    Shape = FxShape.Spark, Place = FxPlace.Along, Position = pos + dir * (size * 0.6f), Velocity = dir * (speed * (0.5f + Rand())), Gravity = 6f, Drag = 2.5f,
                    Life = life * (0.7f + 0.6f * Rand()), Size = size * 0.34f, SizeEnd = size * 0.08f, Stretch = 2.6f, Color = c, Second = hot, Alpha = 0.95f, FadeOut = 0.5f, Own = 0.6f, Push = 0.3f, Seed = Rand(),
                });
            }
        }

        /// <summary>A soft glow that grows to <paramref name="diameter"/> then vanishes.</summary>
        public void Flash(Vector3 pos, Color color, float diameter, float life)
        {
            var c = Linear(color);
            Add(new FxSprite
            {
                Shape = FxShape.Glow, Position = pos, Life = life, Size = diameter * 0.45f, SizeEnd = diameter * 0.75f, Stretch = 1f,
                Color = c, Second = Vector3.Lerp(c, Vector3.one, 0.4f), Alpha = 0.6f, FadeOut = 0.7f, Own = 0.75f, Push = 0.5f, Seed = Rand(),
            });
        }

        /// <summary>A torn ring that spreads on the ground: it never hides a body.</summary>
        public void Ring(Vector3 pos, Color color, float diameter, float life)
        {
            var c = Linear(color);
            Add(new FxSprite
            {
                Shape = FxShape.Ring, Place = FxPlace.Flat, OnGround = true, Position = pos, Axis = Vector3.right, Life = life, Size = diameter * 0.25f, SizeEnd = diameter * 0.58f, Stretch = 1f,
                Color = c, Second = Vector3.Lerp(c, Vector3.one, 0.4f), Alpha = 0.8f, FadeOut = 0.5f, Own = 0.45f, Seed = Rand(),
            });
        }

        /// <summary>Nothing left on screen (new round, new scene).</summary>
        public void Clear()
        {
            _airUsed = _groundUsed = Stains = 0;
            for (int i = 0; i < LightCount; i++) _lamps[i].L.enabled = false;
        }

        /// <summary>The floor changed: the stains that lost theirs go.</summary>
        public void CheckGround()
        {
            if (Terrain == null) return;
            for (int i = _groundUsed - 1; i >= 0; i--)
            {
                if (_ground[i].Shape != FxShape.Stain) continue;
                var p = _ground[i].Position;
                if (!Flat(p.x, p.z, p.y - StainLift)) _ground[i] = _ground[--_groundUsed];
            }
        }

        // ---- life ----

        public void Tick(float dt)
        {
            for (int i = _airUsed - 1; i >= 0; i--) if (!Move(ref _air[i], dt)) _air[i] = _air[--_airUsed];
            Stains = 0;
            for (int i = 0; i < _groundUsed;)
            {
                _ground[i].Age += dt;
                if (_ground[i].Age >= _ground[i].Life)
                {
                    _groundUsed--; // the order of the ground is kept: two stains never swap places
                    for (int n = i; n < _groundUsed; n++) _ground[n] = _ground[n + 1];
                    continue;
                }
                if (_ground[i].Shape == FxShape.Stain) Stains++;
                i++;
            }
            for (int i = 0; i < LightCount; i++)
            {
                ref var lamp = ref _lamps[i];
                if (!lamp.L.enabled) continue;
                lamp.Age += dt;
                float k = 1f - lamp.Age / lamp.Life;
                if (k <= 0f) { lamp.L.enabled = false; continue; }
                lamp.L.intensity = lamp.Power * k * k;
            }
        }

        bool Move(ref FxSprite s, float dt)
        {
            s.Age += dt;
            if (s.Age >= s.Life) return false;
            s.Turn += s.Spin * dt;
            if (s.Age < 0f) return true; // waits for its moment
            s.Velocity.y -= s.Gravity * dt;
            if (s.Drag > 0f) s.Velocity /= 1f + s.Drag * dt;
            s.Position += s.Velocity * dt;
            if (s.Landing == FxLanding.Ignore || Terrain == null || s.Velocity.y > 0f) return true;
            if (!Terrain.TryGetGroundHeight(s.Position.x, s.Position.z, out float y) || s.Position.y > y + 0.02f) return true;
            if (y - s.Position.y > 0.4f) return false; // the side of a block, not a floor
            switch (s.Landing)
            {
                case FxLanding.Bounce:
                    s.Position.y = y + 0.02f;
                    s.Velocity = new Vector3(s.Velocity.x * 0.5f, -s.Velocity.y * 0.35f, s.Velocity.z * 0.5f);
                    if (s.Velocity.y < 0.4f) { s.Velocity = Vector3.zero; s.Gravity = 0f; s.Spin = 0f; s.Landing = FxLanding.Ignore; }
                    return true;
                case FxLanding.Stain:
                    var flat = new Vector3(s.Velocity.x, 0f, s.Velocity.z);
                    AddStain(new Vector3(s.Position.x, y, s.Position.z), flat, s.Param, Rand(5f, 8f), s.Color, s.Second, Mathf.Clamp01(flat.magnitude * 0.25f));
                    return false;
                default: return false;
            }
        }

        // ---- drawing ----

        /// <summary>Starts the picture: the sprites, then whoever adds to <see cref="Air"/>, then <see cref="EndDraw"/>.</summary>
        public void BeginDraw(Camera cam)
        {
            var t = cam.transform;
            Vector3 right = t.right, up = t.up, back = -t.forward, eye = t.position;
            bool flat = cam.orthographic;
            _groundBatch.Begin();
            for (int i = 0; i < _groundUsed; i++) Draw(_groundBatch, ref _ground[i], right, up, back, eye, flat);
            _airBatch.Begin();
            for (int i = 0; i < _airUsed; i++) if (_air[i].Age >= 0f) Draw(_airBatch, ref _air[i], right, up, back, eye, flat);
        }

        internal void Hide()
        {
            _groundBatch.Begin();
            _airBatch.Begin();
        }

        public void EndDraw()
        {
            _groundBatch.End();
            _airBatch.End();
        }

        static void Draw(FxBatch batch, ref FxSprite s, Vector3 right, Vector3 up, Vector3 back, Vector3 eye, bool flat)
        {
            float k = s.Age / s.Life, ease = 1f - (1f - k) * (1f - k) * (1f - k);
            float size = Mathf.Lerp(s.Size, s.SizeEnd, ease), alpha = s.Alpha;
            if (s.FadeIn > 0f) alpha *= Mathf.Clamp01(k / s.FadeIn);
            if (s.FadeOut > 0f) alpha *= Mathf.Clamp01((1f - k) / s.FadeOut);
            var view = flat ? back : (eye - s.Position).normalized;
            // a cloud on the ground comes forward by its own size: its lower half would sink into the floor
            var at = s.Position + view * (s.Shape == FxShape.Dust ? s.Push + size * 0.9f : s.Push);
            batch.Style(s.Shape, s.Seed, k, alpha, s.Own, s.Stretch, s.Color, s.Lit, s.Second, s.Param);
            switch (s.Place)
            {
                case FxPlace.Along:
                {
                    var along = s.Velocity.sqrMagnitude > 0.01f ? s.Velocity : s.Axis;
                    var side = Vector3.Cross(view, along);
                    if (side.sqrMagnitude < 1e-5f) side = up;
                    batch.Quad(at, along.normalized * (size * s.Stretch), side.normalized * size);
                    break;
                }
                case FxPlace.Flat:
                {
                    var along = new Vector3(s.Axis.x, 0f, s.Axis.z);
                    along = along.sqrMagnitude > 1e-5f ? along.normalized : Vector3.right;
                    batch.Quad(at, along * (size * s.Stretch), new Vector3(-along.z, 0f, along.x) * size);
                    break;
                }
                case FxPlace.Standing:
                {
                    float height = s.Stretch * (1f - 0.35f * k), wide = size * 1.18f; // it opens like a cup
                    for (int n = 0; n < CrownQuads; n++)
                    {
                        float u0 = (float)n / CrownQuads, u1 = (float)(n + 1) / CrownQuads, a0 = u0 * Mathf.PI * 2f, a1 = u1 * Mathf.PI * 2f;
                        Vector3 d0 = new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)), d1 = new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)), top = Vector3.up * height;
                        batch.Quad(at + d0 * size, at + d1 * size, at + d1 * wide + top, at + d0 * wide + top, u0, u1, 0f, 1f);
                    }
                    break;
                }
                default:
                {
                    float sin = Mathf.Sin(s.Turn), cos = Mathf.Cos(s.Turn);
                    batch.Quad(at, (right * cos + up * sin) * (size * s.Stretch), (up * cos - right * sin) * size);
                    break;
                }
            }
        }

        /// <summary>Flat coloured ring under a player (about 0.7 m radius), parented so it follows.</summary>
        public static void CreateGroundRing(Transform parent, Material mat)
        {
            var go = new GameObject("PlayerRing");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0.04f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = RingMesh();
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Mesh _ring;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _ring = null;

        static Mesh RingMesh()
        {
            if (_ring != null) return _ring;
            _ring = SectorMesh(0.55f, 0.78f, 0f, 360f, 32, "PlayerRing");
            return _ring;
        }

        static Mesh SectorMesh(float r0, float r1, float a0, float a1, int segs, string name)
        {
            var v = new Vector3[(segs + 1) * 2];
            var tri = new int[segs * 6];
            for (int s = 0; s <= segs; s++)
            {
                float a = Mathf.Deg2Rad * Mathf.Lerp(a0, a1, (float)s / segs);
                float sin = Mathf.Sin(a), cos = Mathf.Cos(a);
                v[s * 2] = new Vector3(sin * r0, 0f, cos * r0);
                v[s * 2 + 1] = new Vector3(sin * r1, 0f, cos * r1);
            }
            for (int s = 0; s < segs; s++)
            {
                int b = s * 2, t = s * 6;
                // Up-facing only (the camera looks down).
                tri[t] = b; tri[t + 1] = b + 1; tri[t + 2] = b + 3;
                tri[t + 3] = b; tri[t + 4] = b + 3; tri[t + 5] = b + 2;
            }
            var m = new Mesh { name = name, vertices = v, triangles = tri };
            m.RecalculateNormals();
            m.RecalculateBounds();
            return m;
        }
    }
}
