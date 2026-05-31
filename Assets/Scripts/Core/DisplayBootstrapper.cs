using UnityEngine;

public class DisplayBootstrapper : MonoBehaviour
{
    [SerializeField] private int targetDisplayCount = 2;

    private void Awake()
    {
        for (int i = 1; i < Display.displays.Length && i < targetDisplayCount; i++)
            Display.displays[i].Activate();
    }
}
