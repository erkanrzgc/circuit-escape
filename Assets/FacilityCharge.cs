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
    SpriteRenderer padView, consoleView, padHalo;
    readonly SpriteRenderer[] loot=new SpriteRenderer[3];
    readonly List<SpriteRenderer> gridTrap=new List<SpriteRenderer>();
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
        if(station==null) return;
        padView=Tile(station.Ready ? "charger-on" : "charger",station.Pad,1);
        padHalo=LightAt(station.Pad,3,Mint);
        consoleView=Tile(station.Ready ? "repair-on" : "repair",station.Console,2);
        for(int i=0;i<3;i++)
            if(station.Needed(i)) loot[i]=Tile(StationCircuit.Parts[i],station.Locations[i],2);
        if(sector.Index>=3)
            for(int y=-1;y<=1;y++)
                gridTrap.Add(Tile("hazard",new Vector2Int(sector.Width-9,sector.Height/2+y),2));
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
        flashTime-=dt; hintTime-=dt; shieldTime-=dt;
        if(power.Hazard && System.Array.IndexOf(sector.Hazards,player)>=0 && ElectricHit("Live test floor")) return;
        if(station==null) return;
        float previous=remaining;
        remaining=Mathf.Max(0,remaining-dt);
        if(alarm>=0) alarm=Mathf.Max(0,alarm-dt);
        if(remaining==0 || alarm==0)
        {
            expired=true;
            Fail(alarm==0 ? "Evacuation window expired" : "Sector time expired");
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
        UpdateEnergy();
    }

    void DrawEnergy()
    {
        energyLabel=null;
        if(station==null) return;
        energyLabel=FloatingLabel(477,308,270,18,White);
        var track=ColorBox(energyLabel.transform.parent,"Battery",0,-20,270,3,Ink);
        energyFill=ColorBox(track.transform,"Energy",0,0,270,3,Mint);
        energyFill.rectTransform.pivot=new Vector2(0,.5f);
        energyFill.rectTransform.anchoredPosition=new Vector2(-135,0);
        UpdateEnergy();
    }

    void UpdateEnergy()
    {
        if(energyLabel==null) return;
        int s=Mathf.CeilToInt(remaining);
        energyLabel.text=training ? $"Battery   {Mathf.CeilToInt(battery)}%" : $"{s/60:00}:{s%60:00}      Battery   {Mathf.CeilToInt(battery)}%";
        energyLabel.color=s<=30 ? new Color(1,.38f,.32f) : White;
        energyFill.color=battery<=20 ? Amber : Mint;
        energyFill.rectTransform.localScale=new Vector3(battery*.01f,1,1);
    }
}
