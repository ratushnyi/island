using System;
using System.Linq;
using Island.Common;
using Island.Gameplay.Configs.World;
using Island.Gameplay.Profiles;
using Island.Gameplay.Services.Inventory.Items;
using Island.Gameplay.Services.Server;
using Island.Gameplay.Services.World.Objects;
using JetBrains.Annotations;
using TendedTarsier.Core.Services;
using UnityEngine;
using Zenject;

namespace Island.Gameplay.Services.World
{
    [UsedImplicitly]
    public class WorldService : ServiceBase, IServerInitialize
    {
        [Inject] private ServerService _serverService;
        [Inject] private WorldConfig _worldConfig;
        [Inject] private WorldProfile _worldProfile;

        public void OnNetworkInitialize()
        {
            if (!_serverService.IsServer)
            {
                return;
            }

            for (var index = 0; index < _worldConfig.ZoneEntities.Count; index++)
            {
                SpawnRequest(_worldConfig.ZoneEntities[index].Zone);
                
                for (var i = 0; i < _worldConfig.ZoneEntities[index].WorldObjectPlacement.Count; i++)
                {
                    SpawnRequest(_worldConfig.ZoneEntities[index].WorldObjectPlacement[i]);
                }
            }

            for (var index = 0; index < _worldProfile.SpawnedObjects.Values.Count; index++)
            {
                var request = _worldProfile.SpawnedObjects.Values.ElementAt(index);
                if (_worldProfile.ObjectHealthDictionary.TryGetValue(request.Hash, out var health))
                {
                    request.Health = health;
                }

                if (_worldProfile.ObjectContainerDictionary.TryGetValue(request.Hash, out var container))
                {
                    request.Container = container.ToArray();
                }

                _serverService.Spawn(request, false);
            }
        }

        private void SpawnRequest(ServerSpawnRequest request)
        {
            if (_worldProfile.DestroyedObject.Contains(request.Hash))
            {
                return;
            }

            if (_worldProfile.ObjectHealthDictionary.TryGetValue(request.Hash, out var health))
            {
                request.Health = health;
            }

            if (_worldProfile.ObjectContainerDictionary.TryGetValue(request.Hash, out var container))
            {
                request.Container = container.ToArray();
            }

            _serverService.Spawn(request, false);
        }

        public void Spawn(Vector3 position, WorldObjectType type, InventoryItemType collectableItem = default)
        {
            CheckPermissions();
            var hash = IslandExtensions.GenerateHash(position);
            while (_worldProfile.SpawnedObjects.ContainsKey(hash) || IslandExtensions.SystemHashes.Contains(hash))
            {
                position += new Vector3(UnityEngine.Random.Range(-0.1f, 0.1f), 0, UnityEngine.Random.Range(-0.1f, 0.1f));
                hash = IslandExtensions.GenerateHash(position);
            }

            var request = new ServerSpawnRequest(hash, type, position, collectableItem: collectableItem);
            _serverService.Spawn(request, true);
        }

        public void MarkDestroyed(WorldObjectBase worldObject)
        {
            CheckPermissions();
            _worldProfile.SpawnedObjects.Remove(worldObject.Hash);
            _worldProfile.DestroyedObject.Add(worldObject.Hash);
        }

        public void UpdateHealth(WorldObjectBase worldObject, int health)
        {
            CheckPermissions();
            if (health == 0)
            {
                _worldProfile.ObjectHealthDictionary.Remove(worldObject.Hash);
            }

            if (!_worldProfile.ObjectHealthDictionary.TryAdd(worldObject.Hash, health))
            {
                _worldProfile.ObjectHealthDictionary[worldObject.Hash] = health;
            }
        }

        public void ContainerPopulate(WorldContainerBase worldObject, ItemStack[] items)
        {
            CheckPermissions();
            if (!_worldProfile.ObjectContainerDictionary.TryGetValue(worldObject.Hash, out var container))
            {
                container = new();
                _worldProfile.ObjectContainerDictionary.Add(worldObject.Hash, container);
            }

            container.Clear();

            foreach (var item in items)
            {
                container.Add(item);
            }

            _worldProfile.Save();
        }

        public void ContainerSetStack(WorldContainerBase worldObject, ItemStack item, int index = -1)
        {
            CheckPermissions();
            if (!_worldProfile.ObjectContainerDictionary.TryGetValue(worldObject.Hash, out var container))
            {
                container = new();
                _worldProfile.ObjectContainerDictionary.Add(worldObject.Hash, container);
            }

            container[index] = item;
            _worldProfile.Save();
        }

        public void ContainerAddStack(WorldContainerBase worldObject, ItemStack item)
        {
            CheckPermissions();
            if (!_worldProfile.ObjectContainerDictionary.TryGetValue(worldObject.Hash, out var container))
            {
                container = new();
                _worldProfile.ObjectContainerDictionary.Add(worldObject.Hash, container);
            }

            container.Add(item);
            _worldProfile.Save();
        }

        public void ContainerRemoveStack(WorldContainerBase worldObject, int index = -1)
        {
            CheckPermissions();
            if (!_worldProfile.ObjectContainerDictionary.TryGetValue(worldObject.Hash, out var container))
            {
                container = new();
                _worldProfile.ObjectContainerDictionary.Add(worldObject.Hash, container);
            }

            container.RemoveAt(index);
            _worldProfile.Save();
        }

        public void SaveProfile()
        {
            _worldProfile.Save();
        }

        private void CheckPermissions()
        {
            if (!_serverService.IsServer)
            {
                throw new Exception("WorldService may used only by server!");
            }
        }
    }
}