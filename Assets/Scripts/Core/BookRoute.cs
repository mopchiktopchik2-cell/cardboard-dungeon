using System.Collections.Generic;
using UnityEngine;

public enum Chapter { Fight, Elite, Fountain, Cache, Bargain, Watch, Siege, Gates, Caravan, Shop, Boss }

// A route is run-local. Keep the last itinerary independently of permanent unlocks.
public sealed class BookRoute
{
    readonly Dictionary<int,Chapter> path=new Dictionary<int,Chapter>();
    public readonly int Seed;
    public BookRoute(int seed)
    {
        Seed=seed;
        path[0]=Chapter.Fight;
    }
    Game G=>Game.I;
    public static readonly   string[] Names={"Засада","Элита","Фонтан","Тайник","Переплётчик","Выживание","Защита книги","Разломы","Караван","Лавка","Страж"};
    public static readonly string[] Goals={
        "Средний риск · зачистка за монеты","Опасно · мини-босс и реликвия","Без боя · восстановить 40% HP",
        "Без боя · найти 35 монет","Без боя · обменять монеты на щит или выбрать перк",
        "Опасно · продержаться 20 с за 55 монет","Опасно · защитить книгу 20 с за 55 монет",
        "Средний риск · разбить три портала за 30 с. Награда 55 монет","Средний риск · проводить спутника за 30 с. Награда 55 монет",
        "Без боя · закупка перед спуском","Опасно · победить босса и открыть лавку"};
    static readonly string[] Icons={"perk_damage","rage","heal","perk_slot","perk_armor","clock","shield","blink","golem","perk_multi","meteor"};
    public Chapter At(int n)=>EndlessContent.IsBoss(n)?Chapter.Boss:path.TryGetValue(n,out var v)?v:Chapter.Fight;
    public Chapter[] Options(int n)
    {
        if(EndlessContent.IsBoss(n)) return new[]{Chapter.Boss};
        var rng=new System.Random(unchecked(Seed+n*7919));
        return new[]{(Chapter)rng.Next(5,9),n%3==0?Chapter.Elite:Chapter.Fight,
            n%5==3?Chapter.Shop:(Chapter)rng.Next(2,5)};
    }
    public void Set(int n,Chapter kind)
    {
        path[n]=EndlessContent.IsBoss(n)?Chapter.Boss:kind;
        var s=new System.Text.StringBuilder();
        for(int i=0;i<=n;i++) s.Append((char)('A'+(int)At(i)));
        PlayerPrefs.SetString("book_itinerary",Seed+"|"+s);
        PlayerPrefs.Save();
    }
    public void Choose(int n,System.Action next)
    {
        var options=Options(n);
        if(options.Length==1) { Set(n,options[0]); next(); return; }
        G.State=GameState.Perk;
        Time.timeScale=0;
        var cards=new List<PerkDef>();
        foreach(var option in options) { int i=(int)option; cards.Add(new PerkDef("route",Names[i],Goals[i],"icon_"+Icons[i])); }
        G.UI.Choices("ГЛУБИНА "+(n+1)+"  ·  СТРАЖ НА "+(5*(n/5+1)),cards,i=>{ Set(n,options[i]); next(); });
    }
    public RoomDef Room(int n)
    {
        var room=EndlessContent.RoomFor(n,Seed);
        var c=At(n);
        if(c==Chapter.Boss) return new RoomDef(RoomType.Boss,BookBoss.Title(n),BookBoss.Tip(n),1,room.Theme);
        return new RoomDef(c==Chapter.Elite?RoomType.Elite:RoomType.Combat,
            Names[(int)c],Goals[(int)c],c==Chapter.Fight?2:1,room.Theme);
    }
    public bool Enter()
    {
        Chapter c=At(G.Run.RoomIndex);
        if(c==Chapter.Shop) { G.OfferEndlessShop(); return true; }
        if(c==Chapter.Bargain)
        {
            G.State=GameState.Perk; Time.timeScale=0;
            G.UI.Choices("ПЕРЕПЛЁТЧИК",new List<PerkDef>{
                new PerkDef("route","Броня","20 монет за 40 щита. Если монет мало, получите 10 щита.","icon_shield"),
                new PerkDef("route","Чернила","Выберите перк.","icon_perk_damage")
            },i=>{
                if(i==1) G.OfferPerks("ЧЕРНИЛА");
                else
                {
                    bool pay=G.Run.Coins>=20;
                    if(pay) G.Run.Coins-=20;
                    G.Player.AddShield(pay?40:10,25); G.ContinueAfterChoice();
                }
            });
            return true;
        }
        if(c==Chapter.Fountain || c==Chapter.Cache)
        {
            if(c==Chapter.Fountain) G.Player.Heal(G.Player.Stats.maxHp*.4f);
            else G.Run.AddCoins(35);
            G.Audio.Play("sfx_pickup");
            G.OnRoomCleared();
            return true;
        }
        if(c<Chapter.Watch || c>Chapter.Caravan) return false;
        G.Rooms.Root.gameObject.AddComponent<BookTask>().Begin(c);
        return true;
    }
}

