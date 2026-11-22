using UnityEngine;
using UnityEngine.Tilemaps;

[CreateAssetMenu(fileName = "DualPhaseSet", menuName = "Dual Momentum/Phase Tiles")]
public class DualPhaseSet : ScriptableObject
{
    public TileBase tileA;
    public TileBase tileB;
    public float fadeDuration = 0.22f;
    public Color fadedColor = new Color(0.55f, 0.55f, 0.55f, 0.28f);
}
