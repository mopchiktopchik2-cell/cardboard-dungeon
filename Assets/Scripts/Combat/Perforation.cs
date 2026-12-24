using System.Collections.Generic;
using UnityEngine;

// A pocket against the north edge. Its posts share the movement/LOS obstacle list.
public static class Perforation
{
    static readonly List<Obstacle> posts = new List<Obstacle>();
    static GameObject strip;
    public static bool Intact => posts.Count > 0;
    public static void Clear() { posts.Clear(); strip = null; }

    public static void Build(RoomManager room)
    {
        strip = new GameObject("Perforated cache");
        strip.transform.SetParent(room.Root);
        for (int i = 0; i < 9; i++)
        {
            Vector2 p = new Vector2(-4.6f + Mathf.Clamp(i-2,0,4)*.56f, 2.85f + Mathf.Max(0,Mathf.Abs(i-4)-2)*.56f);
            var post = new Obstacle { Pos=p, Radius=.32f };
            posts.Add(post);
            room.Obstacles.Add(post);
            Piece(p,.63f,.63f,Color.white,601,i<2 || i>6,true);
            Piece(p,.32f,.065f,Color.black,603,i<2 || i>6);
            Piece(p+Vector2.up*.065f,.32f,.04f,Color.white,604,i<2 || i>6);
        }
        var chest = new GameObject("Cache").AddComponent<SpriteRenderer>();
        chest.transform.SetParent(strip.transform);
        chest.sprite = Game.I.Art.World("prop_chest");
        chest.transform.position = new Vector2(-3.48f,3.8f);
        chest.transform.localScale = Vector3.one * (.95f/chest.sprite.bounds.size.x);
        chest.sortingOrder=599;
    }

    static void Piece(Vector2 p,float w,float h,Color c,int order,bool vertical=false,bool folded=false)
    {
        var sr = new GameObject("Fold").AddComponent<SpriteRenderer>();
        sr.transform.SetParent(strip.transform);
        sr.transform.position=p;
        sr.sprite=folded?Game.I.Art.World("paper_fold"):Game.I.Art.WhiteWorld;
        if(folded && vertical) sr.transform.localRotation=Quaternion.Euler(0,0,90);
        sr.color=c;
        sr.sortingOrder=order;
        sr.transform.localScale=new Vector3(vertical?h:w,vertical?w:h,1)/sr.sprite.bounds.size.x;
    }

    public static void Tear(Vector2 point,float reach)
    {
        if (!Intact) return;
        bool near=false;
        foreach(var o in posts) if(Vector2.Distance(point,o.Pos)<=reach+o.Radius) near=true;
        if(!near) return;
        foreach(var o in posts)
        {
            Game.I.Rooms.Obstacles.Remove(o);
            Game.I.Fx.Burst("white",o.Pos,4,3,.48f,26,Pal.Gold,1540);
        }
        Object.Destroy(strip);
        Clear();
        Game.I.Audio.Play("sfx_rip");
        if(Game.I.Run.Endless) CoinPickup.Drop(point,10);
        else { Game.I.Player.AddShield(15,12); Game.I.Fx.FloatingText(point,"ТАЙНИК  +15",Pal.Gold); }
    }
}
