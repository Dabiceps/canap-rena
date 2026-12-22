using System.Collections.Generic;
using UnityEngine;

namespace CanapRena.MapArt
{
    /// <summary>One material of a map: colour and pattern of its sides and of its tops, worn edges, brush strength, own light.</summary>
    public readonly struct PaintRow
    {
        public readonly Paint Paint;
        public readonly uint Side, Top, EdgeColor;
        public readonly Pattern SidePattern, TopPattern;
        public readonly float Edge, Amount, Glow;

        public PaintRow(Paint paint, uint side, uint top, Pattern sidePattern, Pattern topPattern, float edge, float amount, float glow = 0f, uint edgeColor = 0xFFF3DA)
        {
            Paint = paint; Side = side; Top = top; SidePattern = sidePattern; TopPattern = topPattern; Edge = edge; Amount = amount; Glow = glow; EdgeColor = edgeColor;
        }
    }

    /// <summary>Same numbers as Pattern() in StreetPaint.shader.</summary>
    public enum Pattern { Plain, Bricks, Flags, Planks, Strata, Grass, Comb }

    /// <summary>Same numbers as in StreetBackdrop.shader.</summary>
    public enum Backdrop { City = 0, Plain = 1, Valley = 2, Bark = 3, Dunes = 4, Autumn = 5, Clouds = 6, Lake = 7, Honey = 8 }

    /// <summary>Flat colours of the manufactured objects of a map: breakable = Frame + Panel + Corner, bouncing = Bounce + two bands of BounceLight.</summary>
    public sealed class ObjectSkin
    {
        public ObjectPaint Panel = ObjectPaint.Wood, Frame = ObjectPaint.Slat, Corner = ObjectPaint.Iron;
        public ObjectPaint Bounce = ObjectPaint.Bronze, BounceLight = ObjectPaint.BronzeLight, Roof = ObjectPaint.Tile;
    }

    /// <summary>
    /// Everything that makes a map look like itself, as data: <see cref="StreetView"/> draws them all with the same code.
    /// Values of docs/art/map/src/lieux.js. The rules of the game (what blocks, breaks, falls) stay in the map JSON.
    /// </summary>
    public sealed class MapTheme
    {
        public Color Void, Far;                         // colour of the emptiness, and the second one of the backdrop
        public Color Key, Sky, Bounce;
        public float KeyIntensity, Ambient, Bloom = 0.25f;
        public Vector3 KeyDirection;
        public float Low, High, HeightContrast = 1f;    // height rule: darkest and lightest floor levels
        public int Bottom = -7;                         // where the ground columns stop
        public Vector4 Sink = new Vector4(1f / 8f, 0.6f, 8f, 1f / 12f); // fade into the void: 1/depth and strength on the walls, start and 1/range when falling
        public Vector3 FarFade = new Vector3(0f, 0.3f, 1f / 70f);        // scenery: base, slope, 1/distance
        public bool Soft;                               // earth and clay instead of built walls
        public bool Wander;                             // patches of paint with irregular borders (moss, veins)
        public bool OpenGround;                         // the ground itself opens in front of a hidden player
        public int Chunk = 12;                          // side of a piece of ground redrawn when a block breaks
        public Backdrop Backdrop;
        public float BackdropY;
        public PaintRow[] Rows;
        /// <summary>Looks of the map cells drawn with the ground, in one skin. Every other look is an object (<see cref="StreetObjects"/>).</summary>
        public Dictionary<string, Paint> Ground = new Dictionary<string, Paint>();
        /// <summary>Floor left under a broken block, when the map does not say it.</summary>
        public Dictionary<string, string> Under = new Dictionary<string, string>();
        public Paint Default = Paint.GroundA;
        public Paint Seam; public float SeamAbove = 1f; // veins inside the walls
        public ObjectSkin Skin = new ObjectSkin();

        static Color Hex(uint c) => new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);

