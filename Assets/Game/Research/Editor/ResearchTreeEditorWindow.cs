using UnityEditor;
using UnityEngine;

namespace Canel.Game.Research.Editor
{
    public sealed class ResearchTreeEditorWindow : EditorWindow
    {
        const float ToolbarHeight = 34f;
        const float InspectorWidth = 320f;
        const float NodeWidth = 150f;
        const float NodeHeight = 72f;

        ResearchCatalogAsset catalog;
        ResearchNodeAsset selected;
        ResearchNodeAsset connection_source;
        ResearchNodeAsset dragged;
        Vector2 drag_offset;
        Vector2 pan;
        float zoom = 1f;
        string status;

        [MenuItem("Canel/Research/Research Tree Editor")]
        public static void Open()
        {
            var window = GetWindow<ResearchTreeEditorWindow>("Research Tree");
            window.minSize = new Vector2(900f, 600f);
            window.catalog = Selection.activeObject as ResearchCatalogAsset
                ?? AssetDatabase.LoadAssetAtPath<ResearchCatalogAsset>(
                    PrototypeResearchCatalogBuilder.CatalogPath);
            window.FrameAll();
        }

        void OnGUI()
        {
            DrawToolbar();

            if (catalog == null)
            {
                EditorGUI.HelpBox(
                    new Rect(16f, 52f, position.width - 32f, 48f),
                    "ResearchCatalog 에셋을 선택하세요.",
                    MessageType.Info);
                return;
            }

            var canvas = new Rect(
                0f,
                ToolbarHeight,
                position.width - InspectorWidth,
                position.height - ToolbarHeight);
            var inspector = new Rect(
                position.width - InspectorWidth,
                ToolbarHeight,
                InspectorWidth,
                position.height - ToolbarHeight);

            DrawCanvas(canvas);
            DrawInspector(inspector);
            HandleCanvasInput(canvas);

            if (GUI.changed)
                Repaint();
        }

        void DrawToolbar()
        {
            GUILayout.BeginHorizontal(EditorStyles.toolbar);
            var next_catalog = (ResearchCatalogAsset)EditorGUILayout.ObjectField(
                catalog,
                typeof(ResearchCatalogAsset),
                false,
                GUILayout.Width(260f));

            if (next_catalog != catalog)
            {
                catalog = next_catalog;
                selected = null;
                connection_source = null;
                FrameAll();
            }

            GUI.enabled = catalog != null;

            if (GUILayout.Button("+ 연구", EditorStyles.toolbarButton))
                AddNode();

            if (GUILayout.Button("전체 보기", EditorStyles.toolbarButton))
                FrameAll();

            if (GUILayout.Button("검증", EditorStyles.toolbarButton))
            {
                status = catalog.TryValidate(out var error)
                    ? "연구 트리가 유효합니다."
                    : error;
            }

            GUI.enabled = selected != null;

            if (GUILayout.Button("후속 연결", EditorStyles.toolbarButton))
            {
                connection_source = selected;
                status = "후속 연구로 연결할 노드를 클릭하세요.";
            }

            GUI.enabled = true;
            GUILayout.FlexibleSpace();

            if (!string.IsNullOrEmpty(status))
                GUILayout.Label(status, EditorStyles.miniLabel);

            GUILayout.EndHorizontal();
        }

        void DrawCanvas(Rect canvas)
        {
            EditorGUI.DrawRect(canvas, new Color(0.075f, 0.09f, 0.085f));
            DrawGrid(canvas, 24f * zoom, new Color(1f, 1f, 1f, 0.035f));
            DrawGrid(canvas, 120f * zoom, new Color(1f, 1f, 1f, 0.07f));

            GUI.BeginClip(canvas);
            Handles.BeginGUI();

            foreach (var node in catalog.Nodes)
            foreach (var prerequisite_id in node.PrerequisiteIds)
            {
                var prerequisite = FindNode(prerequisite_id);

                if (prerequisite != null)
                    DrawConnection(NodeRect(prerequisite, canvas), NodeRect(node, canvas));
            }

            Handles.EndGUI();

            foreach (var node in catalog.Nodes)
                DrawNode(node, NodeRect(node, canvas));

            GUI.EndClip();
        }

        void DrawGrid(Rect canvas, float spacing, Color color)
        {
            if (spacing < 8f)
                return;

            Handles.BeginGUI();
            Handles.color = color;
            var offset = new Vector2(
                Mathf.Repeat(pan.x, spacing),
                Mathf.Repeat(pan.y, spacing));

            for (var x = offset.x; x < canvas.width; x += spacing)
                Handles.DrawLine(
                    new Vector3(x, canvas.y),
                    new Vector3(x, canvas.yMax));

            for (var y = canvas.y + offset.y; y < canvas.yMax; y += spacing)
                Handles.DrawLine(
                    new Vector3(canvas.x, y),
                    new Vector3(canvas.xMax, y));

            Handles.EndGUI();
        }

