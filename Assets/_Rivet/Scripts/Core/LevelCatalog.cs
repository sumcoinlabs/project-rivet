// Ten longer multi-stage courses with checkpoints, charge orbs, and physics set pieces.
using UnityEngine;

namespace ProjectRivet
{
    public static class LevelCatalog
    {
        public static readonly string[] Titles =
        {
            "Parking Deck", "Relay Run", "Spring Circuit", "Conveyor Wash", "Switchback Plaza",
            "Fan Tunnel", "Seesaw Overpass", "Bumper Pinball", "Lift Tower", "Grand Hypercharger"
        };

        public static LevelDefinition Get(int index)
        {
            index = Mathf.Clamp(index, 0, SaveData.LevelCount - 1);
            LevelDefinition built;
            switch (index)
            {
                case 0: built = ParkingDeck(); break;
                case 1: built = RelayRun(); break;
                case 2: built = SpringCircuit(); break;
                case 3: built = ConveyorWash(); break;
                case 4: built = SwitchbackPlaza(); break;
                case 5: built = FanTunnel(); break;
                case 6: built = SeesawOverpass(); break;
                case 7: built = BumperPinball(); break;
                case 8: built = LiftTower(); break;
                default: built = GrandHypercharger(); break;
            }
            // Give the player room to flap back up after dropping off a ledge: death only once the car
            // falls ~5.5 units below the lowest road or platform in the level.
            float lowest = float.MaxValue;
            foreach (PieceDef piece in built.Pieces)
            {
                if (piece.Kind == PieceKind.RoadSlope)
                    lowest = Mathf.Min(lowest, Mathf.Min(piece.Y, piece.Y + piece.Param));
                else if (piece.Kind == PieceKind.Platform || piece.Kind == PieceKind.Conveyor || piece.Kind == PieceKind.Elevator
                    || piece.Kind == PieceKind.Bridge || piece.Kind == PieceKind.Seesaw || piece.Kind == PieceKind.Checkpoint)
                    lowest = Mathf.Min(lowest, piece.Y);
            }
            if (lowest < float.MaxValue) built.KillY = Mathf.Min(built.KillY, lowest - 5.5f);
            return built;
        }

        private static LevelDefinition Base(int i, string hint, Vector2 spawn, Vector2 goal,
            Vector2 camMin, Vector2 camMax, float killY, int switches)
        {
            return new LevelDefinition
            {
                Index = i,
                Title = Titles[i],
                Hint = hint,
                Backdrop = "backdrop_day",
                Spawn = spawn,
                Goal = goal,
                CamMin = camMin,
                CamMax = camMax,
                KillY = killY,
                SwitchesRequired = switches
            };
        }

        private static void Orbs(LevelDefinition l, params Vector2[] pts)
        {
            foreach (Vector2 p in pts) l.Add(PieceDef.Make(PieceKind.ChargeOrb, p.x, p.y));
        }

