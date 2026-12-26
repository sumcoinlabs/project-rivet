// Data-driven piece layout for a single Flap N Charge course.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace ProjectRivet
{
    public enum PieceKind
    {
        Platform,
        Conveyor,
        Spring,
        Bumper,
        Fan,
        Seesaw,
        Elevator,
        Crate,
        Cone,
        Coin,
        Switch,
        Plate,
        Gate,
        ChargePad,
        Bridge,
        Goal,
        Checkpoint,
        ChargeOrb,
        // Drivable highway segment. X/Y = surface START point, W = horizontal run, Param = rise (end Y - start Y).
        RoadSlope
    }

    [Serializable]
    public sealed class PieceDef
    {
        public PieceKind Kind;
        public float X;
        public float Y;
        public float W = 1.6f;
        public float H = 0.32f;
        public float Param;
        public int Id;
        public int Link = -1;

        public static PieceDef Make(PieceKind kind, float x, float y, float w = 1.6f, float h = 0.32f,
            float param = 0f, int id = 0, int link = -1)
        {
            return new PieceDef { Kind = kind, X = x, Y = y, W = w, H = h, Param = param, Id = id, Link = link };
        }
    }

    [Serializable]
    public sealed class LevelDefinition
    {
        public int Index;
        public string Title;
        public string Hint;
        public string Backdrop = "backdrop_day";
        public Vector2 Spawn;
        public Vector2 Goal;
        public Vector2 CamMin = new Vector2(-10f, -3.6f);
        public Vector2 CamMax = new Vector2(28f, 5.2f);
        public float KillY = -4.1f;
        public int SwitchesRequired;
        public readonly List<PieceDef> Pieces = new List<PieceDef>();

        public LevelDefinition Add(PieceDef piece)
        {
            Pieces.Add(piece);
            return this;
        }
    }
}
