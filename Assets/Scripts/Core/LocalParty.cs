using UnityEngine;
using System.Collections;
using System.IO;

public partial class Game
{
    public Player Partner { get; private set; }
    public bool Party=>Partner!=null;
    public bool Wiped=>Player.Dead && (!Party || Partner.Dead);
    float rescue,padPoll,nextRing;
    bool pad;
    public Player Closest(Vector2 p)
    {
        if(!Party || Partner.Dead) return Player;
        if(Player.Dead) return Partner;
        return Vector2.SqrMagnitude((Vector2)Player.transform.position-p)<=
            Vector2.SqrMagnitude((Vector2)Partner.transform.position-p)?Player:Partner;
    }

    public void StartParty()
    {
        if(Party) StopParty();
        StartRun();
        SpawnPartner();
    }

    void SpawnPartner()
    {
        Partner=Player.Create(transform);
        Partner.name="Player 2";
        Partner.Second=true;
        Partner.Skills=Partner.gameObject.AddComponent<SkillSystem>();
        Partner.Skills.Init(Partner);
        Partner.ResetForRun();
        Partner.Visual.AddAura(Art,Color.cyan,1.05f);
        rescue=padPoll=0;
        pad=false;
        PlacePartner();
    }

    void StopParty()
    {
        if(!Party) return;
        Partner.Skills.EndRoom();
        Partner.gameObject.SetActive(false);
        Destroy(Partner.gameObject);
        Partner=null;
        UI.PartyLabel.text="";
    }
    public void PlacePartner()
    {
        if(!Party) return;
        Partner.RevivePosition(Rooms.PlayerSpawn+Vector2.up*1.35f);
        Partner.OnRoomStart();
        Partner.SetControl(true);
        rescue=0;
    }
    void RaisePlayer(Player who)
    {
        who.RevivePosition(who.transform.position);
        who.Stats.hp=who.Stats.maxHp*.35f;
        who.Invuln=1.5f;
        who.PoisonTimer=who.StunTimer=who.CastLock=0;
        who.SetControl(true);
        Fx.Heal(who.transform.position);
        Audio.Play("sfx_perfect");
        rescue=0;
    }

    public void Rally()
    {
        if(!Party || Wiped) return;
        if(Player.Dead) RaisePlayer(Player);
        if(Partner.Dead) RaisePlayer(Partner);
    }

    void CheckGamepad(bool available)
    {
        if(pad && !available && State==GameState.Combat) PauseGame();
        pad=available;
    }

    void PartyUpdate()
    {
        if(!Party) return;
        if(Time.unscaledTime>=padPoll)
        {
            padPoll=Time.unscaledTime+1;
            bool available=System.Array.Exists(Input.GetJoystickNames(),s=>!string.IsNullOrEmpty(s));
            CheckGamepad(available);
        }
        if(Input.GetKeyDown(KeyCode.JoystickButton7))
        {
            if(State==GameState.Pause) ResumeGame();
            else if(State==GameState.Combat) PauseGame();
        }
        if(State!=GameState.Combat) return;
        var down=Player.Dead?Player:Partner.Dead?Partner:null;
        if(down!=null && !Wiped)
        {
            var other=down==Player?Partner:Player;
            rescue=Vector2.Distance(other.transform.position,down.transform.position)<1.55f?rescue+Time.deltaTime:0;
            if(Time.time>=nextRing) { nextRing=Time.time+.22f; Fx.Ring(down.transform.position,Color.cyan,1.4f,.35f); }
            if(rescue>=1.4f) RaisePlayer(down);
        }
        var a=Partner.Skills.Slots;
        string controls=pad?"стик · A / X / Y":"IJKL · U / O / P";
        UI.PartyLabel.text="2 · РЕЙНДЖЕР  "+Mathf.CeilToInt(Partner.Stats.hp)+" HP   "+controls+
            "\n"+(down!=null?"ВСТАНЬТЕ РЯДОМ  "+Mathf.FloorToInt(rescue*100/1.4f)+"%":
            "Рывок "+Mathf.CeilToInt(Partner.DashCd)+"  ·  Залп "+Mathf.CeilToInt(a[0].Cd)+"  ·  Бег "+Mathf.CeilToInt(a[1].Cd));
    }

    IEnumerator QaParty()
    {
        string dir=ArgValue("-qaShots=",Path.Combine(Application.dataPath,"qa_shots"));
        Directory.CreateDirectory(dir);
        MetaProgress.SelectedClass=HeroClass.Mage;
        MetaProgress.SelectedDungeonId="crypt";
        StartParty();
        yield return QaWaitFor(()=>State==GameState.Combat,5);
        yield return new WaitForSeconds(.65f);
        AuditCheck("two classes",Party && Partner.Skills.HasSkill("volley") && Skills.HasSkill("frost"));
        Partner.Skills.TryCast(1);
        AuditCheck("independent skills",Partner.Skills.Slots[1].Cd>0 && Skills.Slots[1].Cd==0);
        CheckGamepad(true);
        CheckGamepad(false);
        AuditCheck("controller lost",State==GameState.Pause && Time.timeScale==0);
        ResumeGame();
        PauseGame(); yield return null;
        AuditCheck("shared pause",Time.timeScale==0 && State==GameState.Pause);
        ResumeGame();
        yield return QaShot(dir,"duo");
        Player.TakeDamage(999,Vector2.zero,true);
        AuditCheck("nearest living",Closest(Player.transform.position)==Partner);
        Partner.transform.position=Player.transform.position;
        yield return new WaitForSeconds(1.7f);
        AuditCheck("revive first",!Player.Dead && State==GameState.Combat);
        Partner.TakeDamage(999,Vector2.zero,true);
        AuditCheck("second down",!Player.Dead && Partner.Dead);
        Rooms.KillAllEnemies();
        for(int i=0;i<20 && State==GameState.Combat;i++) { yield return new WaitForSecondsRealtime(.25f); Rooms.KillAllEnemies(); }
        yield return QaWaitFor(()=>State==GameState.Perk,4);
        AuditCheck("reward and rally",State==GameState.Perk && !Partner.Dead);
        AdvanceQaChoice();
        while(State==GameState.Perk) { AdvanceQaChoice(); yield return null; }
        yield return QaWaitFor(()=>State==GameState.Combat,7);
        AuditCheck("joint exit",Run.RoomIndex==1 && Party && !Partner.Dead);
        RestartRun();
        yield return QaWaitFor(()=>State==GameState.Combat,5);
        AuditCheck("joint restart",Party && Run.RoomIndex==0 && Partner.Stats.hp>0);
        Player.TakeDamage(999,Vector2.zero,true);
        Partner.TakeDamage(999,Vector2.zero,true);
        yield return new WaitForSecondsRealtime(1.3f);
        AuditCheck("both dead",State==GameState.Dead);
        ToMenu();
        AuditCheck("solo restored",!Party);
        Debug.Log("[Duo] passed="+auditPassed+" failed="+auditFailed);
        Application.Quit(auditFailed>0?1:0);
    }
}
