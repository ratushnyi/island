using System.Collections.Generic;
using System.Linq;
using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Panels.Player.Inventory;
using Island.Gameplay.Profiles.Inventory;
using Island.Gameplay.Services.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using TendedTarsier.Core.Panels;
using TendedTarsier.Core.Utilities.Extensions;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace Island.Gameplay.Services.World.Objects.UI
{
    public class WorldWarehousePopup : ResultPopupBase<(List<ItemStack> inventory, List<ItemStack> container)>
    {
        [SerializeField] private Button _toButton;
        [SerializeField] private Button _toAllButton;
        [SerializeField] private Button _fromButton;
        [SerializeField] private Button _fromAllButton;
        [SerializeField] private Transform _inventoryGridContainer;
        [SerializeField] private Transform _warehouseGridContainer;

        [Inject] private InventoryConfig _inventoryConfig;
        [Inject] private InventoryProfile _inventoryProfile;
        [Inject] private InventoryService _inventoryService;
        [Inject] private EventSystem _eventSystem;
        private InventoryCellView[] _inventoryCellsList;
        private InventoryCellView[] _warehouseCellsList;
        private int _selectedCell;
        private WorldWarehouseObject _container;
        private InventoryCellView _selectedInventoryCell;
        private InventoryCellView _selectedWarehouseCell;
        private ReactiveCollection<ItemStack> _containerCollection;
        private ReactiveCollection<ItemStack> _inventoryCollection;

        [Inject]
        private void Initialize(WorldWarehouseObject container)
        {
            _container = container;
            InitContainerCollection();
            InitInventoryCollection();
            
            SetButtonsInteractable(false, false);
            _toButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(true, false)).AddTo(this);
            _toAllButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(true, true)).AddTo(this);
            _fromButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(false, false)).AddTo(this);
            _fromAllButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(false, true)).AddTo(this);
            InitGrid(_inventoryGridContainer, _inventoryProfile.InventoryItems.Count, _inventoryCollection, out _inventoryCellsList, true);
            InitGrid(_warehouseGridContainer, _container.Capacity, _containerCollection, out _warehouseCellsList, false);
        }

        private void InitContainerCollection()
        {
            _containerCollection = new ReactiveCollection<ItemStack>();
            for (var i = 0; i < _container.Capacity; i++)
            {
                if (_container.ContainerArray.Length > i)
                {
                    _containerCollection.Add(_container.ContainerArray[i]);
                }
                else
                {
                    _containerCollection.Add(default);
                }
            }
        }

        private void InitInventoryCollection()
        {
            _inventoryCollection = new ReactiveCollection<ItemStack>(_inventoryProfile.InventoryItems);
        }

        private void OnMoveButtonClicked(bool isTo, bool isAll)
        {
            ItemStack stack;
            var count = 1;
            if (isTo)
            {
                stack = _inventoryCellsList[_selectedCell].Stack;
                if (isAll)
                {
                    count = stack.Count;
                }
            }
            else
            {
                stack = _warehouseCellsList[_selectedCell].Stack;
                if (isAll)
                {
                    count = stack.Count;
                }

            }

            if (isTo)
            {
                Move(_inventoryCollection, _containerCollection, stack, count);
            }
            else
            {
                Move(_containerCollection, _inventoryCollection, stack, count);
            }
            
            OnCellClicked(_selectedCell, isTo);
            
            SetDefaultResult((_inventoryCollection.ToList(), _containerCollection.ToList()));
        }

        private void Move(ReactiveCollection<ItemStack> collectionA, ReactiveCollection<ItemStack> collectionB, ItemStack stack, int count)
        {
            var endType = collectionA[_selectedCell].Type;
            if (stack.Count - count == 0)
            {
                endType = InventoryItemType.None;
            }
            collectionA[_selectedCell] = new ItemStack(endType, stack.Count - count);
            var sameTypeIndexes = collectionB.FindIndexes(t => t.Type == stack.Type);

            foreach (var index in sameTypeIndexes)
            {
                if(collectionB[index].Count < _inventoryConfig[stack.Type].StackSize)
                {
                    var transferCount = Mathf.Min(count, _inventoryConfig[stack.Type].StackSize - collectionB[index].Count);
                        
                    collectionB[index] = new ItemStack(stack.Type, collectionB[index].Count + transferCount);
                    count -= transferCount;
                    if (count <= 0)
                    {
                        break;
                    }
                }
            }

            while (count > 0)
            {
                var transferCount = Mathf.Min(count, _inventoryConfig[stack.Type].StackSize);
                var emptyCellIndex = collectionB.FindIndex(t => t.Type == InventoryItemType.None);
                collectionB[emptyCellIndex] = new ItemStack(stack.Type, transferCount);
                count -= transferCount;
            }
        }

        private void InitGrid(Transform container, int capacity, ReactiveCollection<ItemStack> items, out InventoryCellView[] cellList, bool isInventory)
        {
            cellList = new InventoryCellView[capacity];

            for (var i = 0; i < capacity; i++)
            {
                cellList[i] = Instantiate(_inventoryConfig.InventoryCellView, container);
                cellList[i].OnButtonClicked.Subscribe(index => OnCellClicked(index, isInventory)).AddTo(this);
                cellList[i].InitCell(items, _inventoryConfig, i);

                if (items.Count > i)
                {
                    cellList[i].SetStack(items[i]);
                }
            }
        }

        private void OnCellClicked(int index, bool isInventory)
        {
            var cellsList = isInventory ? _inventoryCellsList : _warehouseCellsList;
            var isEmpty = cellsList[index].Stack.Type == InventoryItemType.None;
            _selectedCell = index;

            _eventSystem.SetSelectedGameObject(cellsList[_selectedCell].gameObject);
            SetButtonsInteractable(!isEmpty && isInventory, !isEmpty && !isInventory);
        }

        private void SetButtonsInteractable(bool toValue, bool fromValue)
        {
            _toButton.interactable = toValue;
            _toAllButton.interactable = toValue;
            _fromButton.interactable = fromValue;
            _fromAllButton.interactable = fromValue;
        }
    }
}