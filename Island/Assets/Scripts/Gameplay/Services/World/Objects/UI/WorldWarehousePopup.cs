using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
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
        [Inject] private InventoryConfig _inventoryConfig;
        [Inject] private InventoryProfile _inventoryProfile;
        [Inject] private InventoryService _inventoryService;
        [Inject] private EventSystem _eventSystem;
        [SerializeField] private Button _toButton;
        [SerializeField] private Button _toAllButton;
        [SerializeField] private Button _fromButton;
        [SerializeField] private Button _fromAllButton;
        [SerializeField] private Transform _inventoryGridContainer;
        [SerializeField] private Transform _warehouseGridContainer;
        [SerializeField] private ScrollRect _inventoryScrollRect;
        [SerializeField] private ScrollRect _warehouseScrollRect;
        private InventoryCellView[] _inventoryCellsList;
        private InventoryCellView[] _warehouseCellsList;
        private ReactiveCollection<ItemStack> _inventoryCollection;
        private ReactiveCollection<ItemStack> _warehouseCollection;
        private InventoryCellView _selectedInventoryCell;
        private InventoryCellView _selectedWarehouseCell;
        private WorldWarehouseObject _warehouseContainer;
        private int _selectedCell;
        private IDisposable _dragDisposable;
        private PointerEventData _pointerData;
        private GraphicRaycaster _raycaster;
        private readonly List<RaycastResult> _raycastResults = new();

        [Inject]
        private void Initialize(WorldWarehouseObject container)
        {
            _raycaster = GetComponentInParent<GraphicRaycaster>();
            _warehouseContainer = container;
            InitContainerCollection();
            InitInventoryCollection();

            SetButtonsInteractable(false, false);
            _toButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(true, false)).AddTo(this);
            _toAllButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(true, true)).AddTo(this);
            _fromButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(false, false)).AddTo(this);
            _fromAllButton.OnClickAsObservable().Subscribe(_ => OnMoveButtonClicked(false, true)).AddTo(this);
            InitGrid(_inventoryGridContainer, _inventoryProfile.InventoryItems.Count, _inventoryCollection, out _inventoryCellsList, true);
            InitGrid(_warehouseGridContainer, _warehouseContainer.Capacity, _warehouseCollection, out _warehouseCellsList, false);
        }

        private void InitContainerCollection()
        {
            _warehouseCollection = new ReactiveCollection<ItemStack>();
            for (var i = 0; i < _warehouseContainer.Capacity; i++)
            {
                if (_warehouseContainer.ContainerArray.Length > i)
                {
                    _warehouseCollection.Add(_warehouseContainer.ContainerArray[i]);
                }
                else
                {
                    _warehouseCollection.Add(default);
                }
            }
        }

        private void InitInventoryCollection()
        {
            _inventoryCollection = new ReactiveCollection<ItemStack>(_inventoryProfile.InventoryItems);
        }

        private void InitGrid(Transform container, int capacity, ReactiveCollection<ItemStack> items, out InventoryCellView[] cellList, bool isInventory)
        {
            cellList = new InventoryCellView[capacity];

            for (var i = 0; i < capacity; i++)
            {
                cellList[i] = Instantiate(_inventoryConfig.InventoryCellView, container);
                cellList[i].OnPointerDown.Subscribe(index => OnCellClicked(index, isInventory)).AddTo(this);
                cellList[i].InitCell(items, _inventoryConfig, i);

                if (items.Count > i)
                {
                    cellList[i].SetStack(items[i]);
                }
            }
        }

        private void OnMoveButtonClicked(bool isTo, bool isAll)
        {
            var cellsList = isTo ? _inventoryCellsList : _warehouseCellsList;
            var collectionA = isTo ? _inventoryCollection : _warehouseCollection;
            var collectionB = isTo ? _warehouseCollection : _inventoryCollection;
            var stack = cellsList[_selectedCell].Stack;
            var count = isAll ? stack.Count : 1;

            MoveStack(collectionA, collectionB, stack, count);
            SetDefaultResult((_inventoryCollection.ToList(), _warehouseCollection.ToList()));
            UpdateSelectedCellView(cellsList, _selectedCell, isTo);
        }

        private bool MoveCell(ReactiveCollection<ItemStack> collectionA, ReactiveCollection<ItemStack> collectionB, int indexA, int indexB)
        {
            var from = collectionA[indexA];
            var to = collectionB[indexB];
            var moveCount = from.Count;

            if (to.Type != InventoryItemType.None)
            {
                if (from.Type != to.Type)
                {
                    return false;
                }

                var freeCapacity = _inventoryConfig[to.Type].StackSize - to.Count;
                moveCount = Mathf.Min(from.Count, freeCapacity);
            }

            if (moveCount == 0)
            {
                return false;
            }

            var leftValue = from.Count - moveCount;
            collectionB[indexB] = new ItemStack(from.Type, to.Count + moveCount);
            if (leftValue > 0)
            {
                collectionA[indexA] = new ItemStack(from.Type, from.Count - moveCount);
            }
            else
            {
                collectionA[indexA] = ItemStack.Empty;
            }

            return true;
        }

        private void MoveStack(ReactiveCollection<ItemStack> collectionA, ReactiveCollection<ItemStack> collectionB, ItemStack stack, int count)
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
                if (collectionB[index].Count < _inventoryConfig[stack.Type].StackSize)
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

        private void OnCellClicked(int index, bool isInventory)
        {
            _selectedCell = index;
            var cellsList = isInventory ? _inventoryCellsList : _warehouseCellsList;
            var scrollRect = isInventory ? _inventoryScrollRect : _warehouseScrollRect;
            observeThreshold().Forget();

            async UniTaskVoid observeThreshold()
            {
                var result = await UniTask.WhenAny(UniTask.Delay(TimeSpan.FromSeconds(_inventoryConfig.DragThreshold)), cellsList[index].OnPointerUp.First().ToUniTask());
                if (result == 0)
                {
                    _dragDisposable = Observable.EveryUpdate().Subscribe(onDrag);
                }
                else
                {
                    UpdateSelectedCellView(cellsList, index, isInventory);
                }
            }

            void onDrag(long frame)
            {
                cellsList[index].SetImagePosition(Input.mousePosition);
                cellsList[index].SetImageParent(transform);
                scrollRect.vertical = false;
                var targetObject = getTargetCell();

                if (Input.GetMouseButtonUp(0))
                {
                    scrollRect.vertical = true;
                    _dragDisposable?.Dispose();
                    cellsList[index].SetImagePosition(cellsList[index].transform.position);
                    cellsList[index].SetImageParent(cellsList[index].transform);
                    var collectionA = isInventory ? _inventoryCollection : _warehouseCollection;
                    var collectionB = _inventoryCellsList.Contains(targetObject) ? _inventoryCollection : _warehouseCollection;

                    if (targetObject != null)
                    {
                        if (MoveCell(collectionA, collectionB, index, targetObject.CellIndex))
                        {
                            _selectedCell = targetObject.CellIndex;
                            isInventory = collectionB == _inventoryCollection;
                            cellsList = isInventory ? _inventoryCellsList : _warehouseCellsList;
                            SetDefaultResult((_inventoryCollection.ToList(), _warehouseCollection.ToList()));
                        }

                        UpdateSelectedCellView(cellsList, _selectedCell, isInventory);
                    }
                }
            }

            InventoryCellView getTargetCell()
            {
                _pointerData = new PointerEventData(_eventSystem)
                {
                    position = Input.mousePosition
                };

                _raycastResults.Clear();
                _raycaster.Raycast(_pointerData, _raycastResults);

                for (var i = 0; i < _raycastResults.Count; i++)
                {
                    var targetCell = _raycastResults[i].gameObject.GetComponent<InventoryCellView>();
                    if (targetCell != cellsList[index] && targetCell != null)
                    {
                        _eventSystem.SetSelectedGameObject(targetCell.gameObject);
                        return targetCell;
                    }
                }

                return null;
            }
        }

        private void UpdateSelectedCellView(InventoryCellView[] cellsList, int index, bool isInventory)
        {
            var isEmpty = cellsList[index].Stack.Type == InventoryItemType.None;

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