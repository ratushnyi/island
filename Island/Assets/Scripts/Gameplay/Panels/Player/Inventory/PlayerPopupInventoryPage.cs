using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Profiles.Inventory;
using Island.Gameplay.Services.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using UniRx;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Zenject;

namespace Island.Gameplay.Panels.Player.Inventory
{
    public class PlayerPopupInventoryPage : PlayerPopupPage
    {
        public override string Name => "Inventory";

        [SerializeField] private Transform _gridContainer;
        [SerializeField] private ScrollRect _scrollRect;
        [SerializeField] private InventoryCellView _freehandCell;
        [Inject] private InventoryProfile _inventoryProfile;
        [Inject] private InventoryConfig _inventoryConfig;
        [Inject] private InventoryService _inventoryService;
        [Inject] private EventSystem _eventSystem;
        private InventoryCellView[] _cellsList;
        private IDisposable _dragDisposable;
        private PointerEventData _pointerData;
        private GraphicRaycaster _raycaster;
        private readonly List<RaycastResult> _raycastResults = new();

        public override void Initialize()
        {
            _raycaster = GetComponentInParent<GraphicRaycaster>();
            _cellsList = new InventoryCellView[_inventoryProfile.InventoryItems.Count];
            _cellsList[0] = _freehandCell;
            _cellsList[0].SetView(_inventoryConfig[InventoryItemType.Hand].Sprite, 1);
            _cellsList[0].OnPointerDown.Subscribe(onHandClicked).AddTo(this);
            _eventSystem.SetSelectedGameObject(_cellsList[0].gameObject);

            for (var i = 0; i < _inventoryProfile.InventoryItems.Count; i++)
            {
                _cellsList[i] = Instantiate(_inventoryConfig.InventoryCellView, _gridContainer);
                initCell(i);
            }

            void initCell(int index)
            {
                _cellsList[index].OnPointerDown.Subscribe(onPointerDown).AddTo(this);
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

            void onPointerDown(int index)
            {
                observeThreshold().Forget();

                async UniTaskVoid observeThreshold()
                {
                    var result = await UniTask.WhenAny(UniTask.Delay(TimeSpan.FromSeconds(_inventoryConfig.DragThreshold)), _cellsList[index].OnPointerUp.First().ToUniTask());
                    if (result == 0)
                    {
                        _dragDisposable = Observable.EveryUpdate().Subscribe(onDrag);
                    }
                    else if (!Input.GetMouseButton(0))
                    {
                        if (index >= _inventoryProfile.InventoryItems.Count || _inventoryProfile.InventoryItems[index].Type == InventoryItemType.None)
                        {
                            return;
                        }

                        _inventoryProfile.SelectedItem.Value = index;
                        _inventoryProfile.Save();
                    }
                }

                void onDrag(long frame)
                {
                    _cellsList[index].SetImagePosition(Input.mousePosition);
                    _cellsList[index].SetImageParent(transform);

                    _scrollRect.vertical = false;
                    var targetObject = getTargetCell();

                    if (Input.GetMouseButtonUp(0))
                    {
                        _scrollRect.vertical = true;
                        _dragDisposable?.Dispose();
                        _cellsList[index].SetImagePosition(_cellsList[index].transform.position);
                        _cellsList[index].SetImageParent(_cellsList[index].transform);

                        if (targetObject != null)
                        {
                            _inventoryService.Move(index, targetObject.CellIndex);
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
                        if (targetCell != null && targetCell != _cellsList[index] && targetCell != _freehandCell)
                        {
                            _eventSystem.SetSelectedGameObject(targetCell.gameObject);
                            return targetCell;
                        }
                    }

                    return null;
                }
            }

            void onHandClicked(int index)
            {
                _inventoryProfile.SelectedItem.Value = index;
                _inventoryProfile.Save();
            }
        }
    }
}