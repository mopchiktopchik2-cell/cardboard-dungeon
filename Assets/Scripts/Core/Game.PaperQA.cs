using System.Collections;
using System.IO;
using UnityEngine;

public partial class Game
{
    void PaperRoom(HeroClass hero)
    {
        StopFlow();
        Time.timeScale=1;
        MetaProgress.SelectedClass=hero;
        Run.StartRun();
        UI.HideEnd();
        UI.HideMenu();
        UI.ShowHud();
        Rooms.BuildRoom(0,true);
        Player.RevivePosition(new Vector2(-4,-.7f));
        Player.SetVisible(true);
        Player.OnRoomStart();
        Player.SetControl(false);
        Player.Invuln=0;
        Player.QaInvincible=false;
        State=GameState.Combat;
        Transitioning=false;
        UI.RefreshRoom();
    }

    Enemy Dummy(Vector2 at)
    {
        var e=Enemy.Spawn(EnemyKind.Guard,at,1,1);
        e.Hp=e.MaxHp=1500;
        Rooms.Enemies.Add(e);
        e.Stun(20);
        return e;
    }

    IEnumerator CheckPairs()
    {
        for(int i=0;i<5;i++)
        {
            HeroClass hero=i<2?HeroClass.Mage:i==2?HeroClass.Swordsman:HeroClass.Ranger;
            PaperRoom(hero);
            var foe=Dummy(new Vector2(-2.2f,-.7f));
            var face=Player.Facing.normalized;
            var a=Skills.Slots[0]; var b=Skills.Slots[1];
            a.Def=Data.Skill(CombatRules.Pairs[i,0]);
            b.Def=Data.Skill(CombatRules.Pairs[i,1]);
            Skills.TryCast(1);
            yield return new WaitForSeconds(i==1?1.2f:.42f);
            AuditCheck("no setup "+i,Skills.ComboCount==0);
            Player.transform.position=new Vector2(-4,-.7f);
            foe.transform.position=i==2?Player.transform.position+(Vector3)face*1.1f:new Vector3(-2.2f,-.7f);
            Skills.ResetCooldowns();
            Skills.TryCast(0);
            if(i==2) Player.Shield*=.5f;
            if(i==4) yield return new WaitForSeconds(Data.ShadowRunDuration+.15f);
            Skills.TryCast(1);
            yield return new WaitForSeconds(i==1?1.3f:.6f);
            AuditCheck("combo "+i,Skills.ComboCount>0);
            a.Def=Data.Skill("heal");
            AuditCheck("swap "+i,!Skills.Pair(i));
            PaperRoom(hero);
            AuditCheck("reset "+i,Skills.ComboCount==0 && Skills.PoisonWindow==0);
        }
    }

    IEnumerator QaSchools()
    {
        var dir=ArgValue("-qaShots=",Path.Combine(Application.dataPath,"qa_shots"));
        Directory.CreateDirectory(dir);
        int buildings=Village.I.buildings;
        Village.I.buildings |= 16;
        UI.ShowHeroPage();
        yield return QaShot(dir,"heroes");
        foreach(var h in new[]{HeroClass.Origami,HeroClass.Puppet,HeroClass.Necro,HeroClass.Engineer,HeroClass.Alchemist})
        {
            PaperRoom(h);
            Dummy(new Vector2(-1,0)); Dummy(new Vector2(-2,.7f));
            var starter=Data.StarterSkills(h);
            AuditCheck("start "+h,Skills.HasSkill(starter[0]) && Skills.HasSkill(starter[1]) && Run.Hero==h);
            foreach(string id in starter) Skills.SetLevel(id,5);
            Skills.TryCast(0);
            yield return new WaitForSeconds(.25f);
            Skills.TryCast(1);
            yield return new WaitForSeconds(.2f);
            yield return QaShot(dir,h.ToString());
            Skills.ResetCooldowns();
            Skills.TryCast(0);
            AuditCheck("both reactions "+h,Skills.ComboCount==2);
            Run.StartRun(true);
            AuditCheck("shop "+h,Run.BuildShopOffers(3).Count==3 && Run.Hero==h);
        }
        // Reference board rendered with the same world shaders and actor pivots as gameplay.
        PaperRoom(HeroClass.Mage);
        UI.HideHud();
        Player.SetVisible(false);
        var board=new GameObject("Cast");
        board.transform.position=new Vector3(0,0,-1);
        var backing=board.AddComponent<SpriteRenderer>();
        backing.sprite=Art.WhiteWorld;
        backing.sortingOrder=31000;
        backing.color=new Color(.081f,.070f,.091f,1);
        backing.transform.localScale=Vector3.one*24/backing.sprite.bounds.size.x;
        string[] names={"wizard","swordsman","ranger","hero_folder","hero_puppet","hero_grave","hero_tech","hero_brew",
            "book_scissors","book_stapler","book_painter","book_maker","hero_bird","hero_tank","hero_dragon","hero_turret","hero_mine"};
        for(int i=0;i<names.Length;i++)
        {
            var art=Art.Actor(names[i]);
            var figure=new GameObject(names[i]).AddComponent<SpriteRenderer>();
            figure.sprite=art;
            figure.sortingOrder=31001;
            figure.transform.localScale=Vector3.one*(i<8?1.60f:i<12?1.39f:1.32f);
            figure.transform.position=i<8?new Vector3((i-3.5f)*2.22f,1.93f,0):
                i<12?new Vector3((i-9.5f)*3.76f,-1.66f,0):new Vector3((i-14)*3.25f,-4.32f,0);
        }
        yield return QaShot(dir,"cast",1920,1080);
        Village.I.buildings=buildings;
        Debug.Log("[Schools] passed="+auditPassed+" failed="+auditFailed);
        Application.Quit(auditFailed>0?1:0);
    }