        /// <summary>Direction of the light from the azimuth and elevation of the plates (z towards the camera there).</summary>
        static Vector3 Sun(float azimuth, float elevation)
        {
            float a = azimuth * Mathf.Deg2Rad, e = elevation * Mathf.Deg2Rad;
            return new Vector3(-Mathf.Sin(a) * Mathf.Cos(e), -Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e));
        }

        static readonly Dictionary<string, MapTheme> All = new Dictionary<string, MapTheme>
        {
            ["lanterns"] = new MapTheme
            {
                Void = Hex(0x0D1326), Far = Hex(0x34406E), Key = Hex(0xA9BCFF), KeyIntensity = 0.95f, KeyDirection = new Vector3(0.396f, -0.788f, 0.472f),
                Sky = Hex(0xB4BCF0), Bounce = Hex(0x9A86A8), Ambient = 0.5f, Bloom = 0.55f, Low = 0f, High = 5.5f, HeightContrast = 0.55f,
                Sink = new Vector4(1f / 8f, 0.85f, 6f, 1f / 10f), FarFade = new Vector3(0.3f, 0.45f, 1f / 70f), Chunk = 1000, Backdrop = Backdrop.City,
                Rows = new[]
                {
                    new PaintRow(Paint.Pave, 0x7F7390, 0xB3A6B4, Pattern.Bricks, Pattern.Flags, 0.35f, 0.3f),
                    new PaintRow(Paint.WoodFloor, 0x7F7390, 0x9A6C56, Pattern.Bricks, Pattern.Planks, 0.3f, 0.3f),
                    new PaintRow(Paint.Plaster, 0xD9C6B0, 0x8A5E4C, Pattern.Plain, Pattern.Planks, 0.25f, 0.35f),
                    new PaintRow(Paint.PlasterDark, 0xB9A9B8, 0x8A5E4C, Pattern.Plain, Pattern.Planks, 0.25f, 0.35f),
                    new PaintRow(Paint.Tread, 0xEBDCC0, 0xEBDCC0, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.12f),
                    new PaintRow(Paint.RoofBlue, 0x3E5A74, 0x3E5A74, Pattern.Bricks, Pattern.Bricks, 0.5f, 0.3f, 0f, 0x9FB0D8),
                    new PaintRow(Paint.RoofPurple, 0x5A4A78, 0x5A4A78, Pattern.Bricks, Pattern.Bricks, 0.5f, 0.3f, 0f, 0x9FB0D8),
                    new PaintRow(Paint.RoofGreen, 0x4A6470, 0x4A6470, Pattern.Bricks, Pattern.Bricks, 0.5f, 0.3f, 0f, 0x9FB0D8),
                    new PaintRow(Paint.Window, 0xFFBE5A, 0xFFBE5A, Pattern.Plain, Pattern.Plain, 0f, 0f, 1.3f),
                    new PaintRow(Paint.Post, 0x5C4038, 0x5C4038, Pattern.Plain, Pattern.Plain, 0f, 0.2f),
                    new PaintRow(Paint.City, 0x6A6088, 0x4A5680, Pattern.Plain, Pattern.Bricks, 0f, 0.3f),
                    new PaintRow(Paint.CityWindow, 0xE0A865, 0xE0A865, Pattern.Plain, Pattern.Plain, 0f, 0f, 0.9f),
                },
            },

            // an arc in tiers, a whole lake held behind it
            ["dam"] = new MapTheme
            {
                Void = Hex(0x4E7F6E), Far = Hex(0xB9D3A0), Key = Hex(0xFFEBC2), KeyIntensity = 1.02f, KeyDirection = Sun(-35f, 50f),
                Sky = Hex(0xBCD3EE), Bounce = Hex(0x8D8A78), Ambient = 0.54f, Low = 0f, High = 3f, Bottom = -9, Backdrop = Backdrop.Valley, BackdropY = -24f,
                OpenGround = true, Wander = true,
                Ground = { ["brick"] = Paint.GroundA, ["moss"] = Paint.GroundB, ["crown"] = Paint.GroundC, ["tower"] = Paint.GroundD },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0xB79F86, 0xD3C6A8, Pattern.Bricks, Pattern.Flags, 0.35f, 0.3f),
                    new PaintRow(Paint.GroundB, 0xB79F86, 0x7D8F5E, Pattern.Bricks, Pattern.Grass, 0.1f, 0.5f),
                    new PaintRow(Paint.GroundC, 0x7E8C86, 0xE4D6B4, Pattern.Bricks, Pattern.Flags, 0.4f, 0.3f),
                    new PaintRow(Paint.GroundD, 0x7E8C86, 0xF0E3C4, Pattern.Bricks, Pattern.Plain, 0.4f, 0.3f),
                    new PaintRow(Paint.Tread, 0xF0E3C4, 0xF0E3C4, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.08f),
                    new PaintRow(Paint.SceneryB, 0x7D8F5E, 0x7D8F5E, Pattern.Grass, Pattern.Grass, 0.1f, 0.5f),
                    new PaintRow(Paint.SceneryC, 0x8C8B80, 0x8C8B80, Pattern.Strata, Pattern.Strata, 0.2f, 0.5f),
                },
                Skin = new ObjectSkin { Bounce = new ObjectPaint(0x7E8C86), BounceLight = new ObjectPaint(0xF0E3C4), Roof = new ObjectPaint(0x3F6F78) },
            },

            // a meadow dug by the players; a skeleton sleeps in it
            ["dragon"] = new MapTheme
            {
                Void = Hex(0x8FB7A8), Far = Hex(0xDCE8C8), Key = Hex(0xFFE6B4), KeyIntensity = 1.05f, KeyDirection = Sun(-30f, 48f),
                Sky = Hex(0xC9D6EE), Bounce = Hex(0x9A8A72), Ambient = 0.525f, Low = 0f, High = 2f, Bottom = -6, Soft = true, OpenGround = true,
                Backdrop = Backdrop.Plain, BackdropY = -13f, Default = Paint.GroundA,
                Ground = { ["soil"] = Paint.GroundA, ["earth"] = Paint.GroundB, ["grass"] = Paint.GroundB },
                Under = { ["earth"] = "soil" },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0x8F7C6C, 0xB79C7C, Pattern.Strata, Pattern.Plain, 0.15f, 0.42f),
                    new PaintRow(Paint.GroundB, 0x9C7F5F, 0xBECB74, Pattern.Strata, Pattern.Grass, 0.08f, 0.45f),
                    new PaintRow(Paint.Tread, 0xF3E8CE, 0xF3E8CE, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.06f),
                    new PaintRow(Paint.SceneryA, 0x9C7F5F, 0xBECB74, Pattern.Strata, Pattern.Grass, 0.08f, 0.45f),
                },
                Skin = new ObjectSkin { Bounce = new ObjectPaint(0xE2D3B0), BounceLight = new ObjectPaint(0xF6EEDA) },
            },

            // the palm of a clay colossus above the clouds
            ["hand"] = new MapTheme
            {
                Void = Hex(0x5A5E9C), Far = Hex(0xF3C9BC), Key = Hex(0xFFDDB0), KeyIntensity = 0.98f, KeyDirection = Sun(-57f, 46f),
                Sky = Hex(0xCDBDE8), Bounce = Hex(0xA0707A), Ambient = 0.54f, Low = -0.6f, High = 1.3f, Bottom = -5, Soft = true, OpenGround = true,
                Backdrop = Backdrop.Clouds, BackdropY = -24f, Sink = new Vector4(1f / 8f, 0.35f, 10f, 1f / 12f),
                Ground = { ["clay"] = Paint.GroundA },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0xCBBBA9, 0xDCCDB8, Pattern.Plain, Pattern.Plain, 0.12f, 0.46f),
                    new PaintRow(Paint.Tread, 0xEFE3CC, 0xEFE3CC, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.06f),
                    new PaintRow(Paint.SceneryA, 0xCBBBA9, 0xDCCDB8, Pattern.Plain, Pattern.Plain, 0.12f, 0.46f),
                },
                Skin = new ObjectSkin
                {
                    Panel = new ObjectPaint(0x9A6A4C), Frame = new ObjectPaint(0xB98662), Corner = new ObjectPaint(0x5F6E86),
                    Bounce = new ObjectPaint(0x2F6A6C), BounceLight = new ObjectPaint(0xBFE3D6),
                },
            },

            // a hive cut in half: closed rooms, walls of wax
            ["hive"] = new MapTheme
            {
                Void = Hex(0x12302E), Far = Hex(0x2C5A4C), Key = Hex(0xFFD9B0), KeyIntensity = 0.95f, KeyDirection = Sun(-25f, 54f),
                Sky = Hex(0xB9C4F0), Bounce = Hex(0x6A5A7A), Ambient = 0.555f, Low = -0.6f, High = 2f, Bottom = -7, OpenGround = true,
                Backdrop = Backdrop.Bark, BackdropY = -15f, FarFade = new Vector3(0.15f, 0.5f, 1f / 70f),
                Ground = { ["comb"] = Paint.GroundA, ["wax"] = Paint.GroundC },
                Under = { ["wax"] = "comb" },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0xDD9C86, 0x8F7590, Pattern.Comb, Pattern.Comb, 0.12f, 0.3f),
                    new PaintRow(Paint.GroundC, 0xDD9C86, 0xF0C3A6, Pattern.Comb, Pattern.Plain, 0.35f, 0.33f),
                    new PaintRow(Paint.SceneryB, 0x3A4A3C, 0x3A4A3C, Pattern.Strata, Pattern.Strata, 0.2f, 0.6f),
                    new PaintRow(Paint.CityWindow, 0x9FF0DC, 0x9FF0DC, Pattern.Plain, Pattern.Plain, 0f, 0f, 1.3f),
                },
                Skin = new ObjectSkin
                {
                    Panel = new ObjectPaint(0xB9745F), Frame = new ObjectPaint(0xEDBE9F), Corner = new ObjectPaint(0x6B4A68),
                    Bounce = new ObjectPaint(0x3B2A4A), BounceLight = new ObjectPaint(0xC9B8F0),
                },
            },

            // a ship stranded in the dunes: the deck gives way around the open hold
            ["wreck"] = new MapTheme
            {
                Void = Hex(0xC9694F), Far = Hex(0xF0B48A), Key = Hex(0xFFEBC8), KeyIntensity = 1.02f, KeyDirection = Sun(-20f, 52f),
                Sky = Hex(0xC4D0F0), Bounce = Hex(0xB4765E), Ambient = 0.525f, Low = 0f, High = 5f, Bottom = -5, OpenGround = true,
                Backdrop = Backdrop.Dunes, BackdropY = -4.6f, Sink = new Vector4(1f / 8f, 0.3f, 6f, 1f / 6f),
                Ground = { ["deck"] = Paint.GroundA, ["hold"] = Paint.GroundB, ["hull"] = Paint.GroundC },
                Under = { ["deck"] = "hold" },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0x8A5A44, 0xBE9C78, Pattern.Planks, Pattern.Planks, 0.3f, 0.3f),
                    new PaintRow(Paint.GroundB, 0x33606A, 0x8C6B5C, Pattern.Planks, Pattern.Planks, 0.2f, 0.3f),
                    new PaintRow(Paint.GroundC, 0x33606A, 0xE9D8B4, Pattern.Planks, Pattern.Planks, 0.42f, 0.28f, 0f, 0xD6E6D0),
                    new PaintRow(Paint.Tread, 0xF0E3C4, 0xF0E3C4, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.08f),
                    new PaintRow(Paint.SceneryB, 0xD98765, 0xD98765, Pattern.Plain, Pattern.Plain, 0.1f, 0.35f),
                },
                Skin = new ObjectSkin
                {
                    Panel = new ObjectPaint(0x6B4436), Frame = new ObjectPaint(0x9A6A50), Bounce = new ObjectPaint(0x4E9C8C), BounceLight = new ObjectPaint(0xD9EFD2),
                },
            },

            // a slate quarry in a spiral: one road that turns, ledges to break
            ["quarry"] = new MapTheme
            {
                Void = Hex(0x8A5B3A), Far = Hex(0xD99A52), Key = Hex(0xFFE9C8), KeyIntensity = 1.02f, KeyDirection = Sun(-10f, 56f),
                Sky = Hex(0xC2D2F2), Bounce = Hex(0x7E7A82), Ambient = 0.54f, Low = 0f, High = 6f, Bottom = -7, OpenGround = true, Wander = true,
                Backdrop = Backdrop.Autumn, BackdropY = -13f, Seam = Paint.GroundB, SeamAbove = 0.7f,
                Ground = { ["slate"] = Paint.GroundA },
                Rows = new[]
                {
                    new PaintRow(Paint.GroundA, 0x6E8098, 0x9FB0C2, Pattern.Strata, Pattern.Flags, 0.45f, 0.35f, 0f, 0xE6F0F6),
                    new PaintRow(Paint.GroundB, 0xC2559C, 0xC2559C, Pattern.Plain, Pattern.Plain, 0.5f, 0.5f, 0.18f, 0xFFD9F0),
                    new PaintRow(Paint.Tread, 0xF0E3C4, 0xF0E3C4, Pattern.Plain, Pattern.Plain, 0f, 0.2f, 0.08f),
                    new PaintRow(Paint.SceneryA, 0x7D5B48, 0xB98A48, Pattern.Strata, Pattern.Grass, 0.12f, 0.5f),
                    new PaintRow(Paint.SceneryB, 0xD9772F, 0xD9772F, Pattern.Plain, Pattern.Plain, 0.1f, 0.6f),
                    new PaintRow(Paint.SceneryC, 0xE5A23A, 0xE5A23A, Pattern.Plain, Pattern.Plain, 0.1f, 0.6f),
                    new PaintRow(Paint.SceneryD, 0xB8502E, 0xB8502E, Pattern.Plain, Pattern.Plain, 0.1f, 0.6f),
                    new PaintRow(Paint.City, 0x5E4438, 0x5E4438, Pattern.Plain, Pattern.Plain, 0f, 0.4f),
                },
                Skin = new ObjectSkin { Bounce = new ObjectPaint(0xC2559C), BounceLight = new ObjectPaint(0xFFD9F0) },
            },
        };

        /// <summary>Null = no dedicated view: plain blocks.</summary>
        public static MapTheme Get(string view) => view != null && All.TryGetValue(view, out var t) ? t : null;
        public static IEnumerable<string> Views => All.Keys;
    }
}