        void DrawConnection(Rect from, Rect to)
        {
            var start = new Vector3(from.center.x, from.yMax);
            var end = new Vector3(to.center.x, to.y);
            var tangent = Mathf.Max(48f, Mathf.Abs(end.y - start.y) * 0.45f);
            Handles.DrawBezier(
                start,
                end,
                start + Vector3.up * tangent,
                end + Vector3.down * tangent,
                new Color(0.91f, 0.77f, 0.42f, 0.86f),
                null,
                2f);
        }

        void DrawNode(ResearchNodeAsset node, Rect rect)
        {
            var is_selected = ReferenceEquals(node, selected);
            var is_source = ReferenceEquals(node, connection_source);
            var background = is_source
                ? new Color(0.14f, 0.62f, 0.56f)
                : is_selected
                    ? new Color(0.91f, 0.44f, 0.32f)
                    : new Color(0.17f, 0.2f, 0.19f);
            EditorGUI.DrawRect(rect, background);
            EditorGUI.DrawRect(
                new Rect(rect.x, rect.y, rect.width, 3f),
                new Color(0.91f, 0.77f, 0.42f));

            var icon_rect = new Rect(rect.x + 8f, rect.y + 12f, 44f, 44f);

            if (node.Icon != null)
                GUI.DrawTexture(icon_rect, node.Icon.texture, ScaleMode.ScaleToFit, true);

            var label_rect = new Rect(
                rect.x + 58f,
                rect.y + 13f,
                rect.width - 66f,
                22f);
            var id_rect = new Rect(
                label_rect.x,
                label_rect.y + 24f,
                label_rect.width,
                18f);
            var style = new GUIStyle(EditorStyles.boldLabel)
            {
                normal = { textColor = Color.white },
                clipping = TextClipping.Clip
            };
            var id_style = new GUIStyle(EditorStyles.miniLabel)
            {
                normal = { textColor = new Color(1f, 1f, 1f, 0.62f) },
                clipping = TextClipping.Clip
            };
            GUI.Label(label_rect, node.DisplayName, style);
            GUI.Label(id_rect, node.Id, id_style);
        }