public class BookTask : MonoBehaviour
{
    Chapter mode;
    Game G=>Game.I;
    float time,life=100,next;
    SpriteRenderer book;
    readonly List<Enemy> gates=new List<Enemy>();
    public void Begin(Chapter c)
    {
        mode=c;
        time=c==Chapter.Siege || c==Chapter.Watch?20:30;
        G.Rooms.Objective=true;
        if(c==Chapter.Gates)
        {
            for(int i=-1;i<=1;i++)
            {
                var e=Enemy.Spawn(EnemyKind.Imp,new Vector2(4*i,1.3f*i),1,1);
                e.Visual.SetSprite(G.Art.World("paper_gate"));
                e.Visual.SetScale(1.25f);
                e.Hp=e.MaxHp=55;
                e.StaticTarget=true;
                G.Rooms.Enemies.Add(e);
                gates.Add(e);
            }
        }
        if(c==Chapter.Caravan || c==Chapter.Siege)
        {
            book=new GameObject("Manuscript").AddComponent<SpriteRenderer>();
            book.transform.SetParent(transform);
            book.sprite=G.Art.World(c==Chapter.Siege?"paper_book":"golem");
            book.transform.position=c==Chapter.Siege?Vector3.zero:Vector3.left*6;
            book.sortingOrder=950;
            G.Rooms.Protected=book.transform;
        }
        G.Rooms.SpawnAdds(2);
    }
    void Update()
    {
        if(G.State!=GameState.Combat || G.Player.Dead || G.Rooms.Root!=transform) return;
        time-=Time.deltaTime;
        if(Time.time>=next && G.Rooms.Enemies.Count<7)
        {
            next=Time.time+3;
            G.Rooms.SpawnAdds(2);
        }
        string status=BookRoute.Names[(int)mode]+"  "+Mathf.CeilToInt(time)+" с";
        bool success=false;
        if(book!=null)
        {
            foreach(var e in G.Rooms.Enemies)
                if(e!=null && Vector2.Distance(e.transform.position,book.transform.position)<1.2f) life-=9*Time.deltaTime;
            status+="  ·  HP "+Mathf.CeilToInt(life);
            if(mode==Chapter.Caravan)
            {
                if(Vector2.Distance(G.Player.transform.position,book.transform.position)<2.7f)
                    book.transform.position+=Vector3.right*(1.13f*Time.deltaTime);
                status+="  ·  рядом до выхода "+Mathf.RoundToInt((book.transform.position.x+6)*8)+"%";
                success=book.transform.position.x>=6.5f;
            }
        }
        if(mode==Chapter.Gates)
        {
            gates.RemoveAll(e=>e==null || e.Dead);
            success=gates.Count==0;
            status+="  ·  "+(3-gates.Count)+"/3";
        }
        G.UI.TaskText.text=status;
        if(time<=0 && (mode==Chapter.Watch || mode==Chapter.Siege)) success=life>0;
        if(!success && life>0 && time>0) return;
        enabled=false;
        G.UI.TaskText.text="";
        G.Rooms.Protected=null;
        foreach(var e in G.Rooms.Enemies.ToArray()) if(e!=null && !e.Dead) e.DespawnSilently();
        G.Rooms.Enemies.Clear();
        G.Rooms.Cleared=true;
        if(success && life>0) G.Run.AddCoins(55);
        else { G.PlayerDied(); return; }
        G.OnRoomCleared();
    }
}
