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
        label.font=Resources.Load<Font>(size>=25 ? "ChakraPetch-Bold" : "ChakraPetch-Medium");
        label.verticalOverflow=VerticalWrapMode.Overflow;
        label.fontSize=size; label.color=color; label.alignment=align; label.text=value;
        label.raycastTarget=false;
        return label;
    }

    Image ButtonAt(Transform parent,string value,float x,float y,float width,UnityAction go,bool main=false,bool enabled=true,
        TextAnchor align=TextAnchor.MiddleCenter)
    {
        var image=ColorBox(parent,value,x,y,width,42,main ? Mint : new Color32(23,44,57,255));
        image.raycastTarget=true;
        var button=image.gameObject.AddComponent<Button>();
        button.targetGraphic=image; button.interactable=enabled;
        var colors=button.colors;
        colors.highlightedColor=colors.selectedColor=new Color(1.35f,1.55f,1.55f);
        colors.colorMultiplier=1f;
        button.colors=colors;
        button.onClick.AddListener(go);
        TextAt(image.transform,value,0,0,align==TextAnchor.MiddleCenter ? width-8 : width-28,40,16,main ? Ink : White,align);
        return image;
    }

    void StarRow(Transform parent,float x,float y,float size,float gap,bool[] earnedStars)
    {
        for(int i=0;i<earnedStars.Length;i++)
            ColorBox(parent,"Star",x+(i-(earnedStars.Length-1)*.5f)*gap,y,size,size,Color.white).sprite=
                FacilityArt.Get(earnedStars[i] ? "star-on" : "star");
    }

    bool[] BestStars(int chapter) => new[]{
        (wallet.clears&(1<<chapter))!=0, (wallet.independent&(1<<chapter))!=0, (wallet.perfect&(1<<chapter))!=0 };

    void DrawClearBanner()
    {
        var plate=ColorBox(ui,"Chapter result",0,250,430,136,new Color32(2,13,21,226)).transform;
        ColorBox(plate,"Signal edge",0,66,54,4,Mint);
        TextAt(plate,$"CHAPTER {lastClear+1:00} CLEARED",0,42,410,30,20,White);
        StarRow(plate,0,8,30,112,clearResult);
        string[] tags={"Clear","No hints","No failures"};
        for(int i=0;i<tags.Length;i++)
            TextAt(plate,tags[i],(i-1)*112,-18,110,22,13,clearResult[i] ? Mint : Dim);
        if(earned>0) TextAt(plate,$"+{earned} energy credits",0,-46,410,24,16,Amber);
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
        status=null; mapPlayer=null; schemeView=null; objective=null; introCard=null;
        UnityEngine.EventSystems.EventSystem.current.sendNavigationEvents=mode!=Mode.Menu;
        menuRows.Clear();
        if(mode==Mode.Menu)
        {
            menuIndex=0;
            var art=Box(ui,"Substation",0,0,0,0).gameObject.AddComponent<RawImage>();
            art.texture=Resources.Load<Texture2D>("Substation");
            art.raycastTarget=false;
            var fit=art.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio=16f/9;
            fit.aspectMode=AspectRatioFitter.AspectMode.EnvelopeParent;
            TextAt(ui,"CIRCUIT",-265,192,500,160,98,White,TextAnchor.MiddleLeft);
            TextAt(ui,"ESCAPE",-265,104,500,160,98,Mint,TextAnchor.MiddleLeft);
            if(!wallet.certified)
            {
                // Drawn as a label, not a menu row, so keys, clicks and hover cannot start the campaign.
                var locked=ColorBox(ui,"Play (locked)",-383,-11,256,48,new Color(0,0,0,0)).transform;
                TextAt(locked,"Play",0,0,218,46,23,Dim,TextAnchor.MiddleLeft);
                TextAt(ui,"Finish training to unlock",-383,-43,218,20,14,Dim,TextAnchor.MiddleLeft);
                MenuItem("Start training",-86,StartTraining,true);
                MenuItem("Audio",-134,()=>Settings(Mode.Menu));
                MenuItem("Quit",-182,Application.Quit);
                return;
            }
            MenuItem(unlocked==0 ? "Play" : unlocked==8 ? "Replay" : "Continue",-11,
                StartStory,true);
            MenuItem("Chapters",-62,OpenDirectory);
            MenuItem("Training",-110,StartTraining);
            MenuItem("Upgrades",-158,()=>{ earned=0; Show(Mode.Shop); });
            MenuItem("Audio",-206,()=>Settings(Mode.Menu));
            MenuItem("Quit",-254,Application.Quit);
            return;
        }
        if(mode==Mode.Story)
        {
            DrawStory();
            return;
        }
        if(mode==Mode.Hub && walkingHub)
        {
            ButtonAt(ui,"Chapters",-543,303,136,OpenDirectory);
            ButtonAt(ui,$"Upgrades   {wallet.credits} CR",493,303,228,()=>Show(Mode.Shop));
            if(lastClear>=0) DrawClearBanner();
            else if(earned>0) FloatingLabel(0,303,294,19,Amber).text=$"+{earned} energy credits";
            status=FloatingLabel(0,-287,520,19,Mint);
            UpdateHubLabel();
            return;
        }
        if(mode==Mode.Play)
        {
            if(training) { TrainingHud(); return; }
            status=FloatingLabel(-455,308,310,17,Mint);
            objective=FloatingLabel(0,-305,780,17,White);
            DrawChapterIntro();
            guide=CreateGuide();
            DrawEnergy();
            if(scan) FloatingLabel(464,250,255,17,Amber).text=$"{wallet.credits} energy credits";
            if(station!=null && scan)
            {
                int slot=0;
                for(int i=0;i<3;i++)
                {
                    if((station.Required&(1<<i))==0) continue;
                    float x=-578+slot++*86;
                    var icon=ColorBox(ui,"Inventory",x,250,44,44,station.Needed(i) ? Dim : White);
                    icon.sprite=FacilityArt.Get(StationCircuit.Parts[i]);
                    TextAt(ui,StationCircuit.Parts[i],x,217,84,23,15,station.Needed(i) ? Dim : Mint);
                }
            }
            UpdateHud();
            if(scan) DrawSchematic();
            return;
        }
        var shade=ColorBox(ui,"Dim facility",0,0,0,0,new Color32(3,10,17,183));
        Stretch(shade.rectTransform);
        var card=ColorBox(ui,"Control glass",0,0,840,504,new Color32(6,19,29,247)).transform;
        ColorBox(card,"Signal edge",0,250,54,4,Mint);
        switch(mode)
        {
            case Mode.Shop:
                DrawShop(card);
                break;
            case Mode.Hub:
                TextAt(card,"Chapters",0,177,770,64,45,White);
                TextAt(card,$"{unlocked} / 8 complete      {wallet.TotalStars()} / {FacilitySector.Count*3} stars",0,130,740,30,20,Dim);
                for(int i=0;i<FacilitySector.Count;i++)
                {
                    int index=i;
                    bool cleared=(wallet.clears&(1<<i))!=0;
                    string state=cleared ? "" : i<unlocked ? "   ·   OPEN" : i==unlocked ? "   ·   NEXT" : "   ·   SEALED";
                    var row=ButtonAt(card,$"{i+1:00}   {FacilitySector.Names[i]}{state}",i%2==0 ? -192 : 192,75-i/2*54,
                        360,()=>{ if(index==0) StartStory(true); else LoadSector(index,false); },i==selected,i<=unlocked,
                        TextAnchor.MiddleLeft);
                    if(cleared) StarRow(row.transform,142,0,17,19,BestStars(i));
                }
                ButtonAt(card,"Explore hub",-165,-173,300,()=>EnterHub());
                ButtonAt(card,"Main menu",165,-173,300,()=>Show(Mode.Menu));
                break;
            case Mode.Repair:
                DrawRepair(card);
                DrawEnergy();
                break;
            case Mode.Diagnostics:
                DrawEnergy();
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
                TextAt(card,"Audio",0,170,780,65,42,White);
                Volume(card,"Ambience","Ambience",DefaultAmbience,74);
                Volume(card,"Effects","Effects",DefaultEffects,-35);
                ButtonAt(card,"Back",0,-157,330,()=>Show(settingsReturn),true);
                break;
            default:
                bool pause=mode==Mode.Pause, won=mode==Mode.Won;
                TextAt(card,pause ? "Paused" : won ? "FACILITY RESTORED" : "SIGNAL LOST",0,155,795,70,44,White);
                TextAt(card,won ? "Power restored. Evacuation confirmed." : pause ? (training ? "Training Facility" : $"Chapter {sector.Index+1:00}   /   {FacilitySector.Names[sector.Index]}") : notice,
                    0,89,780,45,23,pause||won ? Mint : Amber);
                if(won) TextAt(card,$"{wallet.TotalStars()} / {FacilitySector.Count*3} stars",0,40,780,34,21,Amber);
                if(pause)
                {
                    TextAt(card,"WASD / Arrow keys   Move      Shift   Sprint      E   Inspect      Tab   Map      R   Restart",0,52,760,28,16,Dim);
                    ButtonAt(card,"Resume",0,17,340,()=>Show(Mode.Play),true);
                    ButtonAt(card,training ? "Restart training" : "Restart chapter",0,-38,340,()=>{
                        if(training) StartTraining(); else LoadSector(sector.Index,false);
                    });
                    ButtonAt(card,"Audio settings",0,-93,340,()=>Settings(Mode.Pause));
                }
                else if(!won) ButtonAt(card,(expired || station==null ? "Restart chapter" : savedCarts==null ? "Retry from entry" : "Restore checkpoint")+"   /   R",0,0,340,Recover,true);
                if(pause && training && !wallet.certified)
                {
                    ButtonAt(card,"Skip training",0,-148,340,FinishTraining);
                    ButtonAt(card,"Main menu",0,-203,340,()=>{training=false; Show(Mode.Menu);});
                }
                else if(training) ButtonAt(card,"Main menu",0,-157,340,()=>{training=false; Show(Mode.Menu);});
                else ButtonAt(card,pause ? "Hub" : won ? "Hub   /   Enter" : "Hub   /   Esc",0,-157,340,()=>EnterHub(sector.Index),won);
                break;
        }
    }

    void OpenDirectory()
    {
        if(!wallet.certified) { StartTraining(); return; }
        selected=Mathf.Min(unlocked,FacilitySector.Count-1);
        walkingHub=false;
        Show(Mode.Hub);
    }

    readonly System.Collections.Generic.List<Button> menuRows=new System.Collections.Generic.List<Button>();
    int menuIndex;

    void HighlightMenu(int index)
    {
        menuIndex=(index+menuRows.Count)%menuRows.Count;
        for(int i=0;i<menuRows.Count;i++)
        {
            var row=menuRows[i];
            bool focused=i==menuIndex;
            row.image.color=focused ? Mint : Color.clear;
            row.transform.GetChild(0).GetComponent<Text>().color=focused ? Ink : White;
            row.transform.GetChild(1).gameObject.SetActive(focused);
        }
    }

    void MenuInput()
    {
        if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.A)||Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.LeftArrow))
            HighlightMenu(menuIndex-1);
        else if(Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.D)||Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.RightArrow))
            HighlightMenu(menuIndex+1);
        else if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)||Input.GetKeyDown(KeyCode.E))
            menuRows[menuIndex].onClick.Invoke();
    }

    void MenuItem(string label,int y,UnityAction action,bool primary=false)
    {
        var bg=ColorBox(ui,label,-383,y,256,48,primary ? Mint : new Color(0,0,0,0));
        bg.raycastTarget=true;
        var button=bg.gameObject.AddComponent<Button>();
        button.onClick.AddListener(action);
        var title=TextAt(bg.transform,label,0,0,218,46,23,primary ? Ink : White,TextAnchor.MiddleLeft);
        button.targetGraphic=bg;
        button.transition=Selectable.Transition.None;
        button.navigation=new Navigation { mode=Navigation.Mode.None };
        TextAt(bg.transform,">",94,1,28,40,25,Ink).gameObject.SetActive(primary);
        int index=menuRows.Count;
        menuRows.Add(button);
        var hover=bg.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
        var enter=new UnityEngine.EventSystems.EventTrigger.Entry { eventID=UnityEngine.EventSystems.EventTriggerType.PointerEnter };
        enter.callback.AddListener(_=>{ if(mode==Mode.Menu && bg.gameObject.activeInHierarchy) HighlightMenu(index); });
        hover.triggers.Add(enter);
    }

    Text FloatingLabel(float x,float y,float width,int size,Color color)
    {
        var plate=ColorBox(ui,"Prompt",x,y,width,42,new Color32(2,13,21,213));
        return TextAt(plate.transform,"",0,0,width-14,40,size,color);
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
        if(mode!=Mode.Play || status==null || objective==null) return;
        bool near=FindPanel();
        UpdateChapterIntro();
        UpdateChapterGuide();
        objective.text=ServicePrompt(near);
        objective.transform.parent.gameObject.SetActive(!scan && objective.text.Length>0);
        objective.transform.parent.GetComponent<RectTransform>().SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,Mathf.Min(800,objective.preferredWidth+42));
        status.color=alarm>=0 && alarm<=5 ? Amber : Mint;
        status.text=alarm>=0 ? $"Exit   {Mathf.CeilToInt(alarm):00}s" :
            ExitReady ? "Exit open" : $"{sector.Index+1:00}    Carts {DockCount()}/{sector.Sockets.Length}    Hints {hints}    Tab  Map";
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
        var map=ColorBox(ui,"Circuit map",436,4,365,300,new Color32(12,24,35,248)).transform;
        schemeView=map;
        TextAt(map,"CIRCUIT MAP",0,124,340,35,21,White);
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
        if(station!=null)
        {
            void Icon(Vector2Int cell,string key)
            {
                var p=Point(cell);
                ColorBox(map,key,p.x,p.y,16,16,Color.white).sprite=FacilityArt.Get(key,sector.Theme);
            }
            for(int i=0;i<3;i++)
                if(station.Needed(i)) Icon(station.Locations[i],StationCircuit.Parts[i]);
            Icon(station.Console,station.Startup<0 ? "repair" : "repair-on");
            Icon(station.Pad,station.Ready ? "charger-on" : "charger");
            foreach(var tile in gridTrap)
            {
                Vector3 pos=tile.transform.position;
                var p=Point(new Vector2Int((int)pos.x,-(int)pos.y));
                ColorBox(map,"Pulse grid",p.x,p.y,5,5,new Color(1,.35f,.28f));
            }
        }
        var end=Point(sector.Exit);
        ColorBox(map,"Airlock marker",end.x,end.y,8,8,ExitReady ? Mint : Amber);
        var start=Point(player);
        mapPlayer=ColorBox(map,"Robot marker",start.x,start.y,7,7,White).rectTransform;
        TextAt(map,"LIVE GREEN   /   RETURN DOTTED   /   FEED OFF AMBER",0,-126,350,28,12,Dim);
    }
}
