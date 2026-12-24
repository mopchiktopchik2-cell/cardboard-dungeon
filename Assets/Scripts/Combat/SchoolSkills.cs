using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class SkillSystem
{
    int form=-1,previous=-1;
    float formEnd,window;
    readonly List<Enemy> bound=new List<Enemy>();
    readonly List<Ally> army=new List<Ally>();
    readonly List<SpriteRenderer> machines=new List<SpriteRenderer>();
    readonly List<SpriteRenderer> mines=new List<SpriteRenderer>();
    static readonly string[] Reverse={"Разворот → сгиб: полёт с неуязвимостью","Рывок → нити: яд на нитях",
        "Жатва → армия: ещё один воин","Ловушка → турель: пробивные заряды","Огонь → лёд: ледяная волна"};
    public string ReverseHint=>CurrentHero>=HeroClass.Origami?Reverse[(int)CurrentHero-3]+" · 5 с\n":"";
    public float FormSpeed=>Time.time<formEnd && form==0?1.55f:1;
    public float FormPower=>Time.time<formEnd && form==2?1.8f:1;

    void ClearSchool()
    {
        if(form>=0 && Player!=null) Player.SetClassVisual(CurrentHero);
        form=previous=-1;
        formEnd=window=0;
        bound.Clear(); army.Clear(); machines.Clear(); mines.Clear();
    }

    bool CastSchool(Slot s,Enemy target,Vector2 p)
    {
        int kind=(int)CurrentHero-3;
        int pair=kind+5;
        int button=CombatRules.Pairs[pair,0]==s.Def.Id?0:CombatRules.Pairs[pair,1]==s.Def.Id?1:-1;
        if(button<0) return false;
        var g=Game.I;
        var rooms=g.Rooms;
        bool link=Pair(pair) && previous==1-button && Time.time<window;
        float hit=Player.DamageOut(23*s.Power);
        Vector2 center=target!=null?(Vector2)target.transform.position:p;
        army.RemoveAll(a=>a==null);
        bound.RemoveAll(e=>e==null || e.Dead);
        if(link)
        {
            if(button==1) Trigger(pair,p);
            else { ComboCount++; g.Fx.FloatingText(p+Vector2.up,"ОБРАТНАЯ СВЯЗЬ",Pal.Gold); }
        }
        previous=button;
        window=Time.time+5;
        g.Audio.Play(button==0?"sfx_cast":"sfx_rip",.7f,.76f+.17f*kind);
        g.Fx.Ring(p,s.Def.Color,1.3f,.33f);
        switch(s.Def.Id)
        {
            case "fold":
                form=(form+1)%3;
                formEnd=Time.time+6*s.Duration;
                string shape=form==0?"bird":form==1?"tank":"dragon";
                Player.Visual.SetSprite(g.Art.Actor("hero_"+shape));
                Player.Visual.SpawnPop(.23f);
                if(form==1) Player.Bulwark(6*s.Duration,.42f);
                if(link) Player.StartShadowRun(1.4f);
                if(s.Mastery) Player.AddShield(18,6);
                break;
            case "unfold":
                Slice(p,hit,s.Mastery?16:8);
                if(link && form==0) Player.DashCd=0;
                if(link && form==1) Player.AddShield(24,7);
                if(link && form==2) { rooms.DamageEnemies(p,4,hit); g.Fx.Explosion(p,4,Pal.Red); }
                break;
            case "strings":
                bound.Clear();
                foreach(var e in rooms.NearestEnemies(p,9,s.Mastery?8:4))
                {
                    bound.Add(e);
                    e.Stun(3*s.Duration);
                    if(link) e.Poison(4,8*s.Power);
                }
                StartCoroutine(ThreadLines(3*s.Duration));
                break;
            case "tug":
                foreach(var e in rooms.EnemiesInRadius(center,4*s.Area))
                {
                    if(s.Mastery) e.Stun(1.7f);
                    e.TakeDamage(hit*(link && bound.Contains(e)?2:1),center);
                }
                StartCoroutine(Tug(center));
                break;
            case "raise":
                int count=Mathf.Min(5-army.Count,(s.Mastery?4:2)+(link?1:0));
                for(int i=0;i<count;i++)
                {
                    var a=Ally.Summon(rooms.Clamp(p+Random.insideUnitCircle, .45f));
                    if(a!=null) { a.Cutout(s.Power); army.Add(a); }
                }
                break;
            case "soul":
                g.Fx.Ring(p,Pal.Purple,4*s.Area);
                rooms.DamageEnemies(p,4*s.Area,hit);
                foreach(var a in army)
                {
                    if(link)
                    {
                        g.Fx.Ring(a.transform.position,Pal.Purple,2);
                        rooms.DamageEnemies(a.transform.position,2,hit*.55f);
                    }
                    if(s.Mastery) Player.Heal(4);
                }
                break;
            case "turret":
                StartCoroutine(Device(p,hit*.55f,false,link,s.Mastery));
                break;
            case "mine":
                StartCoroutine(Device(center,hit*1.6f,true,link,s.Mastery));
                break;
            case "solvent":
                foreach(var e in rooms.EnemiesInRadius(center,link?6:2.6f*s.Area))
                {
                    if(s.Mastery) e.WetUntil=Time.time+5;
                    e.Freeze(1.5f*s.Duration,.09f);
                }
                g.Fx.Ring(center,Color.cyan,link?6:2.6f*s.Area);
                break;
            case "cinder":
                PaperArena.Ignite(center,3);
                g.Fx.Explosion(center,2.7f,Pal.Red);
                rooms.DamageEnemies(center,2.7f*s.Area,hit*(link?2:1));
                if(s.Mastery) Hazard.Poison(center,2,9,4,true);
                break;
        }
        return true;
    }

    void Slice(Vector2 p,float hit,int count)
    {
        for(int i=0;i<count;i++)
            Projectile.Player(p+Vector2.up*.55f,Quaternion.Euler(0,0,i*360f/count)*Vector3.right,
                hit,12,"proj_ice",Pal.Gold,1.35f,1,lifetime:.64f);
    }

    IEnumerator ThreadLines(float duration)
    {
        for(float t=0;t<duration;t+=.14f)
        {
            foreach(var e in bound) if(e!=null && !e.Dead)
                Game.I.Fx.Line(Player.transform.position+Vector3.up,e.transform.position+Vector3.up*.6f,Pal.Red,.045f,.2f);
            yield return new WaitForSeconds(.14f);
        }
    }

    IEnumerator Tug(Vector2 p)
    {
        for(float t=0;t<.4f;t+=Time.deltaTime)
        {
            if(Game.I.State==GameState.Combat)
                foreach(var e in Game.I.Rooms.EnemiesInRadius(p,5)) e.Pull(p,11);
            yield return null;
        }
    }

    IEnumerator Device(Vector2 p,float hit,bool mine,bool link,bool mastery)
    {
        var list=mine?mines:machines;
        list.RemoveAll(a=>a==null);
        if(list.Count>=2) { Destroy(list[0].gameObject); list.RemoveAt(0); }
        var g=Game.I;
        var sr=new GameObject("Device").AddComponent<SpriteRenderer>();
        list.Add(sr);
        sr.transform.SetParent(g.Rooms.Root);
        sr.transform.position=p;
        sr.sprite=g.Art.World(mine?"hero_mine":"hero_turret");
        sr.sortingOrder=910;
        sr.color=link?Pal.Gold:Color.white;
        float expiry=Time.time+9;
        while(sr!=null && Time.time<expiry)
        {
            while(g.State==GameState.Pause) yield return null;
            if(g.State!=GameState.Combat) break;
            var e=g.Rooms.NearestEnemy(p,mine?1.55f:8);
            if(e!=null)
            {
                if(mine)
                {
                    g.Fx.Explosion(p,2.5f,Pal.Red);
                    g.Rooms.DamageEnemies(p,2.5f,hit*(link?2:1));
                    if(mastery) foreach(var v in g.Rooms.EnemiesInRadius(p,3)) v.Freeze(2,.1f);
                    break;
                }
                sr.flipX=e.transform.position.x<p.x;
                Projectile.Player(p+Vector2.up*.4f,(Vector2)e.transform.position-p,hit,15,"proj_bolt",Pal.Teal,1.4f,link?3:0);
                g.Audio.Play("sfx_shoot",.3f,1.3f);
            }
            yield return new WaitForSeconds(mine?.12f:mastery?.34f:.68f);
        }
        if(sr!=null) Destroy(sr.gameObject);
    }
}
