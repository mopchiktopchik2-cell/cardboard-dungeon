using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Экранное управление для телефонов: левый джойстик, рывок и кнопки навыков.
/// Читает Input.touches напрямую, чтобы несколько пальцев работали одновременно
/// и не зависели от EventSystem / StandaloneInputModule.
/// </summary>
public class MobileControls : MonoBehaviour
{
    public RectTransform JoystickArea;
    public RectTransform JoystickKnob;
    public RectTransform DashButton;
    public RectTransform PauseButton;
    public RectTransform[] SkillButtons;
    public CanvasGroup JoystickGroup;

    private int joystickFinger = -1;
    private float joystickRadius = 78f;

    public static bool TouchDevice
    {
        get
        {
            if (Application.isMobilePlatform) return true;
            if (Application.platform == RuntimePlatform.WebGLPlayer && Input.touchSupported) return true;
            foreach (var arg in System.Environment.GetCommandLineArgs())
            {
                if (arg == "-mobile") return true;
            }
            return Input.touchSupported;
        }
    }

    private void Update()
    {
        if (Game.I != null && Game.I.State == GameState.Transition)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                if (Input.GetTouch(i).phase == TouchPhase.Began) Game.I.RequestSkip();
            }
            return;
        }

        bool active = IsCombatActive();
        if (JoystickGroup != null)
        {
            JoystickGroup.alpha = active ? 1f : 0.28f;
            JoystickGroup.blocksRaycasts = false;
        }
        if (!active)
        {
            ReleaseJoystick();
            return;
        }

        var player = Game.I.Player;
        int count = Input.touchCount;
        for (int t = 0; t < count; t++)
        {
            var touch = Input.GetTouch(t);
            if (touch.phase == TouchPhase.Began)
            {
                if (joystickFinger < 0 && Contains(JoystickArea, touch.position))
                {
                    joystickFinger = touch.fingerId;
                    UpdateJoystick(touch.position);
                    continue;
                }
                if (Contains(PauseButton, touch.position))
                {
                    Game.I.PauseGame();
                    continue;
                }
                if (Contains(DashButton, touch.position))
                {
                    player.RequestDash();
                    continue;
                }
                bool consumed=Contains(JoystickArea,touch.position);
                if (SkillButtons != null)
                {
                    for (int i = 0; i < SkillButtons.Length; i++)
                    {
                        if (!Contains(SkillButtons[i], touch.position)) continue;
                        consumed=true;
                        if (Game.I.Skills != null) Game.I.Skills.TryCast(i);
                        break;
                    }
                }
                if(!consumed) player.Pick(touch.position,touch.fingerId);
            }
            else if (touch.fingerId == joystickFinger)
            {
                if (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary)
                {
                    UpdateJoystick(touch.position);
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    ReleaseJoystick();
                }
            }
        }
    }

    private bool IsCombatActive()
    {
        return Game.I != null && Game.I.State == GameState.Combat &&
               Game.I.Player != null && !Game.I.Player.Dead && Game.I.Player.Control;
    }

    private void UpdateJoystick(Vector2 screenPosition)
    {
        if (JoystickArea == null) return;
        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                JoystickArea, screenPosition, null, out local))
        {
            return;
        }
        Vector2 clamped = Vector2.ClampMagnitude(local, joystickRadius);
        if (JoystickKnob != null) JoystickKnob.anchoredPosition = clamped;
        if (Game.I != null && Game.I.Player != null)
        {
            Game.I.Player.SetTouchMove(clamped / joystickRadius);
        }
    }

    private void ReleaseJoystick()
    {
        joystickFinger = -1;
        if (JoystickKnob != null) JoystickKnob.anchoredPosition = Vector2.zero;
        if (Game.I != null && Game.I.Player != null) Game.I.Player.SetTouchMove(Vector2.zero);
    }

    private static bool Contains(RectTransform rect, Vector2 screenPosition)
    {
        return rect != null && rect.gameObject.activeInHierarchy &&
               RectTransformUtility.RectangleContainsScreenPoint(rect, screenPosition, null);
    }
}