        void DrawInspector(Rect inspector)
        {
            EditorGUI.DrawRect(inspector, new Color(0.14f, 0.15f, 0.145f));
            GUILayout.BeginArea(new Rect(
                inspector.x + 12f,
                inspector.y + 12f,
                inspector.width - 24f,
                inspector.height - 24f));

            if (selected == null)
            {
                EditorGUILayout.HelpBox(
                    "노드를 선택하면 연구 정보와 선행 관계를 편집할 수 있습니다.",
                    MessageType.Info);
                GUILayout.EndArea();
                return;
            }

            EditorGUILayout.LabelField("연구 정보", EditorStyles.boldLabel);
            var next_id = EditorGUILayout.TextField("ID", selected.Id);

            if (next_id != selected.Id)
            {
                Undo.RecordObject(catalog, "Rename Research");

                if (!catalog.TryRenameNode(selected, next_id, out status))
                    GUI.FocusControl(null);

                EditorUtility.SetDirty(catalog);
            }

            var serialized = new SerializedObject(catalog);
            var node_property = FindSelectedProperty(serialized);

            if (node_property != null)
            {
                serialized.Update();
                EditorGUILayout.PropertyField(
                    node_property.FindPropertyRelative("display_name"));
                EditorGUILayout.PropertyField(
                    node_property.FindPropertyRelative("description"));
                EditorGUILayout.PropertyField(
                    node_property.FindPropertyRelative("icon"));
                EditorGUILayout.PropertyField(
                    node_property.FindPropertyRelative("costs"),
                    true);
                serialized.ApplyModifiedProperties();
            }

            EditorGUILayout.Space(12f);
            EditorGUILayout.LabelField("선행 연구", EditorStyles.boldLabel);

            foreach (var prerequisite_id in selected.PrerequisiteIds)
            {
                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField(prerequisite_id);

                if (GUILayout.Button("제거", GUILayout.Width(52f)))
                {
                    Undo.RecordObject(catalog, "Remove Research Link");
                    selected.RemovePrerequisite(prerequisite_id);
                    EditorUtility.SetDirty(catalog);
                    status = "선행 연구 연결을 제거했습니다.";
                    GUIUtility.ExitGUI();
                }

                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(12f);
            var previous_color = GUI.backgroundColor;
            GUI.backgroundColor = new Color(0.85f, 0.32f, 0.26f);

            if (GUILayout.Button("연구 삭제"))
                DeleteSelected();

            GUI.backgroundColor = previous_color;
            GUILayout.EndArea();
        }

        void HandleCanvasInput(Rect canvas)
        {
            var current = Event.current;

            if (!canvas.Contains(current.mousePosition))
                return;

            if (current.type == EventType.ScrollWheel)
            {
                var local_pointer = current.mousePosition - canvas.position;
                var graph_before = (local_pointer - pan) / zoom;
                zoom = Mathf.Clamp(
                    zoom * (current.delta.y > 0f ? 0.9f : 1.1f),
                    0.45f,
                    1.8f);
                pan = local_pointer - graph_before * zoom;
                current.Use();
                return;
            }

            if (current.type == EventType.MouseDrag
                && (current.button == 2
                    || current.button == 0 && current.alt))
            {
                pan += current.delta;
                current.Use();
                return;
            }

            var local = current.mousePosition - canvas.position;

            if (current.type == EventType.MouseDown && current.button == 0)
            {
                var node = FindNodeAt(local, canvas);

                if (connection_source != null && node != null)
                {
                    Undo.RecordObject(catalog, "Connect Research");

                    if (catalog.TryAddPrerequisite(
                            node,
                            connection_source,
                            out status))
                    {
                        status = $"{connection_source.DisplayName} → {node.DisplayName} 연결";
                        EditorUtility.SetDirty(catalog);
                    }

                    connection_source = null;
                    selected = node;
                    current.Use();
                    return;
                }

                selected = node;
                dragged = node;

                if (node != null)
                {
                    Undo.RecordObject(catalog, "Move Research");
                    drag_offset = node.Position - (local - pan) / zoom;
                }

                current.Use();
            }
            else if (current.type == EventType.MouseDrag
                     && current.button == 0
                     && dragged != null)
            {
                dragged.SetPosition((local - pan) / zoom + drag_offset);
                EditorUtility.SetDirty(catalog);
                current.Use();
            }
            else if (current.type == EventType.MouseUp && current.button == 0)
            {
                dragged = null;
                current.Use();
            }
        }

        void AddNode()
        {
            Undo.RecordObject(catalog, "Add Research");
            selected = catalog.AddNode();
            selected.SetPosition(-pan / zoom);
            EditorUtility.SetDirty(catalog);
            status = "새 연구를 추가했습니다.";
        }

        void DeleteSelected()
        {
            Undo.RecordObject(catalog, "Delete Research");
            catalog.RemoveNode(selected);
            selected = null;
            connection_source = null;
            EditorUtility.SetDirty(catalog);
            status = "연구를 삭제했습니다.";
            GUIUtility.ExitGUI();
        }

        void FrameAll()
        {
            if (catalog == null || catalog.Nodes.Count == 0)
            {
                pan = Vector2.zero;
                zoom = 1f;
                return;
            }

            var minimum = catalog.Nodes[0].Position;
            var maximum = minimum;

            foreach (var node in catalog.Nodes)
            {
                minimum = Vector2.Min(minimum, node.Position);
                maximum = Vector2.Max(maximum, node.Position);
            }

            var canvas_size = new Vector2(
                Mathf.Max(1f, position.width - InspectorWidth),
                Mathf.Max(1f, position.height - ToolbarHeight));
            var graph_size = maximum - minimum + new Vector2(300f, 180f);
            zoom = Mathf.Clamp(
                Mathf.Min(canvas_size.x / graph_size.x, canvas_size.y / graph_size.y),
                0.45f,
                1.25f);
            pan = canvas_size * 0.5f - (minimum + maximum) * 0.5f * zoom;
        }

        Rect NodeRect(ResearchNodeAsset node, Rect canvas)
        {
            var center = node.Position * zoom + pan;
            var size = new Vector2(NodeWidth, NodeHeight) * zoom;
            return new Rect(center - size * 0.5f, size);
        }

        ResearchNodeAsset FindNodeAt(Vector2 local, Rect canvas)
        {
            for (var index = catalog.Nodes.Count - 1; index >= 0; index--)
            {
                var node = catalog.Nodes[index];

                if (NodeRect(node, canvas).Contains(local))
                    return node;
            }

            return null;
        }

        ResearchNodeAsset FindNode(string id)
        {
            foreach (var node in catalog.Nodes)
            {
                if (node.Id == id)
                    return node;
            }

            return null;
        }

        SerializedProperty FindSelectedProperty(SerializedObject serialized)
        {
            var nodes = serialized.FindProperty("nodes");

            for (var index = 0; index < catalog.Nodes.Count; index++)
            {
                if (ReferenceEquals(catalog.Nodes[index], selected))
                    return nodes.GetArrayElementAtIndex(index);
            }

            return null;
        }
    }
}
