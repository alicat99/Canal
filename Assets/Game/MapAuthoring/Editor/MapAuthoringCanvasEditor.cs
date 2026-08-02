using Canel.Game.GridMap;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Canel.Game.MapAuthoring.Editor
{
    [CustomEditor(typeof(MapAuthoringCanvas))]
    public sealed class MapAuthoringCanvasEditor : UnityEditor.Editor
    {
        const string PrototypeScenePath = "Assets/Game/Prototype/Prototype.unity";

        GridPosition last_painted;
        bool has_last_painted;

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            var canvas = (MapAuthoringCanvas)target;

            if (canvas.Map == null)
            {
                EditorGUILayout.HelpBox(
                    "편집할 Map Definition 에셋을 지정하세요.",
                    MessageType.Error);
                return;
            }

            if (canvas.Map.TryValidate(out var message))
                EditorGUILayout.HelpBox("맵 구성이 유효합니다.", MessageType.Info);
            else
                EditorGUILayout.HelpBox(message, MessageType.Warning);

            DrawInitialCamera(canvas);
            EditorGUILayout.Space();
            EditorGUILayout.LabelField(
                "Scene 뷰에서 왼쪽 클릭 또는 드래그로 현재 Brush를 칠합니다.",
                EditorStyles.wordWrappedLabel);

            if (GUILayout.Button("Prototype Scene 열기"))
                EditorSceneManager.OpenScene(PrototypeScenePath);
        }

        void DrawInitialCamera(MapAuthoringCanvas canvas)
        {
            var map = canvas.Map;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("초기 카메라", EditorStyles.boldLabel);
            var override_camera = EditorGUILayout.Toggle(
                "직접 설정",
                map.OverridesInitialCamera);
            var position = EditorGUILayout.Vector2Field(
                "중심 좌표",
                map.InitialCameraPosition);
            var size = EditorGUILayout.FloatField(
                "줌 크기",
                map.InitialCameraOrthographicSize);

            if (override_camera != map.OverridesInitialCamera
                || position != map.InitialCameraPosition
                || !Mathf.Approximately(
                    size,
                    map.InitialCameraOrthographicSize))
            {
                Undo.RecordObject(map, "Configure Initial Camera");
                map.ConfigureInitialCamera(
                    override_camera,
                    position,
                    Mathf.Max(0.1f, size));
                EditorUtility.SetDirty(map);
            }

            if (!GUILayout.Button("현재 Scene 뷰로 설정"))
                return;

            var scene_view = SceneView.lastActiveSceneView;

            if (scene_view == null)
                return;

            var local_focus = canvas.transform.InverseTransformPoint(
                scene_view.pivot);
            var grid_focus = new Vector2(
                local_focus.x / canvas.CellSize,
                local_focus.y / canvas.CellSize);
            var grid_size = scene_view.size / canvas.CellSize;
            Undo.RecordObject(map, "Capture Initial Camera");
            map.ConfigureInitialCamera(true, grid_focus, grid_size);
            EditorUtility.SetDirty(map);
        }

        void OnSceneGUI()
        {
            var canvas = (MapAuthoringCanvas)target;

            if (canvas.Map == null)
                return;

            var current = Event.current;
            var control_id = GUIUtility.GetControlID(
                "Canel Map Paint".GetHashCode(),
                FocusType.Passive);

            if (current.type == EventType.Layout)
                HandleUtility.AddDefaultControl(control_id);

            if (current.alt || current.button != 0)
                return;

            if (current.type == EventType.MouseDown)
            {
                GUIUtility.hotControl = control_id;
                Undo.RecordObject(canvas.Map, "Paint Canel Map");
                has_last_painted = false;
                PaintAtMouse(canvas, current.mousePosition);
                current.Use();
            }
            else if (current.type == EventType.MouseDrag
                     && GUIUtility.hotControl == control_id)
            {
                PaintAtMouse(canvas, current.mousePosition);
                current.Use();
            }
            else if (current.type == EventType.MouseUp
                     && GUIUtility.hotControl == control_id)
            {
                GUIUtility.hotControl = 0;
                has_last_painted = false;
                current.Use();
            }
        }

        void PaintAtMouse(MapAuthoringCanvas canvas, Vector2 mouse_position)
        {
            var ray = HandleUtility.GUIPointToWorldRay(mouse_position);
            var plane = new Plane(canvas.transform.forward, canvas.transform.position);

            if (!plane.Raycast(ray, out var distance))
                return;

            var local = canvas.transform.InverseTransformPoint(
                ray.GetPoint(distance));
            var position = new GridPosition(
                Mathf.RoundToInt(local.x / canvas.CellSize),
                Mathf.RoundToInt(local.y / canvas.CellSize));

            if (!canvas.Map.Contains(position)
                || has_last_painted && last_painted.Equals(position))
            {
                return;
            }

            canvas.Paint(position);
            last_painted = position;
            has_last_painted = true;
            EditorUtility.SetDirty(canvas.Map);
            SceneView.RepaintAll();
        }
    }
}
