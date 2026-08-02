using System.Collections;
using System.Collections.Generic;
using Canel.Game.Exports;
using Canel.Game.Production;
using Canel.Game.Prototype;
using Canel.Game.Research;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Canel.Game.PrototypeUI
{
    public sealed class ExportGoalCardView : MonoBehaviour
    {
        const float RequirementSpacing = 47f;
        const float LayoutDuration = 0.26f;
        const float GoalRevealDuration = 0.3f;
        const float FailurePulseSpeed = 7f;

        [SerializeField] TMP_Text order_name;
        [SerializeField] TMP_Text order_index;
        [SerializeField] RectTransform requirements_root;
        [SerializeField] ExportRequirementRowView requirement_prefab;
        [SerializeField] UiButtonView expansion_button;
        [SerializeField] RectTransform time_group;
        [SerializeField] UiProgressBar time_progress;
        [SerializeField] TMP_Text remaining_time;
        [SerializeField] RectTransform shipment_status_root;
        [SerializeField] TMP_Text shipment_status;
        [SerializeField] TMP_Text shipment_failure_status;
        [SerializeField] UiButtonView play_pause_button;
        [SerializeField] UiButtonView fast_button;

        readonly Dictionary<DefinitionId, RequirementEntry> requirement_entries = new();
        readonly List<RequirementEntry> ordered_entries = new();
        readonly Dictionary<DefinitionId, string> item_names = new();
        readonly List<CanvasGroup> goal_content_groups = new();

        PrototypeWorld world;
        SimulationRunner runner;
        RectTransform card_rect;
        RectTransform expansion_rect;
        RectTransform control_label_rect;
        RectTransform play_pause_rect;
        RectTransform fast_rect;
        GameObject time_label_object;
        GameObject time_progress_object;
        GameObject remaining_time_object;
        GameObject control_separator_object;
        Image[] success_circles;
        Coroutine requirement_transition;
        Coroutine card_transition;
        Coroutine goal_reveal_transition;
        string displayed_goal_key;
        bool goal_has_shipment_schedule = true;
        bool layout_initialized;
        bool failure_warning_pulsing;
        string guidance_message;

        public bool IsExpanded { get; private set; }
        public RectTransform RectTransform => card_rect != null
            ? card_rect
            : (RectTransform)transform;

        public void Initialize(PrototypeWorld prototype_world, SimulationRunner simulation_runner)
        {
            world = prototype_world;
            runner = simulation_runner;
            card_rect = (RectTransform)transform;
            expansion_rect = (RectTransform)expansion_button.transform;
            control_label_rect = (RectTransform)time_group.Find("Control Label");
            play_pause_rect = (RectTransform)play_pause_button.transform;
            fast_rect = (RectTransform)fast_button.transform;
            time_label_object = time_group.Find("Time Label").gameObject;
            time_progress_object = time_progress.gameObject;
            remaining_time_object = remaining_time.gameObject;
            control_separator_object = time_group.Find("Control Separator").gameObject;
            EnsureShipmentStatus();
            CollectGoalContent();

            foreach (var item in world.Items)
                item_names.Add(item.Id, item.DisplayName);

            expansion_button.Button.onClick.AddListener(ToggleExpansion);
            play_pause_button.Button.onClick.AddListener(TogglePlayback);
            fast_button.Button.onClick.AddListener(ToggleFastMode);
            runner.Ticked += OnTicked;
            world.PlayerInventory.Changed += Refresh;
            world.Campaign.Changed += Refresh;

            PrototypeUiFont.ApplyTo(gameObject);
            Refresh();
        }

        void OnDestroy()
        {
            if (runner != null)
                runner.Ticked -= OnTicked;

            if (world != null)
            {
                world.PlayerInventory.Changed -= Refresh;
                world.Campaign.Changed -= Refresh;
            }
        }

        void OnTicked(long tick)
        {
            Refresh();
        }

        void Update()
        {
            if (failure_warning_pulsing)
                ApplyFailureWarningPulse(Time.unscaledTime);
        }

        void Refresh()
        {
            var research_goal = world.Campaign.CurrentResearch;

            if (research_goal == null)
                RefreshExportGoal();
            else
                RefreshResearchGoal(research_goal);

            RefreshPlaybackControls();

            if (!string.IsNullOrEmpty(guidance_message))
                order_name.text = guidance_message;
        }

        public void SetGuidanceMessage(string message)
        {
            guidance_message = message;
            Refresh();
        }

        public void PrepareGoalReveal()
        {
            if (goal_content_groups.Count == 0)
            {
                card_rect ??= (RectTransform)transform;
                CollectGoalContent();
            }

            if (goal_reveal_transition != null)
            {
                StopCoroutine(goal_reveal_transition);
                goal_reveal_transition = null;
            }

            SetGoalContentAlpha(0f);
        }

        public void RevealGoal()
        {
            if (goal_reveal_transition != null)
                StopCoroutine(goal_reveal_transition);

            goal_reveal_transition = StartCoroutine(AnimateGoalReveal());
        }

        void RefreshExportGoal()
        {
            var exports = world.Exports;
            var order = exports.CurrentOrder;
            var goal_key = $"export:{order.Id.Value}";

            if (displayed_goal_key != goal_key)
            {
                RebuildRequirements(
                    order.RequirementsPerMinute,
                    goal_key,
                    true);
            }

            order_name.text = order.DisplayName;
            order_index.text =
                $"수출 {exports.CurrentOrderIndex + 1} / {exports.OrderCount}";

            RefreshExportRequirementRows(order.RequirementsPerMinute);

            var is_fast = runner.Clock.Speed > 1f;
            time_progress.SetProgress(
                (float)exports.RemainingTicks
                    / order.ShipmentIntervalTicks,
                !is_fast);
            remaining_time.text = FormatRemainingTime(
                exports.RemainingTicks,
                runner.Clock.TickSeconds);
            RefreshShipmentStatus();
        }

        void RefreshExportRequirementRows(
            IReadOnlyList<ItemAmount> requirements_per_minute)
        {
            var shipment_requirements = new ItemAmount[
                requirements_per_minute.Count];

            for (var index = 0;
                 index < requirements_per_minute.Count;
                 index++)
            {
                var requirement = requirements_per_minute[index];
                shipment_requirements[index] = new ItemAmount(
                    requirement.ItemId,
                    world.Exports.GetShipmentRequirement(
                        requirement.ItemId));
            }

            var ordered_requirements = ExportRequirementOrdering.ByCompletion(
                shipment_requirements,
                world.PlayerInventory.GetQuantity);
            var order_changed = false;

            for (var i = 0; i < ordered_requirements.Count; i++)
            {
                var requirement = ordered_requirements[i];
                var entry = requirement_entries[requirement.ItemId];
                entry.Row.Bind(
                    requirement.ItemId,
                    item_names[requirement.ItemId],
                    world.PlayerInventory.GetQuantity(requirement.ItemId),
                    requirement.Amount);

                if (ordered_entries[i] == entry)
                    continue;

                ordered_entries.Remove(entry);
                ordered_entries.Insert(i, entry);
                order_changed = true;
            }

            if (order_changed || !layout_initialized)
                ApplyRequirementLayout(layout_initialized);
        }

        void RefreshShipmentStatus()
        {
            var exports = world.Exports;

            for (var index = 0; index < success_circles.Length; index++)
            {
                success_circles[index].color =
                    index < exports.SuccessfulShipmentStreak
                        ? PrototypeUiPalette.Teal
                        : PrototypeUiPalette.Line;
            }

            shipment_status.text =
                $"연속 {exports.SuccessfulShipmentStreak}회 성공";
            shipment_failure_status.text =
                $"실패 {exports.FailedShipmentCount}/"
                + exports.CurrentOrder.MaximumFailedShipments;
            failure_warning_pulsing =
                exports.IsNextShipmentFailureFatal;

            if (failure_warning_pulsing)
                ApplyFailureWarningPulse(Time.unscaledTime);
            else
                shipment_failure_status.color = PrototypeUiPalette.MutedInk;
        }

        void EnsureShipmentStatus()
        {
            var old_export = time_group.Find("Export");

            if (old_export != null)
                old_export.gameObject.SetActive(false);

            if (shipment_status_root == null)
                CreateShipmentStatus();
            else if (shipment_failure_status == null)
                CreateShipmentFailureStatus();

            var status_rect = (RectTransform)shipment_status.transform;
            status_rect.offsetMin = new Vector2(72f, 0f);
            status_rect.offsetMax = new Vector2(-76f, 0f);
            success_circles = shipment_status_root
                .GetComponentsInChildren<Image>(true);
        }

        void CreateShipmentStatus()
        {
            var root = new GameObject(
                "Shipment Status",
                typeof(RectTransform));
            shipment_status_root = (RectTransform)root.transform;
            shipment_status_root.SetParent(time_group, false);
            shipment_status_root.anchorMin =
                shipment_status_root.anchorMax =
                shipment_status_root.pivot = new Vector2(0f, 1f);
            shipment_status_root.anchoredPosition =
                new Vector2(16f, -55f);
            shipment_status_root.sizeDelta = new Vector2(230f, 34f);

            for (var index = 0;
                 index < ExportSystem.RequiredSuccessStreak;
                 index++)
            {
                var circle_object = new GameObject(
                    $"Success {index + 1}",
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image));
                var circle_rect =
                    (RectTransform)circle_object.transform;
                circle_rect.SetParent(shipment_status_root, false);
                circle_rect.anchorMin =
                    circle_rect.anchorMax = new Vector2(0f, 0.5f);
                circle_rect.pivot = new Vector2(0f, 0.5f);
                circle_rect.anchoredPosition =
                    new Vector2(index * 22f, 0f);
                circle_rect.sizeDelta = Vector2.one * 16f;
                var image = circle_object.GetComponent<Image>();
                image.sprite = GetComponent<Image>().sprite;
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 8f;
                image.raycastTarget = false;
            }

            var text_object = new GameObject(
                "Status",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            var text_rect = (RectTransform)text_object.transform;
            text_rect.SetParent(shipment_status_root, false);
            text_rect.anchorMin = new Vector2(0f, 0f);
            text_rect.anchorMax = new Vector2(1f, 1f);
            text_rect.offsetMin = new Vector2(72f, 0f);
            text_rect.offsetMax = new Vector2(-76f, 0f);
            shipment_status = text_object.GetComponent<TMP_Text>();
            shipment_status.fontSize = 11f;
            shipment_status.fontStyle = FontStyles.Bold;
            shipment_status.alignment = TextAlignmentOptions.MidlineLeft;
            shipment_status.color = PrototypeUiPalette.MutedInk;
            shipment_status.raycastTarget = false;

            CreateShipmentFailureStatus();
        }

        void CreateShipmentFailureStatus()
        {
            var text_object = new GameObject(
                "Failure",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(TextMeshProUGUI));
            var text_rect = (RectTransform)text_object.transform;
            text_rect.SetParent(shipment_status_root, false);
            text_rect.anchorMin = Vector2.zero;
            text_rect.anchorMax = Vector2.one;
            text_rect.offsetMin = new Vector2(156f, 0f);
            text_rect.offsetMax = Vector2.zero;
            shipment_failure_status = text_object.GetComponent<TMP_Text>();
            shipment_failure_status.fontSize = 11f;
            shipment_failure_status.fontStyle = FontStyles.Bold;
            shipment_failure_status.alignment =
                TextAlignmentOptions.MidlineLeft;
            shipment_failure_status.color = PrototypeUiPalette.MutedInk;
            shipment_failure_status.raycastTarget = false;
        }

        void ApplyFailureWarningPulse(float time)
        {
            var wave = (Mathf.Sin(time * FailurePulseSpeed) + 1f) * 0.5f;
            shipment_failure_status.color = Color.Lerp(
                PrototypeUiPalette.Coral,
                PrototypeUiPalette.Danger,
                wave);
        }

        void CollectGoalContent()
        {
            for (var index = 0; index < card_rect.childCount; index++)
            {
                var child = card_rect.GetChild(index).gameObject;
                var group = child.GetComponent<CanvasGroup>();

                if (group == null)
                    group = child.AddComponent<CanvasGroup>();

                goal_content_groups.Add(group);
            }
        }

        IEnumerator AnimateGoalReveal()
        {
            var elapsed = 0f;

            while (elapsed < GoalRevealDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                SetGoalContentAlpha(Ease(elapsed / GoalRevealDuration));
                yield return null;
            }

            SetGoalContentAlpha(1f);
            goal_reveal_transition = null;
        }

        void SetGoalContentAlpha(float alpha)
        {
            foreach (var group in goal_content_groups)
                group.alpha = alpha;
        }

        void RefreshResearchGoal(ResearchDefinition research_goal)
        {
            var goal_key = $"research:{research_goal.Id.Value}";

            if (displayed_goal_key != goal_key)
                RebuildRequirements(research_goal.Costs, goal_key, false);

            order_name.text = $"{research_goal.DisplayName} 연구하기";
            order_index.text = "연구 목표";
            RefreshRequirementRows(research_goal.Costs);
        }

        void RefreshRequirementRows(IReadOnlyList<ItemAmount> requirements)
        {
            var ordered_requirements = ExportRequirementOrdering.ByCompletion(
                requirements,
                world.PlayerInventory.GetQuantity);
            var order_changed = false;

            for (var i = 0; i < ordered_requirements.Count; i++)
            {
                var requirement = ordered_requirements[i];
                var entry = requirement_entries[requirement.ItemId];
                entry.Row.Bind(
                    requirement.ItemId,
                    item_names[requirement.ItemId],
                    world.PlayerInventory.GetQuantity(requirement.ItemId),
                    requirement.Amount);

                if (ordered_entries[i] == entry)
                    continue;

                ordered_entries.Remove(entry);
                ordered_entries.Insert(i, entry);
                order_changed = true;
            }

            if (order_changed || !layout_initialized)
                ApplyRequirementLayout(layout_initialized);
        }

        void RefreshPlaybackControls()
        {
            var is_paused = runner.Clock.IsPaused;
            var is_fast = runner.Clock.Speed > 1f;
            play_pause_button.SetLabel(is_paused ? ">" : "II");
            play_pause_button.SetSelected(is_paused);
            fast_button.SetLabel(is_fast ? "x1" : "x4");
            fast_button.SetSelected(!is_paused && is_fast);
        }

        void RebuildRequirements(
            IReadOnlyList<ItemAmount> requirements,
            string goal_key,
            bool has_shipment_schedule)
        {
            foreach (var entry in ordered_entries)
                Destroy(entry.Row.gameObject);

            requirement_entries.Clear();
            ordered_entries.Clear();

            foreach (var requirement in requirements)
            {
                var row = Instantiate(requirement_prefab, requirements_root);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition =
                    new Vector2(0f, -ordered_entries.Count * RequirementSpacing);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                var entry = new RequirementEntry(
                    requirement.ItemId,
                    row,
                    row.gameObject.AddComponent<CanvasGroup>());
                requirement_entries.Add(requirement.ItemId, entry);
                ordered_entries.Add(entry);
            }

            IsExpanded = false;
            layout_initialized = false;
            displayed_goal_key = goal_key;
            goal_has_shipment_schedule = has_shipment_schedule;
            ApplyGoalChrome();
            RefreshRequirementRows(requirements);
            ApplyCardLayout(false);
        }

        void ApplyGoalChrome()
        {
            time_label_object.SetActive(goal_has_shipment_schedule);
            time_progress_object.SetActive(goal_has_shipment_schedule);
            remaining_time_object.SetActive(goal_has_shipment_schedule);
            control_separator_object.SetActive(goal_has_shipment_schedule);
            shipment_status_root.gameObject.SetActive(goal_has_shipment_schedule);
            var control_y = goal_has_shipment_schedule ? -57f : -10f;
            control_label_rect.gameObject.SetActive(!goal_has_shipment_schedule);
            control_label_rect.anchoredPosition = new Vector2(
                goal_has_shipment_schedule ? 150f : 16f,
                control_y);
            play_pause_rect.anchoredPosition = new Vector2(260f, control_y);
            fast_rect.anchoredPosition = new Vector2(332f, control_y);
        }

        public void Collapse()
        {
            if (!IsExpanded)
                return;

            IsExpanded = false;
            ApplyRequirementLayout(true);
            ApplyCardLayout(true);
        }

        public bool ContainsScreenPoint(Vector2 screen_point)
        {
            return RectTransformUtility.RectangleContainsScreenPoint(
                card_rect,
                screen_point,
                null);
        }

        void ToggleExpansion()
        {
            if (ordered_entries.Count <= 3)
                return;

            IsExpanded = !IsExpanded;
            ApplyRequirementLayout(true);
            ApplyCardLayout(true);
        }

        void ApplyRequirementLayout(bool animated)
        {
            if (requirement_transition != null)
                StopCoroutine(requirement_transition);

            var layout = ExportGoalCardLayout.Calculate(
                ordered_entries.Count,
                IsExpanded,
                goal_has_shipment_schedule);

            foreach (var entry in ordered_entries)
                entry.CaptureStart();

            for (var i = 0; i < ordered_entries.Count; i++)
            {
                var visible = i < layout.VisibleRequirementCount;
                var target_index = visible
                    ? i
                    : Mathf.Max(0, layout.VisibleRequirementCount - 1);
                ordered_entries[i].SetTarget(
                    new Vector2(0f, -target_index * RequirementSpacing),
                    visible ? 1f : 0f);
            }

            if (animated)
                requirement_transition = StartCoroutine(AnimateRequirements());
            else
                ApplyRequirementProgress(1f);

            layout_initialized = true;
        }

        IEnumerator AnimateRequirements()
        {
            var elapsed = 0f;

            while (elapsed < LayoutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                ApplyRequirementProgress(Ease(elapsed / LayoutDuration));
                yield return null;
            }

            ApplyRequirementProgress(1f);
            requirement_transition = null;
        }

        void ApplyRequirementProgress(float progress)
        {
            foreach (var entry in ordered_entries)
                entry.Apply(progress);
        }

        void ApplyCardLayout(bool animated)
        {
            if (card_transition != null)
                StopCoroutine(card_transition);

            var layout = ExportGoalCardLayout.Calculate(
                ordered_entries.Count,
                IsExpanded,
                goal_has_shipment_schedule);
            expansion_button.gameObject.SetActive(layout.CanExpand);
            expansion_button.SetLabel(
                IsExpanded ? "접기" : $"전체 {ordered_entries.Count}");
            requirements_root.sizeDelta = new Vector2(
                requirements_root.sizeDelta.x,
                layout.RequirementsHeight);

            var target_expand_position =
                new Vector2(284f, -layout.ExpandButtonTop);
            var target_time_position =
                new Vector2(0f, -layout.TimeGroupTop);
            var target_card_size =
                new Vector2(card_rect.sizeDelta.x, layout.CardHeight);

            if (animated)
            {
                card_transition = StartCoroutine(AnimateCardLayout(
                    target_expand_position,
                    target_time_position,
                    target_card_size));
                return;
            }

            expansion_rect.anchoredPosition = target_expand_position;
            time_group.anchoredPosition = target_time_position;
            card_rect.sizeDelta = target_card_size;
        }

        IEnumerator AnimateCardLayout(
            Vector2 target_expand_position,
            Vector2 target_time_position,
            Vector2 target_card_size)
        {
            var start_expand_position = expansion_rect.anchoredPosition;
            var start_time_position = time_group.anchoredPosition;
            var start_card_size = card_rect.sizeDelta;
            var elapsed = 0f;

            while (elapsed < LayoutDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                var progress = Ease(elapsed / LayoutDuration);
                expansion_rect.anchoredPosition = Vector2.Lerp(
                    start_expand_position,
                    target_expand_position,
                    progress);
                time_group.anchoredPosition = Vector2.Lerp(
                    start_time_position,
                    target_time_position,
                    progress);
                card_rect.sizeDelta = Vector2.Lerp(
                    start_card_size,
                    target_card_size,
                    progress);
                yield return null;
            }

            expansion_rect.anchoredPosition = target_expand_position;
            time_group.anchoredPosition = target_time_position;
            card_rect.sizeDelta = target_card_size;
            card_transition = null;
        }

        public void TogglePlayback()
        {
            runner.SetPaused(!runner.Clock.IsPaused);
            Refresh();
        }

        void ToggleFastMode()
        {
            runner.SetPaused(false);
            runner.SetFastMode(runner.Clock.Speed <= 1f);
            Refresh();
        }

        static string FormatRemainingTime(int remaining_ticks, float tick_seconds)
        {
            var seconds = Mathf.CeilToInt(remaining_ticks * tick_seconds);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }

        static float Ease(float progress)
        {
            progress = Mathf.Clamp01(progress);
            return 1f - Mathf.Pow(1f - progress, 3f);
        }

        sealed class RequirementEntry
        {
            Vector2 start_position;
            Vector2 target_position;
            float start_alpha;
            float target_alpha;

            public RequirementEntry(
                DefinitionId item_id,
                ExportRequirementRowView row,
                CanvasGroup canvas_group)
            {
                ItemId = item_id;
                Row = row;
                CanvasGroup = canvas_group;
            }

            public DefinitionId ItemId { get; }
            public ExportRequirementRowView Row { get; }
            public CanvasGroup CanvasGroup { get; }

            public void CaptureStart()
            {
                start_position = ((RectTransform)Row.transform).anchoredPosition;
                start_alpha = CanvasGroup.alpha;
            }

            public void SetTarget(Vector2 position, float alpha)
            {
                target_position = position;
                target_alpha = alpha;
                CanvasGroup.interactable = false;
                CanvasGroup.blocksRaycasts = false;
            }

            public void Apply(float progress)
            {
                ((RectTransform)Row.transform).anchoredPosition = Vector2.Lerp(
                    start_position,
                    target_position,
                    progress);
                CanvasGroup.alpha = Mathf.Lerp(
                    start_alpha,
                    target_alpha,
                    progress);
            }
        }
    }
}
