using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

public sealed partial class FacilityGame
{
    RectTransform mapPlayer;
    Transform schemeView;
    Text objective;
    RectTransform Box(Transform parent,string name,float x,float y,float w,float h)
    {
        var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent,false);
        rect.anchoredPosition=new Vector2(x,y);
        rect.sizeDelta=new Vector2(w,h);
        return rect;
    }

    Image ColorBox(Transform parent,string name,float x,float y,float w,float h,Color color)
    {
        var image=Box(parent,name,x,y,w,h).gameObject.AddComponent<Image>();
        image.color=color; image.raycastTarget=false;
        return image;
    }

    Text TextAt(Transform parent,string value,float x,float y,float w,float h,int size,Color color,
        TextAnchor align=TextAnchor.MiddleCenter)
    {
        var label=Box(parent,"Label",x,y,w,h).gameObject.AddComponent<Text>();
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize=size; label.color=color; label.alignment=align; label.text=value;
        label.raycastTarget=false;
        return label;
    }

    void ButtonAt(Transform parent,string value,float x,float y,float width,UnityAction go,bool main=false,bool enabled=true)
    {
        var image=ColorBox(parent,value,x,y,width,42,main ? Mint : new Color32(39,62,75,255));
        image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();
        button.targetGraphic=image; button.interactable=enabled;
        var colors=button.colors;
        colors.highlightedColor=new Color(.77f,.88f,.93f);
        button.colors=colors;
        button.onClick.AddListener(go);
        TextAt(image.transform,value,0,0,width-8,40,16,main ? Ink : White);
    }

    static void Stretch(RectTransform rect)
    {
        rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one; rect.offsetMin=rect.offsetMax=Vector2.zero;
    }

    void DrawUi()
    {
        if(ui!=null) { ui.gameObject.SetActive(false); Destroy(ui.gameObject); }
        var root=Box(canvas,"Current interface",0,0,0,0);
        Stretch(root); ui=root;
        status=null; mapPlayer=null; schemeView=null; objective=null;
        if(mode==Mode.Hub && walkingHub)
        {
            var header=Edge("Substation status",true,78);
            TextAt(header,"CENTRAL SUBSTATION  /  TRANSIT LEVEL",0,14,960,35,25,White);
            status=TextAt(header,"",0,-21,1100,29,17,Mint);
            var footer=Edge("Transit controls",false,64);
            TextAt(footer,"WASD  MOVE      E  ENTER SECTOR      ESC  MAIN MENU",0,-10,1080,32,15,Dim);
            ButtonAt(footer,"Sector directory",-470,14,190,()=>{walkingHub=false;Show(Mode.Hub);});
            UpdateHubLabel();
            return;
        }
        if(mode==Mode.Play)
        {
            var header=Edge("Header",true,78);
            TextAt(header,$"SECTOR {sector.Index+1:00}  /  {FacilitySector.Names[sector.Index].ToUpperInvariant()}",
                -15,14,970,33,25,White);
            status=TextAt(header,"",0,-20,1200,27,16,Mint);
            var footer=Edge("Controls",false,64);
            objective=TextAt(footer,TrainingHint(),0,13,1160,24,17,White);
            TextAt(footer,"WASD  MOVE       E  INSPECT       TAB  CIRCUIT MAP       R  RESTART       ESC  PAUSE",
                0,-14,1170,24,13,Dim);
            UpdateHud();
            if(scan) DrawSchematic();
            return;
        }
        var shade=ColorBox(ui,"Dim facility",0,0,0,0,new Color32(8,15,23,233));
        Stretch(shade.rectTransform);
        var card=ColorBox(ui,"Control glass",0,0,mode==Mode.Menu ? 900 : 840,544,PanelColor).transform;
        ColorBox(card,"Signal edge",0,270,mode==Mode.Menu ? 900 : 840,4,Mint);
        TextAt(card,"PIXEL FORGE STUDIO   /   FACILITY OPERATIONS",0,236,780,30,15,Dim);
        switch(mode)
        {
            case Mode.Menu:
                Image portrait=ColorBox(card,"Maintenance unit",-244,-8,342,430,Color.white);
                portrait.sprite=FacilityRobot.Portrait; portrait.preserveAspect=true;
                TextAt(card,"CIRCUIT\nESCAPE",191,105,440,170,65,White,TextAnchor.MiddleLeft).fontStyle=FontStyle.Bold;
                TextAt(card,"TRACE THE FAULT. RESTORE THE GRID.",191,8,440,38,17,Mint,TextAnchor.MiddleLeft);
                ButtonAt(card,unlocked==0 ? "Enter facility" : "Continue operation",140,-59,332,()=>EnterHub(),true);
                ButtonAt(card,"Audio settings",140,-113,332,()=>Settings(Mode.Menu));
                ButtonAt(card,"Quit",140,-167,332,Application.Quit);
                break;
            case Mode.Hub:
                TextAt(card,"CENTRAL SUBSTATION",0,177,770,64,45,White);
                TextAt(card,"Service corridors connect all eight sectors",0,130,740,30,20,Dim);
                for(int i=0;i<FacilitySector.Count;i++)
                {
                    int index=i;
                    string state=i<unlocked ? "OPEN" : i==unlocked ? "NEXT" : "SEALED";
                    ButtonAt(card,$"{i+1:00}   {FacilitySector.Names[i]}   ·   {state}",i%2==0 ? -192 : 192,75-i/2*54,
                        360,()=>LoadSector(index),i==selected,i<=unlocked);
                }
                ButtonAt(card,"Walk substation",0,-185,320,()=>EnterHub());
                break;
            case Mode.Diagnostics:
                TextAt(card,activePanel.Name.ToUpperInvariant(),0,163,780,65,38,White);
                TextAt(card,power.Measure(activePanel,continuity),0,95,785,62,24,Mint);
                TextAt(card,notice,0,39,770,36,17,Dim);
                ButtonAt(card,"Voltage", -164,-27,310,()=>{continuity=false;DrawUi();},!continuity);
                ButtonAt(card,"Continuity", 164,-27,310,()=>{continuity=true;DrawUi();},continuity);
                ButtonAt(card,activePanel.Service ? "Service link  /  E" : "Toggle switch  /  E",0,-91,370,
                    OperatePanel,true);
                ButtonAt(card,"Close panel",0,-157,370,()=>Show(Mode.Play));
                break;
            case Mode.Settings:
                TextAt(card,"AUDIO SETTINGS",0,170,780,65,42,White);
                Volume(card,"Ambience","Ambience",.42f,74);
                Volume(card,"Effects","Effects",.72f,-35);
                ButtonAt(card,"Back",0,-157,330,()=>Show(settingsReturn),true);
                break;
            default:
                bool pause=mode==Mode.Pause, won=mode==Mode.Won;
                TextAt(card,pause ? "OPERATION PAUSED" : won ? "FACILITY RESTORED" : "SIGNAL LOST",0,155,795,70,44,White);
                TextAt(card,won ? "Eight sectors restored. Evacuation confirmed." : pause ? FacilitySector.Names[sector.Index] : notice,
                    0,89,780,45,23,pause||won ? Mint : Amber);
                if(pause)
                {
                    ButtonAt(card,"Resume",0,17,340,()=>Show(Mode.Play),true);
                    ButtonAt(card,"Restart sector",0,-38,340,()=>LoadSector(sector.Index));
                    ButtonAt(card,"Audio settings",0,-93,340,()=>Settings(Mode.Pause));
                }
                else if(!won) ButtonAt(card,"Retry sector",0,0,340,()=>LoadSector(sector.Index),true);
                ButtonAt(card,"Central substation",0,-157,340,()=>EnterHub(sector.Index));
                break;
        }
    }

    Transform Edge(string name,bool top,int height)
    {
        var bar=ColorBox(ui,name,0,top ? -height/2f : height/2f,0,height,PanelColor).rectTransform;
        bar.anchorMin=new Vector2(0,top ? 1 : 0);
        bar.anchorMax=new Vector2(1,top ? 1 : 0);
        return bar;
    }

    void Settings(Mode origin) { settingsReturn=origin; Show(Mode.Settings); }

    void Volume(Transform parent,string title,string key,float fallback,int y)
    {
        TextAt(parent,title,0,y+31,340,32,21,White);
        var track=ColorBox(parent,title,0,y,350,20,Ink);
        track.raycastTarget=true;
        var slider=track.gameObject.AddComponent<Slider>();
        var handle=ColorBox(track.transform,"Slider handle",0,0,16,30,Mint);
        slider.handleRect=handle.rectTransform;
        slider.targetGraphic=handle;
        slider.value=PlayerPrefs.GetFloat(key,fallback);
        slider.onValueChanged.AddListener(value=>{
            PlayerPrefs.SetFloat(key,value); PlayerPrefs.Save();
            if(key=="Ambience") hum.volume=value;
        });
    }

    void UpdateHud()
    {
        if(status==null) return;
        if(objective!=null) objective.text=TrainingHint();
        string clock=alarm<0 ? "" : $"  ·  EVACUATE {Mathf.CeilToInt(alarm):00}s";
        status.color=alarm>=0 && alarm<=5 ? Amber : Mint;
        status.text=$"POWER CARTS  {DockCount()}/{sector.Sockets.Length}    /    AIRLOCK  {(power.Exit ? "OPEN" : "SEALED")}{clock}" +
            (scan ? "    /    CIRCUIT TRACE" : "")+(FindPanel() ? $"    /    E  {activePanel.Name}" : "");
        if(mapPlayer!=null)
        {
            float scale=Mathf.Min(306f/sector.Width,194f/sector.Height);
            mapPlayer.anchoredPosition=new Vector2((player.x-(sector.Width-1)*.5f)*scale,
                ((sector.Height-1)*.5f-player.y)*scale-3);
        }
    }

    string TrainingHint()
    {
        if(sector.Index==0)
        {
            if(power.Exit) return "Circuit complete. Follow the live cable to the airlock.";
            if(DockCount()==0) return "Push the amber power cart onto its marked socket.";
            if(power.Active("return0")) return "Return repaired. Close the main isolator to restore supply.";
            return power.SourceEnabled && power.LoadFeedPresent ? "Feed is live. The return is open. Isolate power before inspection." :
                "At the return service panel, select Continuity and close the open link.";
        }
        if(sector.Index==5 && DockCount()>0)
            return power.Hazard ? "Live floor ahead. Open the test-floor breaker and keep the airlock powered." :
                "Test floor isolated. The airlock has power. Cross the marked lane.";
        return FacilitySector.Briefs[sector.Index];
    }

    void DrawSchematic()
    {
        if(schemeView!=null) { schemeView.gameObject.SetActive(false); Destroy(schemeView.gameObject); }
        var map=ColorBox(ui,"Sector schematic",436,4,365,300,new Color32(12,24,35,248)).transform;
        schemeView=map;
        TextAt(map,"SECTOR SCHEMATIC",0,124,340,35,21,White);
        float scale=Mathf.Min(306f/sector.Width,194f/sector.Height);
        Vector2 Point(Vector2Int cell) => new Vector2((cell.x-(sector.Width-1)*.5f)*scale,
            ((sector.Height-1)*.5f-cell.y)*scale-3);
        for(int y=0;y<sector.Height;y++)
        for(int x=0;x<sector.Width;x++)
        {
            if(!sector.Walkable(new Vector2Int(x,y))) continue;
            var p=Point(new Vector2Int(x,y));
            ColorBox(map,"Walkable",p.x,p.y,scale+.2f,scale+.2f,new Color32(28,43,56,255));
        }
        void Wire(Vector2 a,Vector2 b,Color color,bool dotted)
        {
            float length=Vector2.Distance(a,b);
            if(length<=.01f) return;
            if(dotted)
            {
                for(float t=1;t<length;t+=5)
                {
                    var p=Vector2.Lerp(a,b,t/length);
                    ColorBox(map,"Return marker",p.x,p.y,2,2,color);
                }
            }
            else
            {
                var mid=(a+b)*.5f;
                ColorBox(map,"Feed route",mid.x,mid.y,length,2,color).rectTransform.localRotation=
                    Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
            }
        }
        foreach(var wire in power.Wires)
        {
            var a=Point(wire.From); var b=Point(wire.To);
            a.y+=wire.Return ? -2 : 2; b.y+=wire.Return ? -2 : 2;
            var elbow=new Vector2(b.x,a.y);
            Color color=power.Energized(wire) ? Mint : power.ConnectedReturn(wire) ? new Color32(122,156,223,255) :
                wire.Return ? new Color32(82,103,132,255) : Amber;
            Wire(a,elbow,color,wire.Return); Wire(elbow,b,color,wire.Return);
        }
        foreach(var item in sector.Panels)
        {
            var p=Point(item.Cell);
            ColorBox(map,"Service panel marker",p.x,p.y,6,6,power.Active(item.Gate) ? Mint : White);
        }
        if(sector.Index==0 && DockCount()>0 && !power.Active("return0"))
        {
            var panel=System.Array.Find(sector.Panels,p=>p.Gate=="return0");
            var point=Point(panel.Cell);
            TextAt(map,"!",point.x+8,point.y+10,18,20,16,Amber);
        }
        var end=Point(sector.Exit);
        ColorBox(map,"Airlock marker",end.x,end.y,8,8,power.Exit ? Mint : Amber);
        var start=Point(player);
        mapPlayer=ColorBox(map,"Robot marker",start.x,start.y,7,7,White).rectTransform;
        TextAt(map,"LIVE GREEN   /   RETURN DOTTED   /   FEED OFF AMBER",0,-126,350,28,12,Dim);
    }
}
