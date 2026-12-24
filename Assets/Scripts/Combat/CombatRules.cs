using UnityEngine;

public static class CombatRules
{
    public const float PerfectWindow=.15f, SlowDuration=.3f, CritWindow=2f;
    public const int MaxShards=32, MaxPools=8;
    public const float EchoDamage=.55f, MeteorBonus=1.6f, Refund=.1f;
    public static int Multiplier(int streak) => Mathf.Clamp(1+streak/5,1,3);
    public static readonly string[,] Pairs = {
        {"frost","fireball","Термический шок","Огонь разбивает лёд на осколки"},
        {"blackhole","meteor","Сингулярность","Метеор в воронке стягивает цели и бьёт ×1,6"},
        {"shield","charge","Бронепоезд","Таран со щитом возвращает 10% за цель"},
        {"poison","volley","Чумной дождь","Залп во время облака оставляет яд"},
        {"shadowrun","volley","Призрачный лучник","После бега копия повторит залп за 55%"},
        {"fold","unfold","Веер","Сгиб → разворот: эффект формы"},
        {"strings","tug","Петля","Нити → рывок: двойной урон по связанным"},
        {"raise","soul","Хор","Армия → жатва: взрыв у каждой вырезки"},
        {"turret","mine","Детонатор","Турель → ловушка: двойной заряд"},
        {"solvent","cinder","Кипение","Лёд → огонь: паровой взрыв"}
    };
}
