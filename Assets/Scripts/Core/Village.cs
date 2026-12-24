using UnityEngine;
using System.Collections.Generic;

[System.Serializable]
public class Village
{
    const string Key="village_v1";
    static Village instance;
    public static Village I=>instance??(instance=Load());
    public int scraps,buildings,weapon,paint,contract,catalog;
    public static void Reset()
    {
        instance=new Village();
        PlayerPrefs.DeleteKey(Key);
    }
    public static Village Load()
    {
        try { return JsonUtility.FromJson<Village>(PlayerPrefs.GetString(Key,"{}"))??new Village(); }
        catch(System.ArgumentException) { return new Village(); }
    }
    public static void Restore(string json)
    {
        if(string.IsNullOrEmpty(json)) return;
        PlayerPrefs.SetString(Key,json);
        instance=Load();
    }
    public void Save()
    {
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
        PlayerPrefs.Save();
        CloudSave.RequestSave();
    }
    public bool Available(HeroClass hero) => (int)hero <= (int)HeroClass.Origami || Built(4) || hero==MetaProgress.SelectedClass;
    public bool Built(int n)=>(buildings&(1<<n))!=0;
    public static string[] Names={"Кузница","Библиотека","Мастерская","Полигон","Таверна"};
    public static string[] Details={"Оружие · сила или скорость","Враги и сочетания навыков","Цвет бумажной фигурки","Бесплатная проверка навыков","Герои и заказ на 10 побед"};
    public bool Build(int n)
    {
        if(n<0 || n>=5 || Built(n) || scraps<10) return false;
        buildings|=1<<n;
        scraps-=10;
        Save();
        return true;
    }
    public void Reward(Enemy e)
    {
        if(e==null || Game.I.Run.Training || Game.I.QA) return;
        catalog|=1<<(int)e.Def.Kind;
        scraps+=e.Boss?8:e.Elite||e.MiniBoss?3:1;
        if(contract>0 && --contract==0)
        {
            scraps+=15;
            Game.I.Fx.FloatingText(e.transform.position,"ЗАКАЗ +15",Pal.Gold);
        }
        PlayerPrefs.SetString(Key,JsonUtility.ToJson(this));
    }
    public string Library()
    {
        string text="";
        foreach(var d in Data.Enemies.Values)
            if((catalog&(1<<(int)d.Kind))!=0) text+=d.Name+" ("+d.Hp+" HP)  ";
        if(text=="") text="Побеждайте врагов, чтобы заполнить бестиарий.";
        for(int i=0;i<5;i++) text+="\n"+CombatRules.Pairs[i,2]+"  ·  "+CombatRules.Pairs[i,3];
        return text;
    }
    public Color Tint=>paint==1?new Color(.57f,.94f,1):paint==2?new Color(1,.68f,.57f):Color.white;
}

public partial class Game
{
    public void Train()
    {
        StopFlow();
        UI.HideMenu();
        UI.ShowHud();
        Time.timeScale=1;
        Run.StartRun();
        Run.Training=true;
        Rooms.BuildRoom(0,true);
        UI.RefreshRoom();
        Rooms.Objective=true;
        Player.RevivePosition(new Vector2(-2,0));
        Player.OnRoomStart();
        for(int i=-1;i<=1;i++)
        {
            var target=Enemy.Spawn(EnemyKind.Guard,new Vector2(1,i*1.6f),1,1);
            target.Hp=target.MaxHp=100000;
            target.StaticTarget=true;
            Rooms.Enemies.Add(target);
        }
        State=GameState.Perk;
        Time.timeScale=0;
        TrainSkill();
    }
    void TrainSkill()
    {
        if(Skills.MaxSlots<Data.MaxSkillSlots)
        {
            Skills.UnlockSlot();
            var options=Run.RollSkills(6);
            UI.Choices("ПОЛИГОН · ВЫБЕРИТЕ НАВЫК",options.ConvertAll(d=>new PerkDef(d.Id,d.Name,d.Desc,d.Icon)),i=>{
                Skills.AddSkill(options[i].Id);
                TrainSkill();
            });
            return;
        }
        foreach(var slot in Skills.Slots) if(slot.Def!=null) Skills.SetLevel(slot.Def.Id,5);
        Time.timeScale=1;
        State=GameState.Combat;
        UI.RefreshSkills();
        UI.TaskText.text="ПОЛИГОН · V · ESC ДЛЯ ВЫХОДА";
    }
}
