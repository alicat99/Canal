using System.Collections.Generic;
using System.Text;
using Canel.Game.Exports;
using Canel.Game.GridMap;
using Canel.Game.Routes;
using Canel.Game.Simulation;
using Canel.Game.Traffic;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeFeedbackView : MonoBehaviour
    {
        const float CellSize = 28f;
        const float MapX = 330f;
        const float MapY = 70f;

        static readonly Color BorderColor = new(0.05f, 0.08f, 0.12f);
        static readonly Color[] RouteColors =
        {
            new Color(0.95f, 0.35f, 0.35f),
            new Color(0.85f, 0.4f, 0.95f),
            new Color(0.95f, 0.75f, 0.2f),
            new Color(0.2f, 0.95f, 0.65f)
        };

        PrototypeWorld world;
        SimulationRunner runner;
        GUIStyle map_label_style;
        GUIStyle vessel_label_style;
        bool fast_mode;

        public void Initialize(PrototypeWorld world, SimulationRunner runner)
        {
            this.world = world;
            this.runner = runner;
        }

        void OnGUI()
        {
            EnsureStyles();
            DrawExportStatus();
            DrawMap();
            DrawRoutes();
            DrawVessels();
        }

        void DrawExportStatus()
        {
            GUILayout.BeginArea(new Rect(MapX, 8f, 650f, 58f));
            GUILayout.BeginHorizontal();
            GUILayout.Label(ExportText());

            if (GUILayout.Button(runner.Clock.IsPaused ? "계속" : "일시정지"))
                runner.SetPaused(!runner.Clock.IsPaused);

            if (GUILayout.Button(fast_mode ? "1배속" : "4배속"))
            {
                fast_mode = !fast_mode;
                runner.SetFastMode(fast_mode);
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();
        }

        void DrawMap()
        {
            foreach (var position in world.Map.Positions)
            {
                var rect = TileRect(position);
                DrawRect(rect, BorderColor);
                DrawRect(Inset(rect, 1f), SurfaceColor(world.Map.GetSurface(position)));

                var label = BuildingLabel(position);

                if (label.Length > 0)
                    GUI.Label(rect, label, map_label_style);
            }
        }

        void DrawRoutes()
        {
            for (var route_index = 0; route_index < world.Routes.Count; route_index++)
            {
                var color = RouteColors[route_index % RouteColors.Length];

                foreach (var tile in world.Routes[route_index].Tiles)
                    DrawRect(Inset(TileRect(tile), 5f), color);
            }
        }

        void DrawVessels()
        {
            foreach (var vessel in world.Vessels)
            {
                var status = world.Traffic.GetStatus(vessel.InstanceId);
                var rect = Inset(TileRect(vessel.Position), 2f);
                DrawRect(rect, BorderColor);
                DrawRect(Inset(rect, 1f), VesselColor(status));
                GUI.Label(
                    rect,
                    $"{ShortName(vessel)}\n{vessel.Cargo.Total}",
                    vessel_label_style);
            }
        }

        void EnsureStyles()
        {
            if (map_label_style != null)
                return;

            map_label_style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            map_label_style.normal.textColor = Color.white;

            vessel_label_style = new GUIStyle(map_label_style);
            vessel_label_style.fontSize = 10;
            vessel_label_style.normal.textColor = Color.black;
        }

        string ExportText()
        {
            var exports = world.Exports;

            if (exports.Status == ExportCampaignStatus.Succeeded)
                return "수출 성공 — 모든 주문 완료";

            if (exports.Status == ExportCampaignStatus.Failed)
                return "수출 실패 — 허용 실패 횟수 초과";

            var requirements = new StringBuilder();

            foreach (var requirement in exports.CurrentOrder.RequirementsPerMinute)
            {
                if (requirements.Length > 0)
                    requirements.Append(", ");

                requirements.Append(requirement.ItemId);
                requirements.Append(' ');
                requirements.Append(requirement.Amount);
                requirements.Append("/분");
            }

            return $"수출 {exports.CurrentOrderIndex + 1}/{exports.OrderCount}"
                + $" | {requirements}"
                + $" | 연속 성공 {exports.SuccessfulShipmentStreak}/"
                + ExportSystem.RequiredSuccessStreak
                + $" | 실패 {exports.FailedShipmentCount}/"
                + exports.CurrentOrder.MaximumFailedShipments
                + $" | 다음 수출선 {exports.RemainingTicks} tick";
        }

        string BuildingLabel(GridPosition position)
        {
            var building = world.Map.GetBuilding(position);

            if (building != null)
                return "B";

            if (world.Map.GetResource(position).HasValue)
                return "R";

            return string.Empty;
        }

        static Rect TileRect(GridPosition position)
        {
            return new Rect(
                MapX + position.X * CellSize,
                MapY + (PrototypeMapFactory.Height - 1 - position.Y) * CellSize,
                CellSize,
                CellSize);
        }

        static Rect Inset(Rect rect, float inset)
        {
            return new Rect(
                rect.x + inset,
                rect.y + inset,
                rect.width - inset * 2f,
                rect.height - inset * 2f);
        }

        static void DrawRect(Rect rect, Color color)
        {
            GUI.DrawTexture(
                rect,
                Texture2D.whiteTexture,
                ScaleMode.StretchToFill,
                true,
                0f,
                color,
                0f,
                0f);
        }

        static string ShortName(VesselState vessel)
        {
            return vessel.HasRoute
                ? vessel.Route.DisplayName.Substring(0, 1)
                : "-";
        }

        static Color SurfaceColor(SurfaceType surface)
        {
            switch (surface)
            {
                case SurfaceType.Water:
                    return new Color(0.25f, 0.6f, 0.95f);
                case SurfaceType.Sea:
                    return new Color(0.1f, 0.3f, 0.7f);
                default:
                    return new Color(0.35f, 0.65f, 0.3f);
            }
        }

        static Color VesselColor(TrafficStatus status)
        {
            switch (status)
            {
                case TrafficStatus.Following:
                    return Color.yellow;
                case TrafficStatus.OpposingTraffic:
                    return Color.red;
                case TrafficStatus.WaitingForMerge:
                case TrafficStatus.WaitingForOccupancy:
                    return new Color(1f, 0.45f, 0.1f);
                case TrafficStatus.Docked:
                    return Color.gray;
                default:
                    return Color.white;
            }
        }
    }
}
