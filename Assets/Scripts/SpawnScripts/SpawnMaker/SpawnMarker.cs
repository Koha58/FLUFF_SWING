using UnityEngine;

[DisallowMultipleComponent]
public class SpawnMarker : MonoBehaviour
{
    public int id;
    public string type;        // Enemy, Coin ‚È‚Ç
    public string prefabName;  // ƒvƒŒƒnƒu–¼
    public SpawnDir dir = SpawnDir.None; // Œü‚«
}
