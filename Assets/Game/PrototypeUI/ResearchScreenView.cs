using System;
using Canel.Game.Prototype;
using Canel.Game.Research;
using Canel.Game.Simulation;
using TMPro;
using UnityEngine;

namespace Canel.Game.PrototypeUI
{
    public sealed class ResearchScreenView : MonoBehaviour
    {
        [SerializeField] UiAnimatedVisibility visibility;
        [SerializeField] UiButtonView close_button;
        [SerializeField] ResearchTreeView tree;
        [SerializeField] TMP_Text status;

        SimulationRunner runner;
        bool was_paused;

        public bool IsVisible => visibility.IsVisible;

        public event Action Opened;
        public event Action Closed;

        public void Initialize(PrototypeWorld world, SimulationRunner simulation_runner)
        {
            runner = simulation_runner;
            var asset = Resources.Load<ResearchCatalogAsset>(
                PrototypeWorldFactory.ResearchCatalogResourcePath);
            tree.Initialize(world.Research, asset);
            tree.StatusChanged += SetStatus;
            close_button.Button.onClick.AddListener(Close);
            visibility.SetVisible(false, true);
        }

        public void Open()
        {
            if (IsVisible)
                return;

            was_paused = runner.Clock.IsPaused;
            runner.SetPaused(true);
            status.text = "아이콘을 클릭해 연구하세요.";
            tree.Refresh(false);
            tree.Frame();
            visibility.SetVisible(true);
            Opened?.Invoke();
        }

        public void Close()
        {
            if (!IsVisible)
                return;

            tree.HideTooltip();
            visibility.SetVisible(false);

            if (!was_paused)
                runner.SetPaused(false);

            Closed?.Invoke();
        }

        void OnDestroy()
        {
            if (tree != null)
                tree.StatusChanged -= SetStatus;
        }

        void SetStatus(string message)
        {
            status.text = message;
        }
    }
}
