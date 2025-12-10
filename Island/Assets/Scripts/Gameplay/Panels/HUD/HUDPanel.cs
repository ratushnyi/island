using System;
using System.Collections.Generic;
using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Configs.Stats;
using Island.Gameplay.Panels.Player.Inventory;
using Island.Gameplay.Profiles.Inventory;
using Island.Gameplay.Services.DateTime;
using Island.Gameplay.Services.HUD;
using Island.Gameplay.Services.Inventory.Items;
using Island.Gameplay.Services.Server;
using TendedTarsier.Core.Panels;
using UniRx;
using TMPro;
using UnityEngine;
using Zenject;

namespace Island.Gameplay.Panels.HUD
{
    public class HUDPanel : PanelBase
    {
        [SerializeField] private TMP_Text _dateTimeText;
        [SerializeField] private TMP_Text _joinCodeText;
        [SerializeField] private InfoTitleView _infoTitle;
        [SerializeField] private InventoryCellView _selectedItem;
        [SerializeField] private Transform _statsBarContainer;
        [SerializeField] private ProgressBar _progressBar;

        [Inject] private DateTimeService _dateTimeService;
        [Inject] private ServerService _serverService;
        [Inject] private StatsConfig _statsConfig;
        [Inject] private InventoryProfile _inventoryProfile;
        [Inject] private InventoryConfig _inventoryConfig;

        private readonly Dictionary<StatType, StatBarView> _statBarViews = new();
        public ProgressBar ProgressBar => _progressBar;

        public void OnNetworkInitialize()
        {
            _joinCodeText.color = _serverService.IsServer ? Color.red : Color.green;
            _joinCodeText.SetText(_serverService.JoinCode);

            _dateTimeService.Minutes.Subscribe(OnDateTimeChanged).AddTo(this);
            _inventoryProfile.SelectedItem.Subscribe(OnSelectedItemChanged).AddTo(this);
        }

        private void OnSelectedItemChanged(int index)
        {
            if (index == -1)
            {
                _selectedItem.SetView(_inventoryConfig[InventoryItemType.Hand].Sprite, 1);
                return;
            }
            _selectedItem.InitCell(_inventoryProfile.InventoryItems, _inventoryConfig, index);
            _selectedItem.SetStack(_inventoryProfile.InventoryItems[index]);
        }

        private void OnDateTimeChanged(float minutes)
        {
            _dateTimeText.SetText(_dateTimeService.GetDateTime(minutes).ToString("yyyy-MM-dd HH:mm:ss"));
        }

        public void SetInfoTitle(string title)
        {
            _infoTitle.UpdateValue(title);
        }

        public StatBarView GetStatBar(StatType statType)
        {
            if (_statBarViews.TryGetValue(statType, out var bar))
            {
                return bar;
            }

            var newStatBar = Instantiate(_statsConfig.StatBarView, _statsBarContainer);
            _statBarViews[statType] = newStatBar;
            return newStatBar;
        }
    }
}