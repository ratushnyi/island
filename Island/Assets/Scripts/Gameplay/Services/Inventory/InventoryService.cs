using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using Island.Common;
using Island.Gameplay.Configs.Inventory;
using Island.Gameplay.Profiles.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using JetBrains.Annotations;
using TendedTarsier.Core.Services;
using UnityEngine;
using Zenject;

namespace Island.Gameplay.Services.Inventory
{
    [UsedImplicitly]
    public class InventoryService : ServiceBase, IPerformable
    {
        [Inject] private InventoryConfig _inventoryConfig;
        [Inject] private InventoryProfile _inventoryProfile;
        public ItemModel SelectedItem => _inventoryConfig[_inventoryProfile.SelectedItemType];
        
        public void PopulateInventory(List<ItemStack> items)
        {
            for (int i = 0; i < _inventoryProfile.InventoryItems.Count; i++)
            {
                if (_inventoryProfile.InventoryItems[i].Equals(items[i]))
                {
                    continue;
                }

                if (items[i].Count == 0 || items[i].Type == InventoryItemType.None)
                {
                    if (_inventoryProfile.SelectedItem.Value == i)
                    {
                        // hand
                        _inventoryProfile.SelectedItem.Value = -1;
                    }
                }
                
                _inventoryProfile.InventoryItems[i] = items[i];
            }
            
            _inventoryProfile.Save();
        }
        
        public void Move(int fromIndex, int toIndex)
        {
            var from = _inventoryProfile.InventoryItems[fromIndex];
            var to = _inventoryProfile.InventoryItems[toIndex];

            var moveCount = from.Count;
            if (to.Type != InventoryItemType.None)
            {
                if (from.Type != to.Type)
                {
                    return;
                }
                var freeCapacity = _inventoryConfig[to.Type].StackSize - to.Count;
                moveCount = Mathf.Min(from.Count, freeCapacity);
            }
            
            var leftValue = from.Count - moveCount;
            _inventoryProfile.InventoryItems[toIndex] = new ItemStack(from.Type, to.Count + moveCount);
            if (leftValue > 0)
            {
                _inventoryProfile.InventoryItems[fromIndex] = new ItemStack(from.Type, from.Count - moveCount);
            }
            else
            {
                _inventoryProfile.InventoryItems[fromIndex] = ItemStack.Empty;
                if (_inventoryProfile.SelectedItem.Value == fromIndex)
                {
                    _inventoryProfile.SelectedItem.Value = toIndex;
                }
            }
            
            _inventoryProfile.Save();
        }

        public bool IsEnoughSpace(ItemStack itemStack) => IsEnoughSpace(itemStack.Type, itemStack.Count);

        public bool IsEnoughSpace(InventoryItemType type, int count)
        {
            var stackSize = _inventoryConfig[type].StackSize;
            var stack = _inventoryProfile.InventoryItems.FirstOrDefault(t => t.Type == type && t.Count < stackSize);
            while (count > 0 && stack.Type != InventoryItemType.None)
            {
                var stackCount = Mathf.Min(stackSize - stack.Count, count);
                count -= stackCount;
                if (count > 0)
                {
                    stack = _inventoryProfile.InventoryItems.FirstOrDefault(t => t.Type == type && t.Count < stackSize);
                }
            }

            while (count > 0 && _inventoryProfile.InventoryItems.Any(t => t.Type == InventoryItemType.None))
            {
                var stackCount = Mathf.Min(stackSize, count);
                count -= stackCount;
            }

            return count == 0;
        }

        public bool IsEnough(ItemStack itemStack, int multiplier = 1) => IsEnough(itemStack.Type, itemStack.Count * multiplier);

        public bool IsEnough(InventoryItemType type, int count)
        {
            var stack = _inventoryProfile[type];
            if (stack.Type != InventoryItemType.None)
            {
                if (stack.Count >= count)
                {
                    return true;
                }
            }

            return false;
        }

        public bool TryRemove(ItemStack itemStack) => TryRemove(itemStack.Type, itemStack.Count);

        public bool TryRemove(InventoryItemType type, int count)
        {
            var stack = _inventoryProfile[type];
            if (stack.Type != InventoryItemType.None)
            {
                if (stack.Count >= count)
                {
                    removeItem();
                    return true;
                }
            }

            return false;

            void removeItem()
            {
                var index = _inventoryProfile.InventoryItems.IndexOf(stack);
                var endValue = stack.Count - count;
                var type = stack.Type;

                if (endValue == 0)
                {
                    type = InventoryItemType.None;

                    if (_inventoryProfile.SelectedItem.Value == index)
                    {
                        // hand
                        _inventoryProfile.SelectedItem.Value = -1;
                    }
                }

                _inventoryProfile.InventoryItems[index] = new ItemStack(type, endValue);
                _inventoryProfile.Save();
            }
        }

        public bool TryRemove(int stackIndex, int count)
        {
            var stack = _inventoryProfile.InventoryItems[stackIndex];
            var endValue = stack.Count - count;
            var result = false;
            switch (endValue)
            {
                case > 0:
                    _inventoryProfile.InventoryItems.Populate(stack, new ItemStack(stack.Type, endValue));
                    result = true;
                    break;
                case 0:
                    _inventoryProfile.InventoryItems.Populate(stack, ItemStack.Empty);
                    result = true;
                    break;
            }

            _inventoryProfile.Save();
            return result;
        }

        public bool TryCollect(ItemStack itemStack) => TryCollect(itemStack.Type, itemStack.Count);

        public bool TryCollect(InventoryItemType type, int count)
        {
            if (!IsEnoughSpace(type, count))
            {
                return false;
            }

            var stackSize = _inventoryConfig[type].StackSize;
            var stack = _inventoryProfile.InventoryItems.FirstOrDefault(t => t.Type == type && t.Count < stackSize);

            while (count > 0 && stack.Type != InventoryItemType.None)
            {
                var stackCount = Mathf.Min(stackSize - stack.Count, count);
                _inventoryProfile.InventoryItems.Populate(stack, new ItemStack(stack.Type, stack.Count + stackCount));
                count -= stackCount;
                if (count > 0)
                {
                    stack = _inventoryProfile.InventoryItems.FirstOrDefault(t => t.Type == type && t.Count < stackSize);
                }
            }

            while (count > 0 && _inventoryProfile.InventoryItems.Any(t => t.Type == InventoryItemType.None))
            {
                var stackCount = Mathf.Min(stackSize, count);
                _inventoryProfile.InventoryItems.Populate(_inventoryProfile[InventoryItemType.None], new ItemStack(type, stackCount));
                count -= stackCount;
            }

            _inventoryProfile.Save();
            return true;
        }

        public async UniTask<bool> Perform(bool isJustUsed, float deltaTime)
        {
            var result = await SelectedItem.ItemEntity.Perform(isJustUsed, deltaTime);

            if (SelectedItem.IsDisposable && result)
            {
                TryRemove(SelectedItem.Type, 1);
            }

            return result;
        }
    }
}