using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "WallData", menuName = "Tankzors/Wall Data")]
public class WallData : ScriptableObject
{
    // Order these from Full Health -> Most Damaged
    public TileBase[] stages;
}