using System;
using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using TMPro;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using UnityEngine.UI;

namespace Island.Gameplay.Panels.Player.Inventory
{
    public class InventoryCellView : MonoBehaviour
    {
        private readonly ISubject<int> _onPointerDown = new Subject<int>();
        private readonly ISubject<int> _onPointerUp = new Subject<int>();

        [SerializeField] private Image _image;
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _countTMP;

        private InventoryConfig _inventoryConfig;
        private ItemStack _stack;
        private int _cellIndex = -1;

        public int CellIndex => _cellIndex;
        public Button Button => _button;
        public IObservable<int> OnPointerDown => _onPointerDown;
        public IObservable<int> OnPointerUp => _onPointerUp;
        public ItemStack Stack => _stack;
        public bool IsEmpty() => _stack.Type == InventoryItemType.None;

        private void Start()
        {
            _button.OnPointerDownAsObservable().Subscribe(_ => _onPointerDown.OnNext(_cellIndex)).AddTo(this);
            _button.OnPointerUpAsObservable().Subscribe(_ => _onPointerUp.OnNext(_cellIndex)).AddTo(this);
        }

        public void InitCell(ReactiveCollection<ItemStack> collection, InventoryConfig inventoryConfig, int cellIndex)
        {
            _inventoryConfig = inventoryConfig;
            _cellIndex = cellIndex;
            
            collection
                .ObserveReplace()
                .Where(t => t.Index == _cellIndex)
                .Subscribe(t => SetStack(t.NewValue))
                .AddTo(this);
        }

        public void SetStack(ItemStack itemStack)
        {
            _stack = itemStack;
            if (_stack.Type == InventoryItemType.None)
            {
                SetEmpty();
                return;
            }

            SetView(_inventoryConfig[_stack.Type].Sprite, _stack.Count);
        }

        public void SetEmpty()
        {
            _image.sprite = null;
            _image.enabled = false;
            _countTMP.enabled = false;
        }

        public void SetView(Sprite sprite, int count)
        {
            SetImage(sprite);
            SetCount(count);
        }

        private void SetImage(Sprite sprite)
        {
            _image.sprite = sprite;
            _image.enabled = true;
        }

        public void SetImagePosition(Vector2 position)
        {
            _image.transform.position = position;
        }

        public void SetImageParent(Transform parent)
        {
            _image.transform.SetParent(parent);
        }

        private void SetCount(int count)
        {
            switch (count)
            {
                case 0:
                    SetEmpty();
                    break;
                case 1:
                    _countTMP.enabled = false;
                    break;
                default:
                    _countTMP.enabled = true;
                    _countTMP.SetText(count.ToString());
                    break;
            }
        }
    }
}