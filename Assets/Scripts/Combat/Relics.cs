using System.Collections.Generic;
using UnityEngine;

public enum Relic { Scissors, Clip, Roll, Pencil, Tape, Mirror, Page }

public sealed class Relics
{
    static PerkDef Card(string title,string text,string icon) => new PerkDef("relic",title,text,"icon_"+icon,true);
    public static readonly PerkDef[] Catalog={
        Card("Ржавые ножницы","Автоатака срезает один вражеский снаряд в радиусе 3 раз в 2 с.","perk_pierce"),
        Card("Золотая скрепка","25% прямого урона также получает соседняя цель в радиусе 4.","chain"),
        Card("Рулон картона","На месте рывка остаётся укрытие от снарядов на 2 секунды.","shield"),
        Card("Карандаш творца","Каждая десятая автоатака рисует союзника на 12 секунд.","golem"),
        Card("Бесконечный скотч","После зачистки даёт 18 щита на 14 секунд.","perk_armor"),
        Card("Кривое зеркало","Двойные выстрелы и взмахи по 65% урона автоатаки.","perk_multi"),
        Card("Запретная страница","Ещё один слот с навыком. Цена — 20% текущего максимума здоровья.","perk_slot")
    };
    public readonly List<Relic> Bag=new List<Relic>();
    Game G=>Game.I;
    float pageCost,cutReady;
    int attacks;
    bool sharing;
    public bool Has(Relic r)=>Bag.Contains(r);
    public string Summary()
    {
        string s="";
        foreach(var r in Bag) s+=Catalog[(int)r].Name+" · "+Catalog[(int)r].Desc+"\n";
        return s;
    }

    public List<Relic> Draw()
    {
        var pool=new List<Relic>();
        for(int i=0;i<Catalog.Length;i++) if(!Has((Relic)i)) pool.Add((Relic)i);
        var random=new System.Random(G.Run.EndlessSeed+G.Run.RoomIndex*3571+G.Run.RunId);
        while(pool.Count>3) pool.RemoveAt(random.Next(pool.Count));
        return pool;
    }
    public void Offer()
    {
        G.State=GameState.Perk;
        Time.timeScale=0;
        var options=Draw();
        Show(options,"РЕЛИКВИЯ ДО КОНЦА ЗАБЕГА",r=>{
            if(Bag.Count<3) Install(r);
            else Show(new List<Relic>(Bag),"ЧТО ЗАМЕНИТЬ?",old=>Replace(old,r));
        });
    }

    void Show(List<Relic> options,string title,System.Action<Relic> apply)
    {
        G.UI.Choices(title,options.ConvertAll(r=>Catalog[(int)r]),i=>apply(options[i]));
    }

    void Replace(Relic old,Relic next)
    {
        if(old!=Relic.Page) { Bag.Remove(old); Install(next); return; }
        var skills=G.Skills;
        var options=new List<PerkDef>();
        int last=skills.MaxSlots-1;
        for(int i=0;i<=last;i++)
        {
            var d=skills.Slots[i].Def;
            if(d==null) { RemovePage(i); Install(next); return; }
            options.Add(new PerkDef(d.Id,d.Name,d.Desc,d.Icon));
        }
        G.UI.Choices("КАКОЙ НАВЫК УБРАТЬ?",options,i=>{ RemovePage(i); Install(next); });
    }

    public void RemovePage(int index)
    {
        if(!Bag.Remove(Relic.Page)) return;
        var s=G.Skills;
        int last=--s.MaxSlots;
        if(s.Slots[index].Def!=null) G.Run.SkillLevels.Remove(s.Slots[index].Def.Id);
        s.Slots[index]=s.Slots[last];
        s.Slots[last]=new SkillSystem.Slot();
        G.Player.Stats.maxHp+=pageCost;
        G.UI.RefreshSkills();
    }

    public void Install(Relic r)
    {
        if(Has(r) || Bag.Count>=3) return;
        Bag.Add(r);
        G.Audio.Play("sfx_perfect");
        if(r==Relic.Page)
        {
            var stats=G.Player.Stats;
            pageCost=Mathf.Min(stats.maxHp-1,stats.maxHp*.2f);
            stats.maxHp-=pageCost;
            stats.hp=Mathf.Clamp(stats.hp,1,stats.maxHp);
            G.Skills.UnlockSlot();
            var skills=G.Run.RollSkills(3);
            if(skills.Count>0)
            {
                G.UI.Choices("ЗАПРЕТНАЯ СТРАНИЦА",skills.ConvertAll(d=>new PerkDef(d.Id,d.Name,d.Desc,d.Icon)),
                    i=>{ G.Skills.AddSkill(skills[i].Id); G.AfterElite(); });
                return;
            }
        }
        G.AfterElite();
    }

    public void Attack(Vector2 pos)
    {
        if(Has(Relic.Scissors) && Time.time>=cutReady && Projectile.Cut(pos)) cutReady=Time.time+2;
        if(Has(Relic.Pencil) && ++attacks%10==0) Ally.Summon(pos);
    }

    public void Share(Enemy first,float damage)
    {
        if(sharing || !Has(Relic.Clip)) return;
        foreach(var e in G.Rooms.NearestEnemies(first.transform.position,4,2))
        {
            if(e==first || e.Dead) continue;
            G.Fx.Line(first.transform.position,e.transform.position,Pal.Gold,.06f,.18f);
            sharing=true;
            try { e.TakeDamage(damage*.25f,first.transform.position,true,false,true); }
            finally { sharing=false; }
            break;
        }
    }
}
