using UnityEngine;
using UnityEngine.UI;

public partial class UIRoot
{
    CanvasGroup villageGroup;
    RectTransform villageRoot;
    Text villageInfo,villageStock;
    readonly Image[] houses=new Image[5],residents=new Image[5],windows=new Image[5];
    readonly Text[] captions=new Text[5];
    void BuildVillage()
    {
        MakeButton(menuRoot,"ДЕРЕВНЯ",new Vector2(-430,-338),new Vector2(160,46),OpenVillage,16,false);
        villageGroup=BuildMenuPage("Village","БУМАЖНАЯ ДЕРЕВНЯ","ОБРЕЗКИ ЗА ПОБЕДЫ · ПОСТРОЙКА ЗА 10",out villageRoot);
        var c=Vector2.one*.5f;
        villageStock=TextAt(villageRoot,"",20,Pal.Gold,TextAnchor.MiddleCenter,c,c,c,new Vector2(0,193),new Vector2(650,34),art.SansBold);
        for(int i=0;i<5;i++)
        {
            int id=i;
            var at=new Vector2((i-2)*216,100);
            houses[i]=Img(villageRoot,art.UI("village_"+i),Color.white,c,c,c,at,new Vector2(158,142),false);
            windows[i]=Img(villageRoot,art.UI("fx_glow"),Pal.Gold,c,c,c,at+new Vector2(-30,-24),new Vector2(55,55),false);
            residents[i]=Img(villageRoot,art.UI(Data.HeroClasses[i%3].Sprite),Color.white,c,c,c,at+new Vector2(65,-29),new Vector2(64,84),false);
            residents[i].preserveAspect=true;
            captions[i]=MakeButton(villageRoot,Village.Names[id],at+Vector2.down*88,new Vector2(210,50),()=>UseHouse(id),17,false).GetComponentInChildren<Text>();
            TextAt(villageRoot,Village.Details[i],15,Pal.Cream,TextAnchor.UpperCenter,c,c,c,at+Vector2.down*151,new Vector2(196,55),art.Sans);
        }
        villageInfo=TextAt(villageRoot,"",17,Pal.Cream,TextAnchor.MiddleCenter,c,c,c,new Vector2(0,-174),new Vector2(1100,166),art.Sans);
        villageInfo.resizeTextForBestFit=true;
        villageInfo.resizeTextMaxSize=17;
        villageInfo.resizeTextMinSize=12;
        MakeButton(villageRoot,"НАЗАД",new Vector2(-168,-295),new Vector2(270,56),BackToMainMenu,19);
        MakeButton(villageRoot,"К ГЕРОЯМ",new Vector2(168,-295),new Vector2(270,56),()=>{BackToMainMenu();ShowHeroPage();},19);
    }

    public void OpenVillage()
    {
        SetGroup(menuGroup,false);
        SetGroup(villageGroup,true);
        activeMenuPage=villageGroup;
        villageInfo.text="Выберите участок для постройки. Ещё одно нажатие открывает здание.";
        RefreshVillage();
    }
    void RefreshVillage()
    {
        var v=Village.I;
        villageStock.text="ОБРЕЗКИ  "+v.scraps+"     ЗАКАЗ  "+v.contract;
        for(int i=0;i<5;i++)
        {
            bool open=v.Built(i);
            houses[i].color=open?Color.white:new Color(.50f,.46f,.49f);
            windows[i].color=open?new Color(1,.66f,.27f,.7f):Color.clear;
            residents[i].enabled=open;
            captions[i].text=Village.Names[i]+(open?"":" · 10");
        }
    }

    void UseHouse(int id)
    {
        var v=Village.I;
        if(!v.Built(id))
        {
            villageInfo.text=v.Build(id)?(id==4?"Таверна · открыты Кукловод, Некромант, Инженер и Алхимик":Village.Names[id]+" · восстановлено"):"Не хватает обрезков. Соберите их в подземелье.";
            RefreshVillage(); return;
        }
        switch(id)
        {
            case 0:
                v.weapon=(v.weapon+1)%3;
                villageInfo.text=new[]{"Обычное оружие","Тяжёлое · +12% урона","Лёгкое · −11% времени атаки"}[v.weapon];
                break;
            case 1: villageInfo.text=v.Library(); break;
            case 2:
                v.paint=(v.paint+1)%3;
                residents[2].color=v.Tint;
                villageInfo.text=new[]{"Крафт","Лазурь","Коралл"}[v.paint];
                break;
            case 3: Game.I.Train(); return;
            case 4:
                if(v.contract==0) v.contract=10;
                villageInfo.text="Победите ещё "+v.contract+" врагов и получите 15 обрезков.";
                break;
        }
        v.Save();
        RefreshVillage();
    }
}
