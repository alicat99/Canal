using System.Collections.Generic;
using Canel.Game.Commands;
using Canel.Game.GridMap;
using UnityEngine;

namespace Canel.Game.Prototype
{
    public sealed class PrototypeCommandPanel : MonoBehaviour
    {
        readonly List<GridPosition> route_draft = new();

        GameApplication application;
        string route_id = "player_route";
        string route_name = "플레이어 호선";
        string vessel_id = "vessel-1";
        string building_id = "warehouse";
        string tile_x = "0";
        string tile_y = "0";
        string result_message = "Command API 준비";
        int building_sequence;

        public void Initialize(GameApplication application)
        {
            this.application = application;
        }

        void OnGUI()
        {
            GUILayout.BeginArea(new Rect(12f, 12f, 300f, 430f), "Canel 조작");

            GUILayout.Label("호선 ID / 이름");
            route_id = GUILayout.TextField(route_id);
            route_name = GUILayout.TextField(route_name);
            DrawCoordinateFields();

            if (GUILayout.Button("현재 타일 추가"))
            {
                if (TryCurrentPosition(out var position))
                {
                    route_draft.Add(position);
                    result_message = $"경로 타일 {route_draft.Count}개";
                }
                else
                {
                    result_message = "좌표는 정수여야 합니다.";
                }
            }

            if (GUILayout.Button("경로 초기화"))
                route_draft.Clear();

            if (GUILayout.Button("호선 저장"))
            {
                result_message = application.Execute(
                    new SetRouteCommand(route_id, route_name, route_draft.ToArray())).Message;
            }

            GUILayout.Label("선박 ID");
            vessel_id = GUILayout.TextField(vessel_id);

            if (GUILayout.Button("선박을 호선에 배정"))
            {
                result_message = application.Execute(
                    new AssignVesselCommand(vessel_id, route_id)).Message;
            }

            GUILayout.Label("건물 정의 ID");
            building_id = GUILayout.TextField(building_id);

            if (GUILayout.Button("현재 타일에 건설"))
            {
                if (TryCurrentPosition(out var position))
                {
                    building_sequence++;
                    result_message = application.Execute(
                        new BuildBuildingCommand(
                            $"{building_id}-{building_sequence}",
                            building_id,
                            position)).Message;
                }
                else
                {
                    result_message = "좌표는 정수여야 합니다.";
                }
            }

            GUILayout.Label(result_message);
            GUILayout.EndArea();
        }

        void DrawCoordinateFields()
        {
            GUILayout.Label("타일 X / Y");
            GUILayout.BeginHorizontal();
            tile_x = GUILayout.TextField(tile_x);
            tile_y = GUILayout.TextField(tile_y);
            GUILayout.EndHorizontal();
        }

        bool TryCurrentPosition(out GridPosition position)
        {
            var has_x = int.TryParse(tile_x, out var x);
            var has_y = int.TryParse(tile_y, out var y);
            position = new GridPosition(x, y);
            return has_x && has_y;
        }
    }
}
