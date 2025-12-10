using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Island.Gameplay.Services.Inventory;
using Island.Gameplay.Services.Inventory.Items;
using Island.Gameplay.Services.World.Objects.UI;
using TendedTarsier.Core.Panels;
using UnityEngine;
using Zenject;

namespace Island.Gameplay.Services.World.Objects
{
    public class WorldWarehouseObject : WorldContainerBase, ISelfPerformable
    {
        [SerializeField] private string _name = "Warehouse";
        [SerializeField] private int _capacity = 20;
        [Inject] private WorldService _worldService;
        [Inject] private PanelLoader<WorldWarehousePopup> _popup;
        [Inject] private InventoryService _inventoryService;
        public override string Name => _name;
        public int Capacity => _capacity;

        public override async UniTask<bool> Perform(bool isJustUsed, float deltaTime)
        {
            if (!isJustUsed || IsBusy)
            {
                return false;
            }

            SetBusy_ServerRpc(true);
            var popup = await _popup.Show(extraArgs: new object[] { this });
            var result = await popup.WaitForResult();

            if (result is { container: not null, inventory: not null })
            {
                PopulateContainer_ServerRpc(ClearContainer(result.container));
                _inventoryService.PopulateInventory(result.inventory);
            }

            SetBusy_ServerRpc(false);

            return true;
        }

        private ItemStack[] ClearContainer(List<ItemStack> stack)
        {
            var length = stack.FindLastIndex(t => t.Type > 0) + 1;
            var result = new ItemStack[length];
            for (int i = 0; i < length; i++)
            {
                result[i] = stack[i];
            }

            return result;
        }
    }
}