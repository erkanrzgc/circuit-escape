using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    static readonly Color Ink=new Color32(8,15,23,255), PanelColor=new Color32(17,29,40,255),
        Mint=new Color32(111,246,220,255), White=new Color32(234,244,247,255),
        Dim=new Color32(147,173,189,255), Amber=new Color32(255,183,93,255);
    static readonly string[] AudioNames={"step","push","activate","door","countdown","failure","clear","relay","breaker","alarm"};
    readonly Dictionary<Vector2Int,SpriteRenderer> cartViews=new Dictionary<Vector2Int,SpriteRenderer>();
    readonly Dictionary<Vector2Int,SpriteRenderer> walls=new Dictionary<Vector2Int,SpriteRenderer>();
    readonly Dictionary<string,AudioClip> effects=new Dictionary<string,AudioClip>();
    readonly List<SpriteRenderer> stripes=new List<SpriteRenderer>();
    readonly List<bool> stripeReturns=new List<bool>();
    Transform board,canvas,ui;
    Camera cameraView;
    AudioSource hum,previousHum,fx,machineHum;
    float ambienceTransition=1;
    readonly AudioClip[] areaAmbience=new AudioClip[3];
    SpriteRenderer door,machine;
    SpriteRenderer[] sockets,hazards,controls;
    Sprite line;
    Text status;

    void CreatePresentation()
    {
        var cam=new GameObject("Facility camera");
        cameraView=cam.AddComponent<Camera>();
        cameraView.orthographic=true;
        cameraView.orthographicSize=4.6f;
        cameraView.backgroundColor=Ink;
        cameraView.clearFlags=CameraClearFlags.SolidColor;
        cam.AddComponent<AudioListener>();
        var hud=new GameObject("Facility interface",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        hud.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
        var scale=hud.GetComponent<CanvasScaler>();
        scale.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution=new Vector2(1280,720);
        scale.matchWidthOrHeight=.5f;
        canvas=hud.transform;
        if(EventSystem.current==null) new GameObject("Input system",typeof(EventSystem),typeof(StandaloneInputModule));
        line=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,Texture2D.whiteTexture.width,Texture2D.whiteTexture.height),
            new Vector2(.5f,.5f),Texture2D.whiteTexture.width);
        hum=gameObject.AddComponent<AudioSource>();
        previousHum=gameObject.AddComponent<AudioSource>();
        machineHum=gameObject.AddComponent<AudioSource>();
        fx=gameObject.AddComponent<AudioSource>();
        foreach(string name in AudioNames) effects[name]=Resources.Load<AudioClip>("Audio/"+name);
        hum.loop=previousHum.loop=machineHum.loop=true;
        areaAmbience[0]=Resources.Load<AudioClip>("Audio/ambience");
        areaAmbience[1]=Resources.Load<AudioClip>("Audio/ambience-testing");
        areaAmbience[2]=Resources.Load<AudioClip>("Audio/ambience-containment");
        hum.clip=areaAmbience[0];
        machineHum.clip=Resources.Load<AudioClip>("Audio/machine");
        hum.volume=PlayerPrefs.GetFloat("Ambience",.42f);
        if(hum.clip!=null) hum.Play();
        if(machineHum.clip!=null) machineHum.Play();
    }

    void PlaySound(string name)
    {
        if(effects.TryGetValue(name,out var clip) && clip!=null)
            fx.PlayOneShot(clip,PlayerPrefs.GetFloat("Effects",.72f));
    }

    static Vector3 At(Vector2Int cell) => new Vector3(cell.x,-cell.y,0);
    SpriteRenderer Tile(string key,Vector2Int cell,int order)
    {
        var sprite=new GameObject(key).AddComponent<SpriteRenderer>();
        sprite.transform.SetParent(board,false);
        sprite.transform.position=At(cell);
        sprite.sortingOrder=order;
        if(key=="wall")
        {
            int pattern=(cell.x*7+cell.y*3)%11;
            if(pattern==2)
            {
                key="lamp";
                LightAt(cell+Vector2Int.up,3.8f,new Color(.14f,.88f,1,.18f));
            }
            else if(pattern%3!=0) key="bulkhead";
        }
        if(key.StartsWith("floor"))
        {
            float tone=.85f+.09f*Mathf.Sin(cell.x*.52f+cell.y*.36f);
            sprite.color=new Color(tone,tone,tone);
        }
        sprite.sprite=FacilityArt.Get(key,sector.Theme);
        return sprite;
    }

    void CreateBoard()
    {
        if(board!=null) { board.gameObject.SetActive(false); Destroy(board.gameObject); }
        board=new GameObject("Sector "+(sector.Index+1)).transform;
        cartViews.Clear(); walls.Clear(); stripes.Clear(); stripeReturns.Clear();
        for(int y=0;y<sector.Height;y++)
        for(int x=0;x<sector.Width;x++)
        {
            var p=new Vector2Int(x,y);
            if(sector.Tiles[x,y]=='#') walls[p]=Tile("wall",p,y*3+4);
            else
            {
                Tile(training ? "practice" : (x+y)%2==0 ? "floor0" : "floor1",p,-10);
                if(sector.Tiles[x,y]=='M') walls[p]=Tile("machine",p,y*3+4);
            }
        }
        foreach(var p in carts) cartViews[p]=Tile("battery",p,p.y*3+2);
        sockets=new SpriteRenderer[sector.Sockets.Length];
        for(int i=0;i<sockets.Length;i++) sockets[i]=Tile("socket",sector.Sockets[i],2);
        hazards=new SpriteRenderer[sector.Hazards.Length];
        for(int i=0;i<hazards.Length;i++) hazards[i]=Tile("hazard",sector.Hazards[i],2);
        controls=new SpriteRenderer[sector.Panels.Length];
        for(int i=0;i<controls.Length;i++) controls[i]=Tile(sector.Panels[i].Kind,sector.Panels[i].Cell,sector.Panels[i].Cell.y*3+2);
        machine=Tile("machine",sector.Machine,sector.Machine.y*3+2);
        door=Tile("door",sector.Exit,sector.Exit.y*3+2);
        foreach(var wire in power.Wires)
        {
            var a=At(wire.From); var b=At(wire.To);
            float shift=wire.Return ? -.13f : .13f;
            a+=new Vector3(shift,shift); b+=new Vector3(shift,shift);
            var elbow=new Vector3(b.x,a.y);
            Segment(a,elbow,wire.Return);
            Segment(elbow,b,wire.Return);
        }
        robot=FacilityRobot.Create(board);
        robot.transform.position=At(player)+Vector3.down*.27f;
        robot.Pose(facing,-1,false);
        cameraView.transform.position=At(player)+Vector3.back*10;
        SpawnService();
        SpawnRewards();
        CreateLighting();
        RefreshPower();
    }

    void Segment(Vector3 a,Vector3 b,bool ret)
    {
        float length=Vector3.Distance(a,b);
        var go=new GameObject(ret ? "Return conductor" : "Feed conductor");
        go.transform.SetParent(board,false);
        go.transform.position=(a+b)*.5f;
        go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
        go.transform.localScale=new Vector3(length,ret ? .045f : .077f,1);
        var sprite=go.AddComponent<SpriteRenderer>();
        sprite.sprite=line;
        sprite.sortingOrder=-3;
        var sleeve=new GameObject("Recess").AddComponent<SpriteRenderer>();
        sleeve.transform.SetParent(board,false);
        sleeve.transform.SetPositionAndRotation(go.transform.position,go.transform.rotation);
        sleeve.transform.localScale=new Vector3(length+.06f,ret ? .103f : .14f,1);
        sleeve.sprite=line;
        sleeve.color=new Color32(5,12,18,230);
        sleeve.sortingOrder=-4;
        stripes.Add(sprite); stripeReturns.Add(ret);
    }

    void RefreshPower(bool updateSchematic=true)
    {
        if(door==null) return;
        door.sprite=FacilityArt.Get(ExitReady ? "door-on" : "door",sector.Theme);
        machine.sprite=FacilityArt.Get(power.Machine ? "machine-on" : "machine",sector.Theme);
        for(int i=0;i<sockets.Length;i++)
            sockets[i].sprite=FacilityArt.Get(carts.Contains(sector.Sockets[i]) ? "socket-on" : "socket",sector.Theme);
        for(int i=0;i<hazards.Length;i++)
            hazards[i].sprite=FacilityArt.Get(power.Hazard ? "hazard-on" : "hazard",sector.Theme);
        for(int i=0;i<controls.Length;i++)
        {
            var panel=sector.Panels[i];
            controls[i].sprite=FacilityArt.Get(panel.Kind+(power.Active(panel.Gate) ? "-on" : ""),sector.Theme);
        }
        for(int i=0;i<stripes.Count;i++)
        {
            bool live=power.Energized(power.Wires[i/2]);
            stripes[i].color=live ? (scan ? Mint : new Color32(49,166,148,255)) :
                power.ConnectedReturn(power.Wires[i/2]) ? new Color32(120,174,241,255) :
                stripeReturns[i] ? new Color32(82,108,135,255) : new Color32(151,100,48,255);
            var scale=stripes[i].transform.localScale;
            scale.y=scan ? (stripeReturns[i] ? .09f : .13f) : (stripeReturns[i] ? .045f : .077f);
            stripes[i].transform.localScale=scale;
        }
        if(updateSchematic && scan && mode==Mode.Play && status!=null) DrawSchematic();
    }

    void UpdateView()
    {
        UpdateAmbience();
        if(robot==null || sector==null) return;
        if(!training) UpdateLighting();
        if(mode==Mode.Play && !training)
        {
            if(tokenView!=null) tokenView.transform.position=At(tokenCell)+Vector3.up*.08f*Mathf.Sin(Time.time*4);
            if(workLight!=null)
            {
                workLight.enabled=lampOn;
                workLight.transform.position=robot.transform.position+new Vector3(facing.x,-facing.y)*1.5f;
            }
            if(station==null && wallet.Has(5)) robot.Renderer.color=Amber;
        }
        machineHum.volume=mode==Mode.Play && power!=null && power.Machine ?
            Mathf.Clamp01(1-Vector2Int.Distance(player,sector.Machine)/11)*hum.volume*.50f : 0;
        if((mode==Mode.Play || mode==Mode.Hub) && motion>0)
        {
            motion=Mathf.Max(0,motion-Time.unscaledDeltaTime);
            float t=1-motion/moveDuration;
            robot.transform.position=Vector3.Lerp(from,At(player),Mathf.SmoothStep(0,1,t))+Vector3.down*.27f;
            if(movingCart!=null) movingCart.transform.position=Vector3.Lerp(cartFrom,cartTo,Mathf.SmoothStep(0,1,t));
            robot.Pose(facing,(leftFoot ? .5f : 0)+t*.499f,movingCart!=null);
            if(!contactPlayed && t>=.76f)
            {
                contactPlayed=true;
                PlaySound(movingCart==null ? "step" : "push");
            }
        }
        else if(mode==Mode.Play || mode==Mode.Diagnostics || mode==Mode.Hub)
        {
            workPose=Mathf.Max(0,workPose-Time.unscaledDeltaTime);
            robot.Pose(facing,workPose>0 ? 1-workPose/.35f : -1,false,workPose>0);
        }
        robot.Renderer.sortingOrder=player.y*3+3;
        foreach(var cart in cartViews) cart.Value.sortingOrder=cart.Key.y*3+2;
        float halfY=cameraView.orthographicSize,halfX=halfY*cameraView.aspect;
        var target=robot.transform.position;
        int width=walkingHub ? 29 : sector.Width, height=walkingHub ? 16 : sector.Height;
        target.x=halfX*2>=width ? (width-1)*.5f : Mathf.Clamp(target.x,halfX-.5f,width-halfX-.5f);
        target.y=-Mathf.Clamp(-target.y,halfY-.5f,height-halfY-.5f);
        target.z=-10;
        cameraView.transform.position=Vector3.Lerp(cameraView.transform.position,target,1-Mathf.Exp(-10*Time.unscaledDeltaTime));
        foreach(var pair in walls)
        {
            var cell=pair.Key;
            var tint=Color.white;
            if(cell.y==player.y+1 && Mathf.Abs(cell.x-player.x)<=1) tint.a=.46f;
            if(pair.Value.color==tint) continue;
            pair.Value.color=tint;
        }
    }

    void UpdateAmbience()
    {
        var desired=areaAmbience[sector==null || mode==Mode.Menu || walkingHub ? 0 : sector.Theme];
        if(desired!=null && desired!=hum.clip)
        {
            (hum,previousHum)=(previousHum,hum);
            hum.clip=desired;
            hum.volume=0;
            hum.Play();
            ambienceTransition=0;
        }
        ambienceTransition=Mathf.Min(1,ambienceTransition+Time.unscaledDeltaTime/.65f);
        float ceiling=PlayerPrefs.GetFloat("Ambience",.42f)*.75f;
        hum.volume=ceiling*ambienceTransition;
        previousHum.volume=ceiling*(1-ambienceTransition);
        if(ambienceTransition==1 && previousHum.isPlaying) previousHum.Stop();
    }
}
