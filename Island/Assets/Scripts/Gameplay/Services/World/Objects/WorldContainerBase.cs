using System;
using System.Linq;
using Island.Gameplay.Services.Inventory.Items;
using TendedTarsier.Core.Utilities.Extensions;
using Unity.Collections;
using Unity.Netcode;
using Zenject;

namespace Island.Gameplay.Services.World.Objects
{
    public abstract class WorldContainerBase : WorldObjectBase
    {
        [Inject] private WorldService _worldService;
        private readonly NetworkList<ItemStack> _container = new();

        public NativeArray<ItemStack>.ReadOnly ContainerArray => _container.AsNativeArray();
        public IObservable<NetworkListEvent<ItemStack>> OnContainerChanged => _container.AsObservable();

        public void InitContainer(ItemStack[] container)
        {
            for (var index = 0; index < container.Length; index++)
            {
                var item = container[index];
                _container.Add(item);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        public void PopulateContainer_ServerRpc(ItemStack[] stack)
        {
            for (int i = 0; i < stack.Length; i++)
            {
                if (_container.Count <= i)
                {
                    _container.Add(stack[i]);
                }
                else if (!_container[i].Equals(stack[i]))
                {
                    _container[i] = stack[i];
                }
            }

            while (stack.Length < _container.Count)
            {
                _container.RemoveAt(_container.Count - 1);
            }
            
            _worldService.ContainerPopulate(this, stack);
        }

        [ServerRpc(RequireOwnership = false)]
        public void ApplyContainer_ServerRpc(ItemStack stack, int index = -1)
        {
            if (index < 0)
            {
                index = _container.AsNativeArray().ToList().FindIndex(t => t.Type == stack.Type);
            }

            if (index >= 0)
            {
                if (stack.Count == 0)
                {
                    _container.RemoveAt(index);
                    _worldService.ContainerRemoveStack(this, index);
                }
                else
                {
                    _container[index] = new ItemStack(stack.Type, stack.Count + _container[index].Count);
                    _worldService.ContainerSetStack(this, stack, index);
                }
            }
            else if (stack.Count > 0)
            {
                _container.Add(stack);
                _worldService.ContainerAddStack(this, stack);
            }
        }
    }
}