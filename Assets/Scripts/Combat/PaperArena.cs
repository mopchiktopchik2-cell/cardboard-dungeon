using System.Collections.Generic;
using UnityEngine;

public sealed class PaperArena : MonoBehaviour
{
    public enum MaterialState { Dry, Burning, Wet, Torn }
    class Fold
    {
        public SpriteRenderer face;
        public Obstacle post;
        public MaterialState state;
        public float expires, spread;
    }
    readonly List<Fold> folds=new List<Fold>();
    readonly List<SpriteRenderer> bridge=new List<SpriteRenderer>();
    static PaperArena active;
    SpriteRenderer cover, water, tape, match, patch;
    Player patchOwner;
    float coverEnd, wetEnd, nextTick, opening;
    Vector2 bridgeRoot=new Vector2(3.9f,-2.05f);
    Game G=>Game.I;
    public static void Build(RoomManager rooms)
    {
        var a=active=rooms.Root.gameObject.AddComponent<PaperArena>();
        a.SetUp();
    }
    public static void Cover(Vector2 p)
    {
        if(active==null) return;
        if(active.cover!=null) Destroy(active.cover.gameObject);
        active.cover=active.Draw("prop_rock",p,.95f,Pal.Cream,800);
        active.coverEnd=Time.time+2;
    }
    public static bool Blocks(Vector2 point) => active!=null && active.cover!=null &&
        Time.time<active.coverEnd && Vector2.Distance(active.cover.transform.position,point)<.66f;

    SpriteRenderer Draw(string key,Vector2 p,float width,Color color,int order)
    {
        var sr=new GameObject(key).AddComponent<SpriteRenderer>();
        sr.transform.SetParent(transform);
        sr.transform.position=p;
        sr.sprite=G.Art.World(key);
        sr.sortingOrder=order;
        sr.color=color;
        sr.transform.localScale=Vector3.one*(width/sr.sprite.bounds.size.x);
        return sr;
    }

    void SetUp()
    {
        match=Draw("icon_fireball",new Vector2(-2,-1.9f),.8f,Color.white,600);
        water=Draw("icon_nova",new Vector2(1.7f,-1.9f),.8f,Color.cyan,600);
        tape=Draw("icon_perk_armor",new Vector2(3.6f,2),.75f,Pal.Cream,600);
        for(int i=0;i<5;i++)
        {
            var p=new Vector2(-1.45f+.67f*i,-2.75f);
            var f=new Fold{face=Draw("paper_fold",p,.64f,Color.white,520),
                post=new Obstacle{Pos=p,Radius=.32f}};
            folds.Add(f);
            G.Rooms.Obstacles.Add(f.post);
            var seam=Draw("white",p,.49f,new Color(.31f,.16f,.08f),521);
            seam.transform.localScale=Vector3.Scale(seam.transform.localScale,new Vector3(1,.08f,1));
            seam.transform.SetParent(f.face.transform,true);
        }
        for(int i=0;i<4;i++)
        {
            var p=bridgeRoot+Vector2.right*(i*.55f);
            var plank=Draw("paper_fold",p,.54f,Color.white,430);
            plank.transform.localScale=Vector3.Scale(plank.transform.localScale,new Vector3(1,1.8f,1));
            bridge.Add(plank);
            G.Rooms.Obstacles.Add(new Obstacle{Pos=p,Radius=.32f});
        }
        Draw("icon_blink",bridgeRoot+Vector2.left*.8f,.55f,Pal.Gold,525);
    }

    public static void Ignite(Vector2 p,float radius)
    {
        if(active==null || active.gameObject!=Game.I.Rooms.Root.gameObject) return;
        foreach(var f in active.folds)
            if(Vector2.Distance(f.post.Pos,p)<radius) active.Light(f);
    }
    void Light(Fold f)
    {
        if(f.state!=MaterialState.Dry) return;
        f.state=MaterialState.Burning;
        f.face.color=new Color(1,.36f,.04f);
        f.expires=Time.time+2;
        f.spread=Time.time+.85f;
        G.Fx.TelegraphedCircle(f.post.Pos,.85f,.85f,Pal.Gold);
        G.Audio.Play("sfx_fireball",.3f);
    }

