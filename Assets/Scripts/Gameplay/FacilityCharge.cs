using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    StationCircuit station;
    float remaining, battery, hintTime, flashTime, pulseTime;
    int hints, cursor;
    bool expired, charged;
    string flash;
    Text energyLabel;
    Image energyFill;
    readonly SpriteRenderer[] chargeRays=new SpriteRenderer[10];
    float chargePhase;
    bool Charging => station!=null && player==station.Pad && battery<100 &&
        (training ? lesson==4 : station.Ready);

    void AnimateCharge(float dt)
    {
        if(station==null || mode!=Mode.Play) return;
        bool active=Charging;
        if(active) chargePhase+=dt;
        for(int i=0;i<chargeRays.Length;i++)
        {
            var ray=chargeRays[i];
            ray.enabled=active;
            if(!active) continue;
            float t=Mathf.Repeat(chargePhase*1.32f+i*.319f,1);
            float side=i%2==0 ? 1 : -1;
            Vector3 origin=At(station.Pad)+new Vector3(side*(.37f+.09f*(i%3)),-.3f,0);
            Vector3 end=robot.transform.position+Vector3.up*.48f;
            ray.transform.position=Vector3.Lerp(origin,end,t)+new Vector3(side*.18f,.32f,0)*Mathf.Sin(t*Mathf.PI);
            ray.transform.localScale=new Vector3(.035f,.06f+.10f*Mathf.Sin(t*Mathf.PI),1);
            ray.transform.rotation=Quaternion.Euler(0,0,side*(t*96-12));
            ray.color=new Color(.35f,1,.93f,Mathf.Sin(t*Mathf.PI));
        }
        if(active) padHalo.color=new Color(.12f,1,.83f,.46f+.16f*Mathf.Sin(chargePhase*9));
    }
    SpriteRenderer padView, consoleView, padHalo;
    readonly SpriteRenderer[] loot=new SpriteRenderer[3];
    readonly List<SpriteRenderer> gridTrap=new List<SpriteRenderer>();
    readonly List<SpriteRenderer> gridGlow=new List<SpriteRenderer>();
    HashSet<Vector2Int> savedCarts;
    bool[] savedGates;
    bool ExitReady => training ? lesson>=11 : power.Exit && (station==null || charged);
    bool NearStation => station!=null && (player-station.Console).sqrMagnitude<=1;
    bool PulseLive => pulseTime>=3.6f;
    bool OnTrap(Vector2Int cell) => sector.Index>=3 && cell.x==sector.Width-9 &&
        Mathf.Abs(cell.y-sector.Height/2)<=1;

    void StartRun()
    {
        station=sector.Index==0 ? null : new StationCircuit(sector);
        remaining=StationCircuit.Limits[sector.Index];
        battery=100;
        hintTime=flashTime=pulseTime=0;
        expired=charged=false;
        savedCarts=null;
        hints=HintLimit;
        died=false; shieldTime=0; lampOn=true;
        cursor=3;
    }

    void SpawnService()
    {
        gridTrap.Clear();
        gridGlow.Clear();
        if(station==null) return;
        padView=Tile(station.Ready ? "charger-on" : "charger",station.Pad,1);
        padHalo=LightAt(station.Pad,3,Mint);
        for(int i=0;i<chargeRays.Length;i++)
        {
            var ray=new GameObject("Charge arc").AddComponent<SpriteRenderer>();
            ray.transform.SetParent(board,false);
            ray.sprite=line;
            ray.sortingOrder=station.Pad.y*3+6;
            ray.enabled=false;
            chargeRays[i]=ray;
        }
        consoleView=Tile(station.Ready ? "repair-on" : "repair",station.Console,2);
        for(int i=0;i<3;i++)
            if(station.Needed(i)) loot[i]=Tile(StationCircuit.Parts[i],station.Locations[i],2);
        if(sector.Index>=3)
            for(int y=-1;y<=1;y++)
            {
                var cell=new Vector2Int(sector.Width-9,sector.Height/2+y);
                gridTrap.Add(Tile("hazard",cell,2));
                gridGlow.Add(LightAt(cell,2.6f,Color.clear));
            }
        UpdateServiceArt();
    }

    void UpdateServiceArt()
    {
        float wave=.5f+.5f*Mathf.Sin(Time.unscaledTime*5);
        Color glow=station.Ready ? Mint : Amber;
        glow.a=station.Startup<0 ? .1f : .16f+.21f*wave;
        padHalo.color=glow;
        robot.Renderer.color=battery<=20 ? new Color(1,.58f+.2f*wave,.35f) : wallet.Has(5) ? Amber : Color.white;
        foreach(var tile in gridTrap)
        {
            tile.sprite=FacilityArt.Get(PulseLive ? "hazard-on" : "hazard",sector.Theme);
            tile.color=pulseTime>=2.4f && !PulseLive ? Color.Lerp(Amber,Color.white,.5f+.5f*Mathf.Cos(pulseTime*21)) : Color.white;
        }
        // Floor glow reads the grid state from a distance: red live, flickering amber arming, faint green safe.
        for(int i=0;i<gridGlow.Count;i++)
            gridGlow[i].color=PulseLive ? new Color(1,.24f,.16f,.30f+.12f*wave) :
                pulseTime>=2.4f ? new Color(1,.62f,.2f,.10f+.16f*(.5f+.5f*Mathf.Cos(pulseTime*21))) :
                new Color(.2f,.84f,.57f,.08f);
    }

    void Message(string text) { flash=text; flashTime=2; }

    void Pickup()
    {
        int i=station.Collect(player);
        if(i<0) return;
        loot[i].enabled=false;
        PlaySound("activate");
        Message(StationCircuit.Parts[i]+" collected");
        if(scan) DrawUi();
    }

    bool SwitchesChanged()
    {
        for(int i=0;i<savedGates.Length;i++)
            if(savedGates[i]!=power.Active(sector.Panels[i].Gate)) return true;
        return false;
    }

    void SavePad()
    {
        charged=true;
        savedCarts=new HashSet<Vector2Int>(carts);
        savedGates=System.Array.ConvertAll(sector.Panels,p=>power.Active(p.Gate));
        Message("Checkpoint saved");
        PlaySound("clear");
        RefreshPower();
        CheckAlarm();
    }

    void Recover()
    {
        if(expired || station==null) { LoadSector(sector.Index,false); return; }
        float time=remaining;
        int left=hints;
        if(savedCarts==null)
            LoadSector(sector.Index,false);
        else
        {
            player=station.Pad;
            carts.Clear(); carts.UnionWith(savedCarts);
            power=new FacilityPower(sector);
            power.RestoreSwitches(savedGates,carts);
            motion=workPose=pulseTime=0;
            scan=false; movingCart=null; notice="";
            battery=100;
            // The evacuation window only runs while the airlock is powered.
            if(!ExitReady) alarm=-1;
            CreateBoard();
            Show(Mode.Play);
            Message("Checkpoint restored");
        }
        remaining=time;
        hints=left; died=true;
    }

    void RunClock(float dt)
    {
        if(mode!=Mode.Play && mode!=Mode.Repair && mode!=Mode.Diagnostics) return;
        flashTime-=dt; hintTime-=dt; shieldTime-=dt; introTime-=dt;
        if(power.Hazard && System.Array.IndexOf(sector.Hazards,player)>=0 && ElectricHit("Live test floor")) return;
        if(station==null) return;
        float previous=remaining;
        remaining=Mathf.Max(0,remaining-dt);
        if(alarm>=0) alarm=Mathf.Max(0,alarm-dt);
        if(remaining==0 || alarm==0)
        {
            expired=true;
            Fail(alarm==0 ? "Evacuation window expired" : "Chapter time expired");
            return;
        }
        if(remaining<=30 && Mathf.CeilToInt(previous)!=Mathf.CeilToInt(remaining) &&
            (remaining<=5 || Mathf.CeilToInt(remaining)%10==0)) PlaySound("countdown");
        if(station.Advance(dt))
        {
            padView.sprite=FacilityArt.Get("charger-on",sector.Theme);
            PlaySound("relay");
            Message("Charger online");
        }
        pulseTime=Mathf.Repeat(pulseTime+dt,5.5f);
        if(PulseLive && OnTrap(player) && ElectricHit("Pulse grid overload")) return;
        float before=battery;
        if(player==station.Pad && station.Ready)
        {
            battery=Mathf.Min(100,battery+dt*(wallet.Has(0) ? 26 : 20));
            if(!charged || before<100 && battery==100 && (savedCarts==null || !savedCarts.SetEquals(carts) || SwitchesChanged())) SavePad();
        }
        else battery-=dt*(100f/(wallet.Has(1) ? 216 : 180));
        if(before>10 && battery<=10) PlaySound("alarm");
        if(battery<=0) { Fail("Battery depleted"); return; }
        UpdateServiceArt();
        AnimateCharge(dt);
        UpdateEnergy();
    }

    void DrawEnergy()
    {
        energyLabel=null;
        if(station==null) return;
        energyLabel=FloatingLabel(477,308,270,18,White);
        var track=ColorBox(energyLabel.transform.parent,"Battery",0,-26,270,16,Ink);
        energyFill=ColorBox(track.transform,"Energy",0,0,264,10,Mint);
        for(int i=1;i<12;i++) ColorBox(track.transform,"Cell",i*22-132,0,3,12,Ink);
        energyFill.rectTransform.pivot=new Vector2(0,.5f);
        energyFill.rectTransform.anchoredPosition=new Vector2(-132,0);
        UpdateEnergy();
    }

    void UpdateEnergy()
    {
        if(energyLabel==null) return;
        int s=Mathf.CeilToInt(remaining);
        energyLabel.text=training ? $"Battery   {Mathf.CeilToInt(battery)}%" : $"{s/60:00}:{s%60:00}      Battery   {Mathf.CeilToInt(battery)}%";
        if(Charging) energyLabel.text=(training ? "" : $"{s/60:00}:{s%60:00}     ")+$"Charging   {Mathf.CeilToInt(battery)}%";
        energyLabel.color=!training && s<=30 ? new Color(1,.38f,.32f) : White;
        energyFill.color=Charging ? Color.Lerp(Mint,White,.5f+.5f*Mathf.Sin(chargePhase*9)) : battery<=20 ? Amber : Mint;
        energyFill.rectTransform.localScale=new Vector3(battery*.01f,1,1);
    }
}
