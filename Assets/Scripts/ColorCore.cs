using UnityEngine;

public class ColorCore : MonoBehaviour
{
    public void Collect(ColorCoreManager inventory)
    {
        inventory.ChangeColorCore(1);
    }
}
