namespace Island.Gameplay.Services.World.Objects
{
    public enum WorldObjectType
    {
        //Special objects
        Collectable = -100,
        
        //Characters
        Player = 0,
        
        // Environment Objects
        Hall = 100,
        Hallway = 101,
        
        // Resources Objects
        Tree = 200,
        Rock = 201,
        
        //Interactable Objects
        Warehouse = 300,
        Fireplace = 301,
        Fisher = 302,
    }
}