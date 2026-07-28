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
        [SerializeField] TMP_Text order_name;
        [SerializeField] TMP_Text order_index;
        [SerializeField] RectTransform requirements_root;
        [SerializeField] ExportRequirementRowView requirement_prefab;
        [SerializeField] UiProgressBar time_progress;
        [SerializeField] TMP_Text remaining_time;
        [SerializeField] UiButtonView pause_button;
        [SerializeField] UiButtonView play_button;
        [SerializeField] UiButtonView fast_button;

        readonly List<ExportRequirementRowView> requirement_rows = new();
        readonly Dictionary<DefinitionId, string> item_names = new();

        PrototypeWorld world;
        SimulationRunner runner;
        int displayed_order_index = -1;

        public void Initialize(PrototypeWorld prototype_world, SimulationRunner simulation_runner)
        {
            world = prototype_world;
            runner = simulation_runner;

            foreach (var item in world.Items)
                item_names.Add(item.Id, item.DisplayName);

            pause_button.Button.onClick.AddListener(Pause);
            play_button.Button.onClick.AddListener(Play);
            fast_button.Button.onClick.AddListener(PlayFast);
            runner.Ticked += OnTicked;

            PrototypeUiFont.ApplyTo(gameObject);
            Refresh();
        }

        void OnDestroy()
        {
            if (runner != null)
                runner.Ticked -= OnTicked;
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

            for (var i = 0; i < order.Requirements.Count; i++)
            {
                var requirement = order.Requirements[i];
                requirement_rows[i].Bind(
                    item_names[requirement.ItemId],
                    exports.GetQuantity(requirement.ItemId),
                    requirement.Amount);
            }

            time_progress.SetProgress(
                (float)exports.RemainingTicks / order.TimeLimitTicks);
            remaining_time.text = FormatRemainingTime(
                exports.RemainingTicks,
                runner.Clock.TickSeconds);

            var is_paused = runner.Clock.IsPaused;
            var is_fast = runner.Clock.Speed > 1f;
            pause_button.SetSelected(is_paused);
            play_button.SetSelected(!is_paused && !is_fast);
            fast_button.SetSelected(!is_paused && is_fast);
        }

        void RebuildRequirements(ExportOrderDefinition order)
        {
            foreach (var row in requirement_rows)
                Destroy(row.gameObject);

            requirement_rows.Clear();

            for (var i = 0; i < order.Requirements.Count; i++)
            {
                var row = Instantiate(requirement_prefab, requirements_root);
                var rect = (RectTransform)row.transform;
                rect.anchorMin = new Vector2(0f, 1f);
                rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(0f, -i * 47f);
                row.gameObject.SetActive(true);
                PrototypeUiFont.ApplyTo(row.gameObject);
                requirement_rows.Add(row);
            }

            displayed_order_index = world.Exports.CurrentOrderIndex;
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

        static string FormatRemainingTime(int remaining_ticks, float tick_seconds)
        {
            var seconds = Mathf.CeilToInt(remaining_ticks * tick_seconds);
            return $"{seconds / 60:00}:{seconds % 60:00}";
        }
    }
}