    IEnumerator QaLayout()
    {
        string dir=ArgValue("-qaShots=",Path.Combine(Application.dataPath,"qa_shots"));
        Directory.CreateDirectory(dir);
        foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(540,960)})
        {
            Screen.SetResolution(size.x,size.y,false);
            yield return new WaitForSecondsRealtime(.6f);
            string id=Screen.width+"x"+Screen.height;
            Debug.Log("[Layout] requested="+size+" actual="+id);
            UI.ShowMenu();
            yield return QaShot(dir,"menu"+id);
            PaperRoom(HeroClass.Mage);
            Dummy(new Vector2(2,0));
            yield return QaShot(dir,"hud"+id);
            if(size.x==2560 && Screen.width!=2560) yield return QaShot(dir,"offscreen2560x1440",2560,1440);
            var view=Cam.Cam.WorldToViewportPoint(Rooms.PlayerSpawn);
            var exit=Cam.Cam.WorldToViewportPoint(Rooms.RightDoorPosition);
            AuditCheck("arena in view "+id,view.x>0 && exit.x<1);
            PauseGame();
            yield return QaShot(dir,"pause"+id);
            ResumeGame();
            UI.HideMenu();
        }
        Debug.Log("[Layout] passed="+auditPassed+" failed="+auditFailed);
        Application.Quit(auditFailed>0?1:0);
    }
    IEnumerator QaBook()
    {
        yield return null;
        string dir=ArgValue("-qaShots=",Path.Combine(Application.dataPath,"qa_shots"));
        Directory.CreateDirectory(dir);
        var village=Village.I;
        int original=village.buildings;
        village.buildings=0;
        MetaProgress.SelectedClass=HeroClass.Mage;
        AuditCheck("tavern locked",!village.Available(HeroClass.Puppet));
        village.buildings=31;
        AuditCheck("tavern unlock",village.Available(HeroClass.Alchemist));
        UI.OpenVillage();
        yield return QaShot(dir,"village");
        village.buildings=original;
        UI.BackToMainMenu();
        Train();
        while(UI.CustomChoice) UI.SelectCustom(0);
        AuditCheck("training",Run.Training && Skills.MaxSlots==5 && State==GameState.Combat);
        StartEndlessRun(true);
        yield return QaWaitFor(()=>State==GameState.Combat,5);
        AuditCheck("book starts",Run.Route!=null && Run.Endless);
        Rooms.CloseCombat();
        Run.Route.Choose(1,()=>{});
        yield return QaShot(dir,"paths");
        UI.SelectCustom(0);
        AuditCheck("saved choice",Run.Route.At(1)>=Chapter.Watch && PlayerPrefs.HasKey("book_itinerary"));
        foreach(var c in new[]{Chapter.Watch,Chapter.Siege,Chapter.Caravan,Chapter.Gates})
        {
            Time.timeScale=1;
            State=GameState.Combat;
            Run.Route.Set(1,c);
            Run.RoomIndex=1;
            Rooms.BuildRoom(1,false);
            Player.RevivePosition(Rooms.PlayerSpawn);
            Player.SetControl(false);
            Run.Route.Enter();
            yield return new WaitForSeconds(.3f);
            AuditCheck(c+" active",Rooms.Objective && Rooms.Enemies.Count>=2);
            if(c==Chapter.Gates)
            {
                Rooms.KillAllEnemies();
                yield return null; yield return null;
                AuditCheck("portals resolve",State==GameState.Clear);
                StopFlow();
            }
        }
        foreach(HeroClass hero in System.Enum.GetValues(typeof(HeroClass)))
        {
            MetaProgress.SelectedClass=hero;
            Run.StartRun(true);
            Run.Route=new BookRoute(1800);
            for(int i=4;i<20;i+=5)
            {
                Time.timeScale=1;
                State=GameState.Combat;
                UI.HideBanner();
                Run.RoomIndex=i;
                Rooms.BuildRoom(i,false);
                Player.RevivePosition(Rooms.PlayerSpawn);
                Player.SetControl(false);
                Rooms.SpawnWave();
                UI.RefreshRoom();
                yield return new WaitForSeconds(1.55f);
                AuditCheck("guardian "+i+" "+hero,Rooms.Enemies.Count>0 && Rooms.Enemies[0].GetComponent<BookBoss>()!=null);
                if(hero==HeroClass.Mage) yield return QaShot(dir,"boss"+(i+1));
                Rooms.KillAllEnemies();
                AuditCheck("guardian defeated "+i,Rooms.BossDead);
                if(hero==HeroClass.Mage && i==4)
                {
                    yield return new WaitForSeconds(.22f);
                    yield return QaShot(dir,"torn");
                }
            }
        }
        MetaProgress.SelectedDungeonId="throne";
        Run.StartRun();
        Run.RoomIndex=Run.RoomCount-1;
        Rooms.BuildRoom(Run.RoomIndex,false);
        State=GameState.Combat;
        Rooms.SpawnWave();
        Rooms.KillAllEnemies();
        yield return new WaitForSeconds(1.7f);
        AuditCheck("final hand",Rooms.FinalHand && !Rooms.BossDead);
        Rooms.KillAllEnemies();
        yield return new WaitForSecondsRealtime(2.5f);
        AuditCheck("final victory",State==GameState.Victory);
        Debug.Log("[Book] passed="+auditPassed+" failed="+auditFailed);
        Application.Quit(auditFailed>0?1:0);
    }

    IEnumerator QaDepth()
    {
        yield return null;
        foreach(int depth in new[]{1,5,10,25,50})
        {
            StopFlow();
            Time.timeScale=1;
            Random.InitState(2200);
            MetaProgress.SelectedClass=HeroClass.Mage;
            Run.StartRun(true);
            Run.Route=new BookRoute(2200);
            Run.EndlessSeed=2200;
            Run.RoomIndex=depth-1;
            UI.HideMenu();
            UI.HideEnd();
            UI.ShowHud();
            UI.HideBanner();
            Rooms.BuildRoom(depth-1,true);
            Player.RevivePosition(Rooms.PlayerSpawn);
            Player.SetVisible(true);
            Player.OnRoomStart();
            Player.SetControl(true);
            Player.Invuln=0;
            Player.QaInvincible=false;
            State=GameState.Combat;
            Transitioning=false;
            Skills.SetLevel("fireball",5);
            Skills.SetLevel("frost",5);
            UI.RefreshRoom();
            Rooms.SpawnWave();
            float start=Time.time,wall=Time.realtimeSinceStartup;
            int frames=0,peak=0,shots=0,zones=0;
            var boss=depth==1?null:Rooms.Enemies[0];
            float hp=boss==null?0:boss.MaxHp;
            using(var gc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame"))
            {
                long alloc=0;
                while(State==GameState.Combat && !Player.Dead && Time.time-start<25 && Time.realtimeSinceStartup-wall<30)
                {
                    var e=Rooms.NearestEnemy(Player.transform.position,20);
                    if(e!=null)
                    {
                        Vector2 to=e.transform.position-Player.transform.position;
                        Vector2 move=to.magnitude>3.5f||Player.CurrentTarget==null?to:Vector2.Perpendicular(to);
                        Player.SetTouchMove(Rooms.Steer(Player.transform.position,move,.32f,1.1f,1));
                        if(to.magnitude<4) { Skills.TryCast(1); Skills.TryCast(0); }
                    }
                    if(frames++%30==0)
                    {
                        peak=Mathf.Max(peak,FindObjectsByType<Transform>(FindObjectsSortMode.None).Length);
                        shots=Mathf.Max(shots,FindObjectsByType<Projectile>(FindObjectsSortMode.None).Length);
                        zones=Mathf.Max(zones,FindObjectsByType<Hazard>(FindObjectsSortMode.None).Length);
                    }
                    yield return null;
                    if(gc.Valid) alloc+=gc.LastValue;
                }
                float rest=boss==null?0:boss.Hp;
                Debug.Log($"[Depth] depth={depth} state={(Player.Dead?GameState.Dead:State)} time={Time.time-start:F2} taken={Run.DamageTaken:F1} boss={rest:F0}/{hp:F0} shots={shots} hazards={zones} fps={frames/(Time.realtimeSinceStartup-wall):F1} transforms={peak} gc={alloc}");
            }
            Player.SetTouchMove(Vector2.zero);
            yield return null;
        }
        Application.Quit();
    }

    IEnumerator QaRuns()
    {
        yield return null;
        MetaProgress.SelectedDungeonId="crypt";
        foreach(var hero in new[]{HeroClass.Mage,HeroClass.Swordsman,HeroClass.Ranger})
        for(int i=0;i<3;i++)
        {
            int seed=1800+i;
            Random.InitState(seed);
            PaperRoom(hero);
            Player.RevivePosition(Rooms.PlayerSpawn);
            Player.SetControl(true);
            Rooms.SpawnWave();
            float start=Time.time,wall=Time.realtimeSinceStartup;
            float limit=wall+42;
            int frames=0,peak=0;
            long allocated=System.GC.GetAllocatedBytesForCurrentThread();
            while(State==GameState.Combat && Time.time-start<32 && Time.realtimeSinceStartup<limit && !Player.Dead)
            {
                var e=Rooms.NearestEnemy(Player.transform.position,20);
                if(e!=null)
                {
                    Vector2 to=e.transform.position-Player.transform.position;
                    bool chase=to.magnitude>(hero==HeroClass.Swordsman?1.35f:3.5f) || Player.CurrentTarget==null;
                    Vector2 step=Rooms.Steer(Player.transform.position,to,.32f,1.1f,1);
                    Player.SetTouchMove(chase?step:Vector2.zero);
                    if(to.magnitude<4 || hero==HeroClass.Ranger)
                    {
                        Skills.TryCast(hero==HeroClass.Swordsman?0:1);
                        if(hero!=HeroClass.Ranger || Player.ShadowRunTimer<=0)
                            Skills.TryCast(hero==HeroClass.Swordsman?1:0);
                    }
                }
                frames++;
                if(frames%30==0) peak=Mathf.Max(peak,FindObjectsByType<Transform>(FindObjectsSortMode.None).Length);
                yield return null;
            }
            Debug.Log($"[RunQA] {hero} seed={seed} state={(Player.Dead?GameState.Dead:State)} time={Time.time-start:F2} damage={Run.DamageTaken:F1} kills={Run.Kills} combos={Skills.ComboCount} fps={frames/(Time.realtimeSinceStartup-wall):F1} transforms={peak} bytes={System.GC.GetAllocatedBytesForCurrentThread()-allocated}");
            yield return null;
        }
        Application.Quit();
    }

    IEnumerator CheckPages(string dir)
    {
        PaperRoom(HeroClass.Mage);
        var r=Run.Relics;
        var draws=r.Draw();
        AuditCheck("distinct draw",new System.Collections.Generic.HashSet<Relic>(draws).Count==3);
        yield return null;
        r.Offer();
        yield return QaShot(dir,"relics");
        UI.SelectCustom(0);
        while(UI.CustomChoice) UI.SelectCustom(0);
        AuditCheck("reward once",r.Bag.Count==1 && !r.Draw().Contains(r.Bag[0]));
        UI.HidePerks();
        PaperRoom(HeroClass.Ranger);
        r=Run.Relics;
        var hp=Player.Stats.maxHp;
        r.Install(Relic.Page);
        UI.SelectCustom(0);
        AuditCheck("extra slot",Skills.MaxSlots==3 && Skills.Slots[2].Def!=null && Player.Stats.maxHp<hp);
        r.RemovePage(0);
        AuditCheck("page removal",Skills.MaxSlots==2 && !Skills.HasSkill("volley") && Mathf.Approximately(Player.Stats.maxHp,hp));
        UI.HidePerks();
        PaperRoom(HeroClass.Mage);
        AuditCheck("relic reset",Run.Relics.Bag.Count==0);
        r=Run.Relics;
        r.Bag.Add(Relic.Clip);
        var first=Dummy(new Vector2(0,0)); var second=Dummy(new Vector2(.9f,0));
        first.TakeDamage(40,Vector2.zero);
        AuditCheck("one way link",Mathf.Abs(second.Hp-1493.2f)<.1f && Mathf.Abs(first.Hp-1472.8f)<.1f);
        r.Bag.Add(Relic.Scissors);
        Projectile.Enemy(Player.transform.position,Vector2.right,5,1,"proj_arrow");
        r.Attack(Player.transform.position);
        AuditCheck("cut once",!Projectile.Cut(Player.transform.position));
        r.Bag.Add(Relic.Pencil);
        for(int i=0;i<10;i++) r.Attack(Player.transform.position);
        AuditCheck("tenth attack",FindAnyObjectByType<Ally>()!=null);
        Rooms.BuildRoom(1,false);
        Player.transform.position=new Vector2(-2,-1.9f);
        int before=Rooms.Obstacles.Count;
        yield return new WaitForSeconds(1);
        yield return QaShot(dir,"burn");
        yield return new WaitForSeconds(1.3f);
        AuditCheck("burn opens passage",Rooms.Obstacles.Count<before);
        var wet=Dummy(new Vector2(2.4f,-1.9f));
        Player.transform.position=new Vector2(1.7f,-1.9f);
        yield return null;
        yield return null;
        AuditCheck("water",wet.WetUntil>Time.time);
        Player.transform.position=new Vector2(3.6f,2);
        yield return null;
        yield return null;
        AuditCheck("tape",Player.Shield>=22);
        before=Rooms.Obstacles.Count;
        Player.transform.position=new Vector2(3.1f,-2.05f);
        yield return new WaitForSeconds(.72f);
        AuditCheck("bridge opens",Rooms.Obstacles.Count<=before-4);
    }

    IEnumerator QaPaper()
    {
        yield return null;
        var dir=ArgValue("-qaShots=",Path.Combine(Application.dataPath,"qa_shots"));
        Directory.CreateDirectory(dir);
        PaperRoom(HeroClass.Mage);
        Dummy(new Vector2(-4,1.8f));
        Dummy(new Vector2(-3,1.95f));
        Skills.SetLevel("frost",5);
        Skills.SetLevel("fireball",5);
        Skills.TryCast(1);
        yield return new WaitForSeconds(.18f);
        yield return QaShot(dir,"freeze");
        Skills.TryCast(0);
        yield return QaWaitFor(()=> Skills.ComboCount>=2,2);
        AuditCheck("two unique thaws",Skills.ComboCount==2);
        AuditCheck("cache opens",!Perforation.Intact);
        yield return QaShot(dir,"shards");
        Player.SetControl(true);
        Player.RequestDash();
        yield return null;
        for(int i=0;i<3;i++) Projectile.Enemy(Player.transform.position,Vector2.right,5,1,"proj_arrow");
        yield return QaWaitFor(()=> Player.PerfectCount>0,1);
        AuditCheck("single dash reward",Player.PerfectCount==1);
        yield return CheckPairs();
        PaperRoom(HeroClass.Mage);
        Player.TakeDamage(999,Vector2.zero);
        PaperRoom(HeroClass.Swordsman);
        yield return new WaitForSeconds(1);
        AuditCheck("old death cancelled",State==GameState.Combat && !Player.Dead);
        PaperRoom(HeroClass.Mage);
        Player.SetControl(true);
        Player.RequestDash();
        yield return null;
        yield return null;
        Player.TakeDamage(12,Player.transform.position);
        AuditCheck("melee dodge",Player.PerfectCount==1 && Run.DamageTaken==0);
        PauseGame();
        yield return null;
        AuditCheck("pause slow",Time.timeScale==0);
        ResumeGame();
        yield return new WaitForSecondsRealtime(.4f);
        AuditCheck("resume slow",Time.timeScale==1);
        PaperRoom(HeroClass.Ranger);
        Player.SetControl(true);
        Player.RequestDash();
        yield return null;
        yield return null;
        Hazard.Poison(Player.transform.position,4,8,2,false);
        yield return new WaitForSeconds(.3f);
        AuditCheck("puddle ignores dash",Player.PerfectCount==0 && Run.DamageTaken>0);
        foreach(var id in new[]{"net","ricochet","decoy"})
        {
            PaperRoom(HeroClass.Ranger);
            Skills.UnlockSlot();
            Skills.AddSkill(id);
            Skills.SetLevel(id,5);
            Dummy(new Vector2(-2,0)); Dummy(new Vector2(-1,1));
            Skills.TryCast(2);
            yield return new WaitForSeconds(.4f);
            AuditCheck("mastery cast "+id,Skills.Slots[2].Cd>0);
        }
        yield return CheckPages(dir);
        Debug.Log("[Paper] passed="+auditPassed+" failed="+auditFailed);
        Application.Quit(auditFailed==0?0:1);
    }
}
