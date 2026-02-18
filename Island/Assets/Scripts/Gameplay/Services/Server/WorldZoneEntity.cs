using System;
using System.Collections.Generic;
using UnityEngine;

namespace Island.Gameplay.Services.Server
{
    [Serializable]
    public struct WorldZoneEntity
    {
        [field: SerializeField] public ServerSpawnRequest Zone;
        [field: SerializeField] public List<ServerSpawnRequest> WorldObjectPlacement;
    }
}