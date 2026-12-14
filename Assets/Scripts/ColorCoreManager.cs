using UnityEngine;
using TMPro;

public class ColorCoreManager : MonoBehaviour
{
    public static ColorCoreManager instance;
    private int colorCore;
    public int Count => colorCore;
    [SerializeField] private TMP_Text colorCoreDisplay;
    private void Awake()
    {
        if (!instance)
        {
            instance = this;
        }
    }

    private void Start() => RefreshDisplay();

    private void RefreshDisplay()
    {
        colorCoreDisplay.text = $"{colorCore}/{ColorCoreLevel.RequiredCores}";
    }

    public void ChangeColorCore(int amount)
    {
        colorCore += amount;
        RefreshDisplay();
    }
}