    void Douse()
    {
        wetEnd=Time.time+5;
        G.Fx.Ring(water.transform.position,Color.cyan,4.4f,.55f);
        G.Audio.Play("sfx_ice");
        foreach(var f in folds)
        {
            if(f.state==MaterialState.Torn) continue;
            f.face.color=new Color(.37f,.73f,.84f);
            f.state=MaterialState.Wet;
        }
        foreach(var e in G.Rooms.EnemiesInRadius(water.transform.position,4.4f))
        {
            e.WetUntil=wetEnd;
            G.Fx.Sprite("fx_soul",e.transform.position,.7f,.5f,Color.cyan);
        }
        Destroy(water.gameObject);
    }

    void Update()
    {
        if(G==null || G.State!=GameState.Combat || G.Wiped) return;
        Vector2 p=G.Player.transform.position;
        var companion=G.Partner;
        if(cover!=null && Time.time>=coverEnd) Destroy(cover.gameObject);
        if(tape!=null && Vector2.Distance(G.Closest(tape.transform.position).transform.position,tape.transform.position)<.72f)
        {
            var wearer=G.Closest(tape.transform.position);
            wearer.AddShield(22,16);
            patch=Draw("white",p,.39f,Pal.Cream,1420);
            patch.transform.localScale=Vector3.Scale(patch.transform.localScale,new Vector3(1,.32f,1));
            patch.transform.rotation=Quaternion.Euler(0,0,24);
            patchOwner=wearer;
            Destroy(tape.gameObject);
        }
        if(patch!=null && patchOwner!=null) patch.transform.position=patchOwner.transform.position+Vector3.up*.51f;
        if(match!=null && Vector2.Distance(G.Closest(match.transform.position).transform.position,match.transform.position)<.7f)
        {
            Light(folds[0]);
            Destroy(match.gameObject);
        }
        if(water!=null && Vector2.Distance(G.Closest(water.transform.position).transform.position,water.transform.position)<.7f) Douse();
        if(opening==0 && Vector2.Distance(G.Closest(bridgeRoot-Vector2.right*.8f).transform.position,bridgeRoot-Vector2.right*.8f)<.72f)
        {
            opening=Time.time;
            G.Audio.Play("sfx_rip");
        }
        if(opening>0 && opening<float.MaxValue)
        {
            for(int i=0;i<bridge.Count;i++)
            {
                float t=Mathf.Clamp01((Time.time-opening)*4-i*.38f);
                bridge[i].transform.localRotation=Quaternion.Euler(80*Mathf.Sin(t*Mathf.PI),0,0);
                bridge[i].color=Color.Lerp(Color.white,Pal.Gold,t);
            }
            if(Time.time-opening>.55f)
            {
                opening=float.MaxValue;
                foreach(var plank in bridge)
                    G.Rooms.Obstacles.RemoveAll(o=>Vector2.Distance(o.Pos,plank.transform.position)<.01f);
            }
        }
        bool tick=Time.time>=nextTick;
        if(tick) nextTick=Time.time+.4f;
        foreach(var f in folds)
        {
            if(f.state==MaterialState.Wet && Time.time>=wetEnd)
            {
                f.state=MaterialState.Dry;
                f.face.color=Color.white;
            }
            if(f.state!=MaterialState.Burning) continue;
            if(Time.time>=f.expires)
            {
                f.state=MaterialState.Torn;
                G.Rooms.Obstacles.Remove(f.post);
                G.Fx.Dust(f.post.Pos);
                Destroy(f.face.gameObject);
                continue;
            }
            if(Time.time>=f.spread)
            {
                f.spread=float.MaxValue;
                foreach(var other in folds)
                    if(Vector2.Distance(other.post.Pos,f.post.Pos)<.75f) Light(other);
            }
            if(!tick) continue;
            G.Fx.Sprite("fx_flame",f.post.Pos,.65f,.4f,Color.yellow,780);
            if(f.spread<float.MaxValue) continue;
            if(Vector2.Distance(p,f.post.Pos)<.9f) G.Player.TakeDamage(4,f.post.Pos);
            if(companion!=null && Vector2.Distance(companion.transform.position,f.post.Pos)<.9f) companion.TakeDamage(4,f.post.Pos);
            G.Rooms.DamageEnemies(f.post.Pos,1.3f,9);
        }
    }
}
