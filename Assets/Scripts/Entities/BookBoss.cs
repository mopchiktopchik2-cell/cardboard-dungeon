using UnityEngine;
using System.Collections;
using System.Collections.Generic;

public class BookBoss: MonoBehaviour
{
    static readonly string[] Names={"Ножничный король","Великий степлер","Художник","Рука создателя"};
    static readonly string[] ArtIds={"book_scissors","book_stapler","book_painter","book_maker"};
    static readonly string[] Tips={"Уйдите от линии разреза","Рывок снимает скобу. Разбейте шов","Бейте эскиз до появления бойца","Подведите удар к складке и отскочите"};
    static int Index(int depth)=>Mathf.Clamp((depth+1)/5-1,0,3);
    public static string Title(int depth)=>Names[Index(depth)];
    public static string Tip(int depth)=>Tips[Index(depth)];
    Game G=>Game.I;
    Enemy body;
    int type,turn;
    readonly List<Obstacle> folds=new List<Obstacle>();
    readonly List<SpriteRenderer> posts=new List<SpriteRenderer>();
    int Phase=>body.Hp<body.MaxHp*.32f?3:body.Hp<body.MaxHp*.65f?2:1;
    public void Setup(Enemy e,int depth)
    {
        body=e; type=Index(depth);
        body.StaticTarget=true;
        e.Def=e.Def.Clone();
        e.Def.Name=Names[type];
        e.Visual.SetSprite(G.Art.Actor(ArtIds[type]));
        e.Visual.SetScale(1.15f);
        e.Hp=e.MaxHp=700+depth*64;
        e.Damage=12+depth*.45f;
        if(type==1) G.Rooms.SpawnAdds(2);
        if(type==3)
        {
            for(int i=0;i<2;i++)
            {
                var o=new Obstacle{Pos=new Vector2(i==0?-2:2,i==0?1.8f:-1.8f),Radius=.56f};
                folds.Add(o);
                G.Rooms.Obstacles.Add(o);
                var post=new GameObject("Fold").AddComponent<SpriteRenderer>();
                post.transform.SetParent(G.Rooms.Root);
                post.transform.position=o.Pos;
                post.sprite=G.Art.World("prop_column"); post.color=Pal.Gold; post.sortingOrder=754;
                posts.Add(post);
            }
        }
        StartCoroutine(Pattern());
    }
    bool Active=>body!=null && !body.Dead && G.State==GameState.Combat && !G.Wiped;
    IEnumerator Pattern()
    {
        yield return new WaitForSeconds(1.25f);
        while(Active)
        {
            var victim=G.Closest(transform.position);
            var p=(Vector2)victim.transform.position;
            if(type==3 && Phase==3) body.Visual.SetTint(new Color(1,.63f,.44f));
            int phase=Phase;
            turn++;
            G.UI.TaskText.text=Names[type]+"  ·  "+phase+"  ·  "+Tips[type];
            G.Audio.Play(type==0?"sfx_rip":type==1?"sfx_stapler":type==2?"sfx_cast":"sfx_boss_roar",.83f,.77f+.12f*phase);
            body.Visual.SetCharge(.13f);
            if(type==0)
            {
                bool vertical=turn%2==1;
                Vector2 along=vertical?Vector2.up:Vector2.right;
                Vector2 origin=vertical?Vector2.right*p.x:Vector2.up*p.y;
                float length=vertical?4.3f:8.5f;
                for(float x=-length;x<length;x+=.55f)
                    G.Fx.Line(origin+along*x,origin+along*(x+.31f),Pal.Gold,.12f,1.3f);
                yield return new WaitForSeconds(1.25f);
                if(!Active) yield break;
                var q=victim.transform.position;
                float d=vertical?q.x-p.x:q.y-p.y;
                if(Mathf.Abs(d)<.48f) victim.TakeDamage(body.Damage,p);
                G.Fx.Line(origin-along*length,origin+along*length,Pal.Red,.72f,.28f);
                // Keep both exits and the centre free. A short cut can be walked around.
                if(phase>1)
                {
                    for(int i=-2;i<=2;i++)
                    {
                        Vector2 pos=origin+along*i*.64f;
                        if(Mathf.Abs(pos.x)>5.8f || Mathf.Abs(pos.y)>3 || Vector2.Distance(pos,q)<1) continue;
                        StartCoroutine(Cut(pos,3));
                    }
                }
            }
            else if(type==2 || (type==1 && turn % 2==0 && G.Rooms.Fallen.Count>0))
            {
                var pos=type==1?G.Rooms.Fallen.Dequeue():new Vector2(-1,turn%2==0?1:-1);
                var sketch=Enemy.Spawn(EnemyKind.Imp,pos,1,1);
                sketch.Hp=sketch.MaxHp=18+phase*6;
                sketch.StaticTarget=true;
                sketch.Visual.SetTint(type==2?Color.cyan:Pal.Red);
                G.Rooms.Enemies.Add(sketch);
                G.Fx.Line(transform.position,pos,Pal.Gold,.08f,3.2f);
                yield return new WaitForSeconds(3.2f);
                if(!Active) yield break;
                if(sketch!=null && !sketch.Dead)
                {
                    G.Rooms.Enemies.Remove(sketch);
                    sketch.DespawnSilently();
                    if(G.Rooms.Enemies.Count<7)
                    {
                        var add=Enemy.Spawn(type==1?EnemyKind.Executioner:phase==1?EnemyKind.Skeleton:EnemyKind.Wraith,pos,1.1f*phase,1.1f);
                        G.Rooms.Enemies.Add(add);
                    }
                }
            }
            else
            {
                float radius=1.2f+.21f*phase;
                G.Fx.TelegraphedCircle(p,radius,1.25f,type==3?Pal.Purple:Pal.Red);
                yield return new WaitForSeconds(1.25f);
                if(!Active) yield break;
                G.Fx.Explosion(p,radius,Pal.Gold);
                if(Vector2.Distance(victim.transform.position,p)<radius && !victim.Evaded())
                {
                    victim.TakeDamage(body.Damage,p);
                    victim.Webbed(2,.12f);
                }
                if(type==1)
                {
                    StartCoroutine(Cut(p+Vector2.right*.86f,2.4f));
                    StartCoroutine(Cut(p-Vector2.right*.86f,2.4f));
                    if(turn%2==0 && G.Rooms.Enemies.Count<3) G.Rooms.SpawnAdds(2);
                }
                else if(turn%2==0) StartCoroutine(Cut(p,3.8f));
                if(type==3)
                {
                    for(int i=0;i<folds.Count;i++)
                    {
                        var o=folds[i];
                        if(Vector2.Distance(o.Pos,p)<radius)
                        {
                            body.TakeDamage(body.MaxHp*.18f,p,false,false,true);
                            G.Audio.Play("sfx_rip");
                        }
                        var dest=-o.Pos+Vector2.right*(i==0?-1:1);
                        if(Vector2.Distance(dest,G.Closest(dest).transform.position)>1.4f && G.Rooms.SafeCut(new Obstacle{Pos=dest,Radius=.56f}))
                        { o.Pos=dest; posts[i].transform.position=dest; }
                    }
                }
            }
            if(!Active) yield break;
            body.Visual.SetCharge(0);
            body.ExposedUntil=Time.time+1.35f;
            G.UI.TaskText.text="КОНТРАТАКА  ×1,5";
            yield return new WaitForSeconds(1.4f);
            if(!Active) yield break;
            int count=phase*2+1;
            var dir=(victim.transform.position-transform.position).normalized;
            for(int i=0;i<count;i++) Projectile.Enemy(transform.position,
                Quaternion.Euler(0,0,(i-count/2)*15)*dir,body.Damage*.6f,4+phase,"proj_bone");
            yield return new WaitForSeconds(1.9f-phase*.3f);
        }
    }

    IEnumerator Cut(Vector2 p,float duration)
    {
        if(Mathf.Abs(p.x)>6.2f || Mathf.Abs(p.y)>3.4f || Vector2.Distance(p,G.Closest(p).transform.position)<.8f) yield break;
        var o=new Obstacle{Pos=p,Radius=.34f};
        if(!G.Rooms.SafeCut(o)) yield break;
        G.Rooms.Obstacles.Add(o);
        var cut=new GameObject("Cut").AddComponent<SpriteRenderer>();
        cut.transform.SetParent(G.Rooms.Root);
        cut.sprite=G.Art.World(type==1?"proj_bone":"white");
        cut.color=type==1?Color.white:new Color(.06f,.025f,.045f);
        cut.transform.position=p;
        cut.transform.localScale=Vector3.one*(.68f/cut.sprite.bounds.size.x);
        cut.sortingOrder=590;
        yield return new WaitForSeconds(duration);
        if(cut!=null) Destroy(cut.gameObject);
        G.Rooms.Obstacles.Remove(o);
    }
}
