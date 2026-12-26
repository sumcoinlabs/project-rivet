// Ten handcrafted Flap N Charge courses. Multiple physics routes per stall.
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
            switch (index)
            {
                case 0: return ParkingDeck();
                case 1: return RelayRun();
                case 2: return SpringCircuit();
                case 3: return ConveyorWash();
                case 4: return SwitchbackPlaza();
                case 5: return FanTunnel();
                case 6: return SeesawOverpass();
                case 7: return BumperPinball();
                case 8: return LiftTower();
                default: return GrandHypercharger();
            }
        }

        private static LevelDefinition Base(int i, string hint, string backdrop, Vector2 spawn,
            Vector2 camMin, Vector2 camMax, float killY, int switches)
        {
            return new LevelDefinition
            {
                Index = i,
                Title = Titles[i],
                Hint = hint,
                Backdrop = backdrop,
                Spawn = spawn,
                CamMin = camMin,
                CamMax = camMax,
                KillY = killY,
                SwitchesRequired = switches
            };
        }

        private static LevelDefinition ParkingDeck()
        {
            var l = Base(0, "Drag to fling. Tap in the air to flap. Land on the switch to open the gate.",
                "backdrop_parking", new Vector2(-5.15f, -1.62f),
                new Vector2(-6.4f, -3.5f), new Vector2(6.4f, 3.6f), -4.0f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.15f, -2.12f, 2.5f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.15f, -1.48f, 1.85f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.85f, -0.82f, 1.90f));
            l.Add(PieceDef.Make(PieceKind.Switch, 0.85f, -0.48f, 0.9f, 0.28f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.15f, 0.55f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 4.85f, -0.18f, 2.45f));
            l.Add(PieceDef.Make(PieceKind.ChargePad, -2.15f, -1.22f, 1.1f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.55f, -1.05f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.55f, -0.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 2.35f, 0.35f));
            l.Add(PieceDef.Make(PieceKind.Cone, -4.15f, -1.82f));
            l.Add(PieceDef.Make(PieceKind.Goal, 4.85f, 0.42f));
            return l;
        }

        private static LevelDefinition RelayRun()
        {
            var l = Base(1, "Hit both relay switches. A high flap route skips the lower ledge.",
                "backdrop_city", new Vector2(-5.2f, -1.85f),
                new Vector2(-6.5f, -3.6f), new Vector2(6.6f, 4.0f), -4.1f, 2);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -2.28f, 2.3f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.55f, -1.55f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Switch, -2.55f, -1.22f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.15f, -0.72f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.55f, -1.62f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, 1.55f, -1.28f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Platform, 2.35f, 0.35f, 1.50f));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.55f, 0.85f, 0.22f, 1.6f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.05f, 0.22f, 2.2f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.7f, -1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 0.55f, 0.55f));
            l.Add(PieceDef.Make(PieceKind.Coin, 2.35f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Crate, -4.15f, -1.92f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.05f, 0.82f));
            return l;
        }

        private static LevelDefinition SpringCircuit()
        {
            var l = Base(2, "Ride the spring, ping the bumper, then flap onto the charger deck.",
                "backdrop_city", new Vector2(-5.25f, -1.95f),
                new Vector2(-6.5f, -3.6f), new Vector2(6.6f, 4.4f), -4.1f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -2.35f, 2.2f));
            l.Add(PieceDef.Make(PieceKind.Spring, -4.15f, -2.05f, 0.85f, 0.28f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.35f, -1.15f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -0.55f, -0.15f, 0.62f, 0.62f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.15f, -0.85f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Switch, 1.15f, -0.52f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 2.55f, 0.55f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.ChargePad, 2.55f, 0.82f, 1.05f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.85f, 1.15f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.15f, 0.55f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.15f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.55f, 0.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, 2.55f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.15f, 1.15f));
            return l;
        }

        private static LevelDefinition ConveyorWash()
        {
            var l = Base(3, "Conveyors shove you around. Hit the plate to reverse the last belt.",
                "backdrop_parking", new Vector2(-5.3f, -1.85f),
                new Vector2(-6.6f, -3.6f), new Vector2(6.6f, 3.8f), -4.1f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.25f, -2.25f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, -2.45f, -1.55f, 2.15f, 0.32f, param: 1.6f));
            l.Add(PieceDef.Make(PieceKind.Plate, -2.45f, -1.22f, 1.1f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Conveyor, 0.35f, -0.75f, 2.05f, 0.32f, param: -1.8f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Platform, 2.55f, -0.15f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, 2.55f, 0.18f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.75f, 0.85f, 0.22f, 1.5f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.15f, 0.25f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.55f, -1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 0.35f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 4.15f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Cone, -4.25f, -1.92f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.15f, 0.85f));
            return l;
        }

        private static LevelDefinition SwitchbackPlaza()
        {
            var l = Base(4, "Drop back, trip the plate to extend the bridge, then climb again.",
                "backdrop_city", new Vector2(-5.2f, -1.55f),
                new Vector2(-6.6f, -3.7f), new Vector2(6.6f, 4.2f), -4.2f, 2);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -1.95f, 2.1f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.45f, -0.85f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Switch, -2.45f, -0.52f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.15f, -1.85f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Plate, -0.15f, -1.52f, 1.05f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Bridge, 2.05f, -0.55f, 1.85f, 0.22f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Platform, 2.15f, 0.55f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, 2.15f, 0.88f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.75f, 1.15f, 0.22f, 1.55f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.15f, 0.55f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Crate, 0.85f, -1.52f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.65f, -0.75f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.15f, -0.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, 2.15f, 1.55f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.15f, 1.15f));
            return l;
        }

        private static LevelDefinition FanTunnel()
        {
            var l = Base(5, "Flap into the updraft shaft. Charge pads refill the wing battery.",
                "backdrop_tunnel", new Vector2(-5.15f, -2.15f),
                new Vector2(-6.5f, -3.8f), new Vector2(6.4f, 6.4f), -4.3f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.15f, -2.55f, 2.2f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.35f, -1.85f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Fan, -0.35f, -0.35f, 1.35f, 2.4f, param: 7.5f));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.35f, -2.15f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.55f, 1.15f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.ChargePad, 1.55f, 1.42f, 1.05f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Switch, 1.55f, 1.48f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Fan, 1.55f, 2.55f, 1.25f, 1.8f, param: 6.2f));
            l.Add(PieceDef.Make(PieceKind.Platform, 3.55f, 3.15f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Gate, 4.45f, 3.55f, 0.22f, 1.45f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.45f, 3.05f, 1.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, -3.55f, -1.25f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.35f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 3.55f, 4.05f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.45f, 3.65f));
            return l;
        }

        private static LevelDefinition SeesawOverpass()
        {
            var l = Base(6, "Land on the high end of a seesaw to launch. Time the elevator.",
                "backdrop_night", new Vector2(-5.25f, -1.85f),
                new Vector2(-6.6f, -3.7f), new Vector2(6.6f, 4.6f), -4.2f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -2.25f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Seesaw, -2.35f, -1.45f, 2.35f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Platform, 0.15f, -0.35f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Switch, 0.15f, -0.02f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Elevator, 2.25f, -0.85f, 1.55f, 0.28f, param: 1.7f));
            l.Add(PieceDef.Make(PieceKind.Seesaw, 3.55f, 1.15f, 2.15f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Gate, 4.55f, 1.85f, 0.22f, 1.5f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.45f, 1.25f, 1.85f));
            l.Add(PieceDef.Make(PieceKind.Coin, -2.35f, -0.35f));
            l.Add(PieceDef.Make(PieceKind.Coin, 2.25f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 3.55f, 2.25f));
            l.Add(PieceDef.Make(PieceKind.Cone, -4.25f, -1.92f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.45f, 1.85f));
            return l;
        }

        private static LevelDefinition BumperPinball()
        {
            var l = Base(7, "Bank off bumpers to reach the high switch, or flap the outer lane.",
                "backdrop_night", new Vector2(-5.25f, -2.05f),
                new Vector2(-6.6f, -3.7f), new Vector2(6.6f, 4.8f), -4.2f, 1);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.2f, -2.45f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Spring, -4.15f, -2.15f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -2.35f, -0.85f));
            l.Add(PieceDef.Make(PieceKind.Bumper, -0.75f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 0.85f, -0.55f));
            l.Add(PieceDef.Make(PieceKind.Platform, -2.55f, -1.85f, 1.25f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.85f, 0.85f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, 1.85f, 1.18f, id: 0));
            l.Add(PieceDef.Make(PieceKind.ChargePad, -2.55f, -1.58f, 0.95f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Gate, 3.55f, 1.45f, 0.22f, 1.55f, link: 0));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.05f, 0.85f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -2.35f, 0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 0.05f, 1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 1.85f, 1.95f));
            l.Add(PieceDef.Make(PieceKind.Crate, -3.55f, -2.12f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.05f, 1.45f));
            return l;
        }

        private static LevelDefinition LiftTower()
        {
            var l = Base(8, "Ride the lifts, catch the moving deck, and refill on the mid charge pad.",
                "backdrop_tunnel", new Vector2(-5.2f, -2.35f),
                new Vector2(-6.5f, -3.9f), new Vector2(6.5f, 6.8f), -4.4f, 2);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.15f, -2.75f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Elevator, -2.55f, -2.15f, 1.55f, 0.28f, param: 2.1f));
            l.Add(PieceDef.Make(PieceKind.Platform, -0.35f, 0.15f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, -0.35f, 0.48f, id: 0));
            l.Add(PieceDef.Make(PieceKind.ChargePad, -0.35f, 0.42f, 1.05f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 1.75f, 0.55f, 1.55f, 0.28f, param: 2.0f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.75f, 2.85f, 1.45f));
            l.Add(PieceDef.Make(PieceKind.Switch, 1.75f, 3.18f, id: 1));
            l.Add(PieceDef.Make(PieceKind.Fan, 3.35f, 3.35f, 1.15f, 1.7f, param: 5.5f));
            l.Add(PieceDef.Make(PieceKind.Gate, 4.35f, 3.85f, 0.22f, 1.5f, link: -2));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.35f, 3.25f, 1.95f));
            l.Add(PieceDef.Make(PieceKind.Coin, -2.55f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 1.75f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 3.35f, 4.55f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.35f, 3.85f));
            return l;
        }

        private static LevelDefinition GrandHypercharger()
        {
            var l = Base(9, "Final stall: conveyor, seesaw, fan shaft, and a switch-locked hypercharger.",
                "backdrop_night", new Vector2(-5.35f, -2.35f),
                new Vector2(-6.7f, -3.9f), new Vector2(6.7f, 6.6f), -4.4f, 3);
            l.Add(PieceDef.Make(PieceKind.Platform, -5.3f, -2.75f, 2.15f));
            l.Add(PieceDef.Make(PieceKind.Conveyor, -2.75f, -2.05f, 1.95f, 0.32f, param: 1.5f));
            l.Add(PieceDef.Make(PieceKind.Switch, -2.75f, -1.72f, id: 0));
            l.Add(PieceDef.Make(PieceKind.Seesaw, -0.45f, -1.25f, 2.15f, 0.22f));
            l.Add(PieceDef.Make(PieceKind.Bumper, 1.15f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Platform, 1.85f, 0.55f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Plate, 1.85f, 0.88f, 1.0f, 0.18f, id: 10));
            l.Add(PieceDef.Make(PieceKind.Fan, 1.85f, 2.15f, 1.25f, 2.1f, param: 7.2f));
            l.Add(PieceDef.Make(PieceKind.Elevator, 3.45f, 1.55f, 1.45f, 0.28f, param: 1.6f, link: 10));
            l.Add(PieceDef.Make(PieceKind.Platform, 3.45f, 3.45f, 1.35f));
            l.Add(PieceDef.Make(PieceKind.Switch, 3.45f, 3.78f, id: 2));
            l.Add(PieceDef.Make(PieceKind.ChargePad, 3.45f, 3.72f, 1.0f, 0.16f));
            l.Add(PieceDef.Make(PieceKind.Gate, 4.55f, 3.95f, 0.22f, 1.55f, link: -3));
            l.Add(PieceDef.Make(PieceKind.Platform, 5.45f, 3.35f, 1.95f));
            l.Add(PieceDef.Make(PieceKind.Crate, -4.25f, -2.42f));
            l.Add(PieceDef.Make(PieceKind.Cone, -1.55f, -2.42f));
            l.Add(PieceDef.Make(PieceKind.Coin, -2.75f, -1.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, -0.45f, -0.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 1.85f, 3.15f));
            l.Add(PieceDef.Make(PieceKind.Coin, 3.45f, 4.45f));
            l.Add(PieceDef.Make(PieceKind.Goal, 5.45f, 3.95f));
            return l;
        }
    }
}
