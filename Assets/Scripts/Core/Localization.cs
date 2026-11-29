using UnityEngine;

/// <summary>
/// Минимальный слой языка. Игра сейчас полностью русская, поэтому любой
/// неподдерживаемый язык платформы сводится к русскому fallback.
/// </summary>
public static class Localization
{
    public static string Language { get; private set; } = "ru";
    public static bool IsRussian => Language == null || Language.StartsWith("ru");

    public static void Init(string lang)
    {
        if (string.IsNullOrEmpty(lang))
        {
            lang = Application.systemLanguage == SystemLanguage.Russian ? "ru" : "en";
        }
        Language = lang.ToLowerInvariant();
        if (!IsRussian)
        {
            // Заявлен только русский язык; для остальных используем fallback.
            Language = "ru";
        }
        Debug.Log("[Localization] requested=" + lang + " active=" + Language);
    }
}
