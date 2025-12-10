using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Profiles.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using Zenject;

namespace Island.Gameplay.Panels.Player.Inventory
{
    public class PlayerPopupInventoryPage : PlayerPopupPage
    {
        public override string Name => "Inventory";

        [SerializeField] private Transform _gridContainer;
        [SerializeField] private InventoryCellView _freehandCell;
        [Inject] private InventoryProfile _inventoryProfile;
        [Inject] private InventoryConfig _inventoryConfig;
        [Inject] private EventSystem _eventSystem;
        private InventoryCellView[] _cellsList;

        public override void Initialize()
        {
            _cellsList = new InventoryCellView[_inventoryProfile.InventoryItems.Count];
            _cellsList[0] = _freehandCell;
            _cellsList[0].SetView(_inventoryConfig[InventoryItemType.Hand].Sprite, 1);
            _cellsList[0].OnButtonClicked.Subscribe(onHandClicked).AddTo(this);
            _eventSystem.SetSelectedGameObject(_cellsList[0].gameObject);

            for (var i = 0; i < _inventoryProfile.InventoryItems.Count; i++)
            {
                _cellsList[i] = Instantiate(_inventoryConfig.InventoryCellView, _gridContainer);
                initCell(i);
            }

            void initCell(int index)
            {
                _cellsList[index].OnButtonClicked.Subscribe(onCellClicked).AddTo(this);
                _cellsList[index].InitCell(_inventoryProfile.InventoryItems, _inventoryConfig, index);
                if (_inventoryProfile.InventoryItems.Count > index)
                {
                    _cellsList[index].SetStack(_inventoryProfile.InventoryItems[index]);
                    if (_inventoryProfile.SelectedItem.Value == index)
                    {
                        _eventSystem.SetSelectedGameObject(_cellsList[index].gameObject);
                    }
                }
            }

            void onCellClicked(int index)
            {
                if (index >= _inventoryProfile.InventoryItems.Count || _inventoryProfile.InventoryItems[index].Type == InventoryItemType.None)
                {
                    return;
                }

                _inventoryProfile.SelectedItem.Value = index;
                _inventoryProfile.Save();
            }

            void onHandClicked(int index)
            {
                _inventoryProfile.SelectedItem.Value = index;
                _inventoryProfile.Save();
            }
        }
    }
}