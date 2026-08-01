using System.Collections;
using System.Collections.Generic;
using Canel.Game.Exports;
using Canel.Game.Prototype;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ExportGoalCardView : MonoBehaviour
    {
        const float RequirementSpacing = 47f;
        const float LayoutDuration = 0.26f;

        [SerializeField] TMP_Text order_name;
        [SerializeField] TMP_Text order_index;
        [SerializeField] RectTransform requirements_root;
        [SerializeField] ExportRequirementRowView requirement_prefab;
        [SerializeField] UiButtonView expansion_button;
        [SerializeField] RectTransform time_group;
        [SerializeField] UiProgressBar time_progress;
        [SerializeField] TMP_Text remaining_time;
        [SerializeField] UiButtonView pause_button;
        [SerializeField] UiButtonView play_button;
        [SerializeField] UiButtonView fast_button;
        [SerializeField] UiButtonView export_button;

        readonly Dictionary<DefinitionId, RequirementEntry> requirement_entries = new();
        readonly List<RequirementEntry> ordered_entries = new();
        readonly Dictionary<DefinitionId, string> item_names = new();

        PrototypeWorld world;
        SimulationRunner runner;
        RectTransform card_rect;
        RectTransform expansion_rect;
        Coroutine requirement_transition;
        Coroutine card_transition;
        int displayed_order_index = -1;
        bool layout_initialized;

        public bool IsExpanded { get; private set; }

        public void Initialize(PrototypeWorld prototype_world, SimulationRunner simulation_runner)
        {
            world = prototype_world;
            runner = simulation_runner;
            card_rect = (RectTransform)transform;
            expansion_rect = (RectTransform)expansion_button.transform;

            foreach (var item in world.Items)
                item_names.Add(item.Id, item.DisplayName);

            expansion_button.Button.onClick.AddListener(ToggleExpansion);
            pause_button.Button.onClick.AddListener(Pause);
            play_button.Button.onClick.AddListener(Play);
            fast_button.Button.onClick.AddListener(PlayFast);
            export_button.Button.onClick.AddListener(ExportCurrentOrder);
            runner.Ticked += OnTicked;
            world.PlayerInventory.Changed += Refresh;

            PrototypeUiFont.ApplyTo(gameObject);
            Refresh();
        }

        void OnDestroy()
        {
            if (runner != null)
                runner.Ticked -= OnTicked;

            if (world != null)
                world.PlayerInventory.Changed -= Refresh;
        }

        void OnTicked(long tick)
        {
            Refresh();
        }

        void Refresh()
        {
            var exports = world.Exports;

            if (displayed_order_index != exports.CurrentOrderIndex)
                RebuildRequirements(exports.CurrentOrder);

            var order = exports.CurrentOrder;
            order_name.text = order.DisplayName;
            order_index.text =
                $"수출 {exports.CurrentOrderIndex + 1} / {exports.OrderCount}";

            var ordered_requirements = ExportRequirementOrdering.ByCompletion(
                order.Requirements,
                exports.GetQuantity);
            var order_changed = false;

            for (var i = 0; i < ordered_requirements.Count; i++)
            {
                var requirement = ordered_requirements[i];
                var entry = requirement_entries[requirement.ItemId];
                entry.Row.Bind(
                    requirement.ItemId,
                    item_names[requirement.ItemId],
                    exports.GetQuantity(requirement.ItemId),
                    requirement.Amount);

                if (ordered_entries[i] == entry)
                    continue;

                ordered_entries.Remove(entry);
                ordered_entries.Insert(i, entry);
                order_changed = true;
            }

            if (order_changed || !layout_initialized)
                ApplyRequirementLayout(layout_initialized);

            var is_paused = runner.Clock.IsPaused;
            var is_fast = runner.Clock.Speed > 1f;
            time_progress.SetProgress(
                (float)exports.RemainingTicks / order.TimeLimitTicks,
                !is_fast);
            remaining_time.text = FormatRemainingTime(
                exports.RemainingTicks,
                runner.Clock.TickSeconds);
            pause_button.SetSelected(is_paused);
            play_button.SetSelected(!is_paused && !is_fast);
            fast_button.SetSelected(!is_paused && is_fast);
            export_button.Button.interactable =
                exports.CanExportCurrentOrder;
            export_button.SetSelected(exports.CanExportCurrentOrder);
        }

        void RebuildRequirements(ExportOrderDefinition order)
        {
            foreach (var entry in ordered_entries)
                Destroy(entry.Row.gameObject);

            requirement_entries.Clear();
            ordered_entries.Clear();

            foreach (var requirement in order.Requirements)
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
            displayed_order_index = world.Exports.CurrentOrderIndex;
            ApplyCardLayout(false);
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
                IsExpanded);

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
                IsExpanded);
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

        void Pause()
        {
            runner.SetPaused(true);
            Refresh();
        }

        void Play()
        {
            runner.SetPaused(false);
            runner.SetFastMode(false);
            Refresh();
        }

        void PlayFast()
        {
            runner.SetPaused(false);
            runner.SetFastMode(true);
            Refresh();
        }

        void ExportCurrentOrder()
        {
            world.Exports.TryExportCurrentOrder();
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