        private static LevelDefinition ParkingDeck()
        {
            var l = Base(0, "Drive the coastal highway: arrows drive, climbs drain power, downhills regen. Launch off the ramp!",
                new Vector2(-19.00f, -2.23f), new Vector2(24.6f, 0.42f),
                new Vector2(-21.80f, -3.6f), new Vector2(27.4f, 4.2f), -4.1f, 1);
            // Highway roller: flat start, uphill climb, crest, downhill regen, launch ramp.
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -20.20f, -2.78f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.70f, -2.78f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -13.20f, -1.18f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -11.20f, -1.18f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -6.20f, -2.88f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -3.20f, -1.88f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Fan, -0.6f, -0.6f, 1.3f, 2.2f, param: 6.6f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.6f, 0.9f));
            l.Add(PieceDef.Make(PieceKind.Coin, -6.2f, -0.45f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 1.0f, -0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.0f, -0.85f, 1.9f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, 2.0f, -0.71f, 1.2f, param: -0.05f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, 3.2f, -0.76f, 2.0f, param: -0.5f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, 5.2f, -1.26f, 1.0f, param: 0f));
            l.Add(PieceDef.Make(PieceKind.Switch, 4.2f, -0.68f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Spring, 6.6f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, 8.6f, 0.85f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 11.4f, 0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 11.4f, 0.25f, 1.9f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, 14.4f, 0.55f, 2.2f, 0.32f, param: 1.4f));
            l.Add(PieceDef.Make(PieceKind.Platform, 17.4f, 0.15f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 19.4f, 0.85f));
            l.Add(PieceDef.Make(PieceKind.Gate, 21.4f, 0.85f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 24.6f, -0.05f, 2.5f));
            Orbs(l, new Vector2(-6.6f, -0.7f), new Vector2(-3.6f, -0.15f), new Vector2(-0.4f, 0.35f),
                new Vector2(6.8f, 1.35f), new Vector2(9.8f, 1.55f), new Vector2(15.6f, 1.45f),
                new Vector2(19.6f, 1.85f), new Vector2(22.6f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.6f, -0.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 8.6f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Coin, 17.4f, 0.85f));
            l.Add(PieceDef.Make(PieceKind.Goal, 24.6f, 0.55f));
            return l;
        }

        private static LevelDefinition RelayRun()
        {
            var l = Base(1, "Hit both relay switches. Checkpoints refill your power.",
                new Vector2(-23.40f, -2.59f), new Vector2(25.2f, 0.85f),
                new Vector2(-26.20f, -3.7f), new Vector2(28f, 4.6f), -4.2f, 2);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -24.60f, -3.14f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -22.10f, -3.14f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.60f, -1.54f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -15.60f, -1.54f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -10.60f, -3.24f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -7.60f, -2.24f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Platform, -5.4f, -1.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Switch, -5.4f, -1.22f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.4f, -0.75f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.6f, -0.35f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.6f, -0.65f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Platform, 3.6f, -1.45f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 3.6f, -1.12f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Platform, 6.4f, 0.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Spring, 8.6f, 0.35f));
            l.Add(PieceDef.Make(PieceKind.Platform, 10.8f, 1.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 13.6f, 0.75f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 13.6f, 0.45f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 16.2f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, 18.6f, 0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Fan, 20.6f, 1.55f, 1.3f, 2.0f, param: 6.4f));
            l.Add(PieceDef.Make(PieceKind.Gate, 22.4f, 1.15f, 0.22f, 1.6f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.2f, 0.35f, 2.3f));
            Orbs(l, new Vector2(-6.8f, -0.7f), new Vector2(-3.8f, 0.15f), new Vector2(5.2f, 1.15f),
                new Vector2(9.4f, 1.85f), new Vector2(16.4f, 2.05f), new Vector2(20.6f, 2.65f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.8f, 0.05f));
            l.Add(PieceDef.Make(PieceKind.Coin, 10.8f, 1.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, 18.6f, 1.25f));
            l.Add(PieceDef.Make(PieceKind.Crate, -7.2f, -1.95f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.2f, 0.95f));
            return l;
        }

        private static LevelDefinition SpringCircuit()
        {
            var l = Base(2, "Ride springs and bumpers. Grab charge orbs on the high line.",
                new Vector2(-25.15f, -3.11f), new Vector2(25.4f, 1.15f),
                new Vector2(-27.95f, -3.7f), new Vector2(28.2f, 5.0f), -4.2f, 1);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.35f, -3.66f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.85f, -3.66f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.35f, -2.06f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.35f, -2.06f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.35f, -3.76f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.35f, -2.76f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Spring, -7.2f, -2.05f));
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -1.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -3.2f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, -1.2f, -0.75f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 1.4f, -0.25f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.4f, -0.55f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Spring, 3.6f, -0.25f));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.8f, 0.75f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 5.8f, 1.08f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Bumper, 8.0f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Platform, 10.2f, 0.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 12.8f, 1.15f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 12.8f, 0.85f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Spring, 15.2f, 1.05f));
            l.Add(PieceDef.Make(PieceKind.Platform, 17.6f, 1.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.ChargePad, 17.6f, 2.12f, 1.05f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Gate, 20.6f, 1.85f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.4f, 0.65f, 2.3f));
            Orbs(l, new Vector2(-6.2f, 0.15f), new Vector2(-3.2f, 0.85f), new Vector2(4.4f, 1.55f),
                new Vector2(8.2f, 2.25f), new Vector2(15.6f, 2.45f), new Vector2(21.8f, 2.05f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.2f, -0.45f));
            l.Add(PieceDef.Make(PieceKind.Coin, 10.2f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Coin, 17.6f, 2.55f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.4f, 1.25f));
            return l;
        }

        private static LevelDefinition ConveyorWash()
        {
            var l = Base(3, "Conveyors shove you around. Hit the plate to reverse the last belt.",
                new Vector2(-24.00f, -2.51f), new Vector2(25.6f, 0.85f),
                new Vector2(-26.80f, -3.7f), new Vector2(28.4f, 4.6f), -4.2f, 1);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -25.20f, -3.06f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -22.70f, -3.06f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -18.20f, -1.46f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -16.20f, -1.46f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -11.20f, -3.16f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -8.20f, -2.16f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, -5.6f, -1.55f, 2.2f, 0.32f, param: 1.6f));
            l.Add(PieceDef.Make(PieceKind.Plate, -5.6f, -1.22f, 1.1f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Conveyor, -2.4f, -0.85f, 2.1f, 0.32f, param: -1.7f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.6f, -0.35f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.6f, -0.65f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, 3.6f, -0.15f, 2.2f, 0.32f, param: 1.8f));
            l.Add(PieceDef.Make(PieceKind.Platform, 6.6f, 0.35f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 6.6f, 0.68f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Spring, 8.8f, 0.55f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 11.6f, 0.85f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 11.6f, 0.55f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, 14.6f, 0.75f, 2.2f, 0.32f, param: -1.5f));
            l.Add(PieceDef.Make(PieceKind.Platform, 17.6f, 0.35f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 19.8f, 1.05f));
            l.Add(PieceDef.Make(PieceKind.Gate, 21.8f, 1.05f, 0.22f, 1.5f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.6f, 0.25f, 2.3f));
            Orbs(l, new Vector2(-6.8f, -0.55f), new Vector2(-3.6f, 0.15f), new Vector2(4.8f, 0.95f),
                new Vector2(9.6f, 1.65f), new Vector2(15.8f, 1.75f), new Vector2(20.6f, 1.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.6f, 0.05f));
            l.Add(PieceDef.Make(PieceKind.Coin, 11.6f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 17.6f, 1.05f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.6f, 0.85f));
            return l;
        }

        private static LevelDefinition SwitchbackPlaza()
        {
            var l = Base(4, "Drop back, trip the plate to extend the bridge, then climb again.",
                new Vector2(-25.20f, -2.71f), new Vector2(25.4f, 1.25f),
                new Vector2(-28.00f, -3.8f), new Vector2(28.2f, 5.0f), -4.3f, 2);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.40f, -3.26f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.90f, -3.26f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.40f, -1.66f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.40f, -1.66f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.40f, -3.36f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.40f, -2.36f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Platform, -5.4f, -0.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, -5.4f, -0.52f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.6f, -1.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Plate, -2.6f, -1.52f, 1.05f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.2f, -0.85f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.2f, -1.15f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bridge, 3.2f, -0.35f, 2.0f, 0.22f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.8f, 0.55f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 5.8f, 0.88f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Seesaw, 8.6f, 0.15f, 2.2f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 11.6f, 0.85f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 11.6f, 0.55f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 14.6f, 0.35f, 1.6f, 0.28f, param: 1.6f));
            l.Add(PieceDef.Make(PieceKind.Platform, 17.6f, 1.55f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Fan, 19.8f, 2.15f, 1.2f, 1.8f, param: 6.0f));
            l.Add(PieceDef.Make(PieceKind.Gate, 21.8f, 1.85f, 0.22f, 1.55f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.4f, 0.75f, 2.3f));
            Orbs(l, new Vector2(-6.8f, -0.15f), new Vector2(-1.2f, -0.35f), new Vector2(4.4f, 1.15f),
                new Vector2(9.2f, 1.35f), new Vector2(15.4f, 2.15f), new Vector2(20.4f, 2.65f));
            l.Add(PieceDef.Make(PieceKind.Crate, -1.4f, -1.52f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.4f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 11.6f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Coin, 17.6f, 2.25f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.4f, 1.35f));
            return l;
        }

        private static LevelDefinition FanTunnel()
        {
            var l = Base(5, "Flap into the updraft shafts. Coins and charge orbs restore power.",
                new Vector2(-23.90f, -2.51f), new Vector2(25.6f, 3.65f),
                new Vector2(-26.70f, -3.9f), new Vector2(28.4f, 7.2f), -4.4f, 1);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -25.10f, -3.06f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -22.60f, -3.06f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -18.10f, -1.46f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -16.10f, -1.46f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -11.10f, -3.16f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -8.10f, -2.16f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Platform, -5.4f, -1.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Fan, -3.2f, -0.25f, 1.35f, 2.4f, param: 7.4f));
            l.Add(PieceDef.Make(PieceKind.Platform, -3.2f, -2.15f, 1.4f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, -0.4f, 0.85f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.4f, 0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Fan, 2.2f, 1.85f, 1.3f, 2.2f, param: 6.8f));
            l.Add(PieceDef.Make(PieceKind.Platform, 4.6f, 2.55f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 4.6f, 2.88f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 7.4f, 2.15f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 7.4f, 1.85f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Fan, 10.2f, 2.85f, 1.3f, 2.4f, param: 7.0f));
            l.Add(PieceDef.Make(PieceKind.Platform, 12.8f, 3.55f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 15.6f, 2.55f, 1.6f, 0.28f, param: 1.8f));
            l.Add(PieceDef.Make(PieceKind.Platform, 18.6f, 3.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 20.8f, 4.35f));
            l.Add(PieceDef.Make(PieceKind.Gate, 22.6f, 3.95f, 0.22f, 1.5f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.6f, 3.15f, 2.2f));
            Orbs(l, new Vector2(-6.6f, -1.05f), new Vector2(-3.2f, 1.15f), new Vector2(2.2f, 3.15f),
                new Vector2(6.2f, 3.35f), new Vector2(10.2f, 4.35f), new Vector2(16.4f, 4.55f),
                new Vector2(21.4f, 4.75f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.4f, -1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 4.6f, 3.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 18.6f, 4.55f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.6f, 3.75f));
            return l;
        }

        private static LevelDefinition SeesawOverpass()
        {
            var l = Base(6, "Land on the high end of a seesaw to launch. Time the elevators.",
                new Vector2(-25.15f, -3.01f), new Vector2(25.6f, 1.95f),
                new Vector2(-27.95f, -3.8f), new Vector2(28.4f, 5.4f), -4.3f, 1);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.35f, -3.56f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.85f, -3.56f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.35f, -1.96f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.35f, -1.96f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.35f, -3.66f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.35f, -2.66f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Seesaw, -5.4f, -1.45f, 2.3f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.4f, -0.35f, 1.5f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.4f, -0.15f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.4f, -0.45f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Switch, 0.4f, -0.12f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Elevator, 3.4f, -0.55f, 1.6f, 0.28f, param: 1.8f));
            l.Add(PieceDef.Make(PieceKind.Seesaw, 6.4f, 1.15f, 2.2f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Platform, 9.2f, 1.55f, 1.5f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 11.8f, 1.25f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 11.8f, 0.95f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Seesaw, 14.8f, 1.35f, 2.2f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 17.8f, 1.15f, 1.6f, 0.28f, param: 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 20.6f, 2.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Gate, 22.6f, 2.15f, 0.22f, 1.5f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.6f, 1.45f, 2.2f));
            Orbs(l, new Vector2(-6.6f, -0.35f), new Vector2(-3.4f, 0.65f), new Vector2(4.6f, 1.85f),
                new Vector2(8.2f, 2.35f), new Vector2(15.6f, 2.45f), new Vector2(19.4f, 2.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.4f, -0.25f));
            l.Add(PieceDef.Make(PieceKind.Coin, 9.2f, 2.25f));
            l.Add(PieceDef.Make(PieceKind.Coin, 20.6f, 2.85f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.6f, 2.05f));
            return l;
        }

        private static LevelDefinition BumperPinball()
        {
            var l = Base(7, "Bank off bumpers to reach the high switch, or flap the outer lane.",
                new Vector2(-25.15f, -3.21f), new Vector2(25.4f, 1.55f),
                new Vector2(-27.95f, -3.8f), new Vector2(28.2f, 5.4f), -4.3f, 1);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.35f, -3.76f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.85f, -3.76f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.35f, -2.16f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.35f, -2.16f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.35f, -3.86f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.35f, -2.86f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Spring, -7.2f, -2.15f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -5.2f, -0.85f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -3.2f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, -5.4f, -1.85f, 1.4f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, -0.6f, -0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.6f, -0.85f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 1.8f, 0.25f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 3.8f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, 6.2f, 0.85f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 6.2f, 1.18f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 9.0f, 0.75f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 9.0f, 0.45f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 11.6f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Spring, 13.8f, 0.85f));
            l.Add(PieceDef.Make(PieceKind.Platform, 16.2f, 1.65f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Fan, 18.6f, 2.25f, 1.2f, 1.8f, param: 6.2f));
            l.Add(PieceDef.Make(PieceKind.Gate, 21.2f, 1.75f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.4f, 0.95f, 2.3f));
            Orbs(l, new Vector2(-6.4f, 0.15f), new Vector2(-3.2f, 1.15f), new Vector2(2.6f, 1.85f),
                new Vector2(7.4f, 2.05f), new Vector2(14.6f, 2.35f), new Vector2(19.4f, 2.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.2f, 0.25f));
            l.Add(PieceDef.Make(PieceKind.Coin, 6.2f, 1.75f));
            l.Add(PieceDef.Make(PieceKind.Coin, 16.2f, 2.35f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.4f, 1.55f));
            return l;
        }

        private static LevelDefinition LiftTower()
        {
            var l = Base(8, "Ride the lifts, catch the moving deck, and refill at checkpoints.",
                new Vector2(-25.05f, -3.51f), new Vector2(25.6f, 3.95f),
                new Vector2(-27.85f, -4.0f), new Vector2(28.4f, 7.4f), -4.5f, 2);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.25f, -4.06f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.75f, -4.06f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.25f, -2.46f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.25f, -2.46f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.25f, -4.16f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.25f, -3.16f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Elevator, -5.6f, -2.15f, 1.6f, 0.28f, param: 2.1f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.8f, 0.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, -2.8f, 0.48f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.2f, 0.35f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.2f, 0.05f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 3.2f, 0.55f, 1.6f, 0.28f, param: 2.0f));
            l.Add(PieceDef.Make(PieceKind.Platform, 6.0f, 2.55f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Switch, 6.0f, 2.88f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 8.8f, 2.35f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 8.8f, 2.05f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Fan, 11.4f, 3.15f, 1.2f, 1.9f, param: 6.4f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 14.2f, 2.85f, 1.6f, 0.28f, param: 1.8f));
            l.Add(PieceDef.Make(PieceKind.Platform, 17.2f, 4.15f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Spring, 19.4f, 4.25f));
            l.Add(PieceDef.Make(PieceKind.Gate, 21.8f, 4.15f, 0.22f, 1.5f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 25.6f, 3.35f, 2.2f));
            Orbs(l, new Vector2(-6.8f, -0.55f), new Vector2(-3.8f, 1.15f), new Vector2(4.4f, 2.35f),
                new Vector2(10.2f, 3.85f), new Vector2(15.4f, 4.65f), new Vector2(20.6f, 5.05f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.6f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 6.0f, 3.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 17.2f, 4.85f));
            l.Add(PieceDef.Make(PieceKind.Goal, 25.6f, 3.95f));
            return l;
        }

        private static LevelDefinition GrandHypercharger()
        {
            var l = Base(9, "Final stall: conveyor, seesaw, fan shaft, and a switch-locked Hypercharger.",
                new Vector2(-25.25f, -3.51f), new Vector2(26.2f, 4.05f),
                new Vector2(-28.05f, -4.0f), new Vector2(29f, 7.4f), -4.5f, 3);
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -26.45f, -4.06f, 2.50f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -23.95f, -4.06f, 4.50f, param: 1.60f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -19.45f, -2.46f, 2.00f, param: 0.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -17.45f, -2.46f, 5.00f, param: -1.70f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -12.45f, -4.16f, 3.00f, param: 1.00f));
            l.Add(PieceDef.Make(PieceKind.RoadSlope, -9.45f, -3.16f, 2.00f, param: 0.55f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, -5.8f, -2.05f, 2.1f, 0.32f, param: 1.5f));
            l.Add(PieceDef.Make(PieceKind.Switch, -5.8f, -1.72f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Seesaw, -2.8f, -1.25f, 2.2f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 0.2f, -0.55f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.2f, -0.85f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 2.6f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, 4.8f, 0.65f, 1.5f));
            l.Add(PieceDef.Make(PieceKind.Plate, 4.8f, 0.98f, 1.0f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Fan, 4.8f, 2.25f, 1.3f, 2.1f, param: 7.2f));
            l.Add(PieceDef.Make(PieceKind.Switch, 7.4f, 2.55f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Platform, 7.4f, 2.25f, 1.6f));
            l.Add(PieceDef.Make(PieceKind.Checkpoint, 10.2f, 2.15f, 1.7f));
            l.Add(PieceDef.Make(PieceKind.Platform, 10.2f, 1.85f, 1.8f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 13.2f, 1.75f, 1.5f, 0.28f, param: 1.8f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Platform, 16.2f, 3.55f, 1.5f));
            l.Add(PieceDef.Make(PieceKind.Switch, 16.2f, 3.88f, id: 2));
            l.Add(PieceDef.Make(PieceKind.Fan, 18.8f, 4.15f, 1.2f, 2.0f, param: 6.6f));
            l.Add(PieceDef.Make(PieceKind.Platform, 21.4f, 4.35f, 1.5f));
            l.Add(PieceDef.Make(PieceKind.Gate, 23.4f, 4.15f, 0.22f, 1.55f, link: -3));
            l.Add(PieceDef.Make(PieceKind.Platform, 26.2f, 3.45f, 2.2f));
            Orbs(l, new Vector2(-7.0f, -1.15f), new Vector2(-3.6f, -0.15f), new Vector2(3.4f, 1.35f),
                new Vector2(6.6f, 3.15f), new Vector2(12.4f, 3.55f), new Vector2(17.6f, 4.75f),
                new Vector2(22.2f, 5.15f));
            l.Add(PieceDef.Make(PieceKind.Crate, -7.4f, -2.42f));
            l.Add(PieceDef.Make(PieceKind.Coin, -5.8f, -1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 10.2f, 2.75f));
            l.Add(PieceDef.Make(PieceKind.Coin, 21.4f, 5.05f));
            l.Add(PieceDef.Make(PieceKind.Goal, 26.2f, 4.05f));
            return l;
        }
    }
}
