using UnityEngine;

/// <summary>Подгоняет RectTransform под Screen.safeArea (вырезы, скругления).</summary>
[RequireComponent(typeof(RectTransform))]
public class SafeAreaFitter : MonoBehaviour
{
    private RectTransform rect;
    private Rect lastSafeArea;
    private int lastWidth;
    private int lastHeight;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        Apply();
    }

    private void OnEnable()
    {
        Apply();
    }

    private void Update()
    {
        if (Screen.width == lastWidth && Screen.height == lastHeight &&
            Screen.safeArea == lastSafeArea)
        {
            return;
        }
        Apply();
    }

    private void Apply()
    {
        if (rect == null) rect = GetComponent<RectTransform>();
        if (rect == null || Screen.width <= 0 || Screen.height <= 0) return;

        Rect safe = Screen.safeArea;
        lastSafeArea = safe;
        lastWidth = Screen.width;
        lastHeight = Screen.height;

        Vector2 min = safe.position;
        Vector2 max = safe.position + safe.size;
        min.x /= Screen.width;
        min.y /= Screen.height;
        max.x /= Screen.width;
        max.y /= Screen.height;

        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }
}
