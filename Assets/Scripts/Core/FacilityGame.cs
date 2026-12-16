using System.Collections.Generic;
using UnityEngine;

public sealed partial class FacilityGame : MonoBehaviour
{
    enum Mode { Menu, Shop, Story, Hub, Play, Pause, Repair, Diagnostics, Settings, Failed, Won }

    const float StepTime=.155f, PushTime=.22f;
    Mode mode, settingsReturn;
    FacilitySector sector;
    FacilityPower power;
    readonly HashSet<Vector2Int> carts = new HashSet<Vector2Int>();
    Vector2Int player, facing=Vector2Int.down;
    int unlocked, selected;
    bool scan, continuity;
    float motion, moveDuration=StepTime, alarm=-1, workPose;
    bool leftFoot, contactPlayed;
    string notice="";
    Vector3 from, cartFrom, cartTo;
    SpriteRenderer movingCart;
    FacilityRobot robot;
    FacilitySector.Panel activePanel;
    int lastClear=-1, stepCount;
    bool[] clearResult=new bool[3];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void StartGame() => new GameObject("Circuit Escape / Facility").AddComponent<FacilityGame>();


    void Awake()
    {
        var args=System.Environment.GetCommandLineArgs();
        checking=System.Array.IndexOf(args,"-facility-verify")>=0;
        demo=System.Array.IndexOf(args,"-facility-demo")>=0;
        wallet=checking || demo ? new EnergyWallet() : EnergyWallet.Load();
        unlocked=Mathf.Clamp(wallet.unlocked,0,FacilitySector.Count);
        OpenFullScreen(args);
        CreatePresentation();
        OpenProfile();
    }

    // Unity remembers the last window size, so one windowed run would open every later launch in a small window.
    // A normal launch always starts full screen at the desktop resolution; -screen-* arguments and test runs keep theirs.
    void OpenFullScreen(string[] args)
    {
        if(checking || demo || System.Array.Exists(args,a=>a.StartsWith("-screen-"))) return;
        var desktop=Screen.currentResolution;
        Screen.SetResolution(desktop.width,desktop.height,FullScreenMode.FullScreenWindow);
    }

    // Every launch opens the main menu. A new profile sees Play locked until training is finished.
    void OpenProfile() => Show(Mode.Menu);

    void Update()
    {
        UpdateView();
        if(mode==Mode.Menu) { MenuInput(); return; }
        if(mode==Mode.Story) { StoryFrame(); return; }
        if(mode==Mode.Shop) { if(Input.GetKeyDown(KeyCode.Escape)) LeaveShop(); return; }
        if(training) TrainingClock(Time.unscaledDeltaTime);
        else RunClock(Time.unscaledDeltaTime);
        if(mode==Mode.Repair)
        {
            if(!demo) RepairInput();
            return;
        }
        if(mode==Mode.Won)
        {
            if(Confirmed() || Input.GetKeyDown(KeyCode.Escape)) EnterHub(sector.Index);
            return;
        }
        if(mode==Mode.Failed && !training)
        {
            if(Confirmed()) { Recover(); return; }
            if(Input.GetKeyDown(KeyCode.Escape)) { EnterHub(sector.Index); return; }
        }
        if(Input.GetKeyDown(KeyCode.Escape))
        {
            if(mode==Mode.Play) Show(Mode.Pause);
            else if(mode==Mode.Pause || mode==Mode.Diagnostics) Show(Mode.Play);
            else if(mode==Mode.Settings) Show(settingsReturn);
            else if(mode==Mode.Hub) Show(Mode.Menu);
            return;
        }
        if(mode==Mode.Diagnostics)
        {
            if(Input.GetKeyDown(KeyCode.E)) OperatePanel();
            if(Input.GetKeyDown(KeyCode.Tab)) Show(Mode.Play);
            return;
        }
        if((mode==Mode.Play || mode==Mode.Failed) && Input.GetKeyDown(KeyCode.R))
        { if(training) StartTraining(); else if(mode==Mode.Failed) Recover(); else LoadSector(sector.Index,false); return; }
        if(mode==Mode.Hub && walkingHub)
        {
            if(motion>0) return;
            if(Input.GetKeyDown(KeyCode.E))
            {
                int gate=HubGate();
                if(gate>=0 && gate<=unlocked) LoadSector(gate,false);
                return;
            }
            if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) HubStep(Vector2Int.down);
            else if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) HubStep(Vector2Int.up);
            else if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) HubStep(Vector2Int.left);
            else if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) HubStep(Vector2Int.right);
            return;
        }
        if(mode!=Mode.Play) return;
        if(training)
        {
            if(motion>0) return;
            foreach(var key in new[]{KeyCode.E,KeyCode.Tab,KeyCode.H})
                if(Input.GetKeyDown(key)) { TrainingKey(key); return; }
            TrainStepFromInput();
            return;
        }
        if(Input.GetKeyDown(KeyCode.F) && workLight!=null) lampOn=!lampOn;
        if(Input.GetKeyDown(KeyCode.H) && hints>0 && hintTime<=0)
        {
            flashTime=0; hintTime=7; hints--;
            if(scan) { scan=false; DrawUi(); RefreshPower(); }
        }
        if(Input.GetKeyDown(KeyCode.Tab)) { scan=!scan; DrawUi(); RefreshPower(); }
        if(motion>0) { UpdateHud(); return; }
        if(Input.GetKeyDown(KeyCode.E) && NearStation && station.Startup<0)
        {
            if(station.Complete) { scan=false; RefreshPower(false); Show(Mode.Repair); }
            else Message("Missing: "+MissingParts());
            return;
        }
        if(Input.GetKeyDown(KeyCode.E) && FindPanel())
        {
            continuity=false;
            Show(Mode.Diagnostics);
            return;
        }
        if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) Step(Vector2Int.down);
        else if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) Step(Vector2Int.up);
        else if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) Step(Vector2Int.left);
        else if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) Step(Vector2Int.right);
        UpdateHud();
    }

    static bool Confirmed() =>
        Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.E);

    bool FindPanel()
    {
        int distance=2;
        foreach(var panel in sector.Panels)
        {
            int near=Mathf.Abs(panel.Cell.x-player.x)+Mathf.Abs(panel.Cell.y-player.y);
            if(near>=distance) continue;
            activePanel=panel;
            distance=near;
        }
        return distance<2;
    }

    void OperatePanel()
    {
        bool door=ExitReady;
        bool floor=power.Hazard;
        if(power.Operate(activePanel))
        {
            notice=activePanel.Name+(power.Active(activePanel.Gate) ? " closed" : " opened");
            workPose=.35f;
            PlaySound(activePanel.Gate=="control" ? "relay" :
                activePanel.Gate=="source" || activePanel.Gate=="hazard" || activePanel.Gate=="damaged" ? "breaker" : "activate");
            if(door!=ExitReady) PlaySound("door");
            if(floor && !power.Hazard) PlaySound("clear");
        }
        else notice="Open the main isolator before servicing this link.";
        CheckAlarm();
        RefreshPower();
        DrawUi();
    }

    void TrainStepFromInput()
    {
        if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)) TrainStep(Vector2Int.down,Sprint);
        else if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)) TrainStep(Vector2Int.up,Sprint);
        else if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)) TrainStep(Vector2Int.left,Sprint);
        else if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)) TrainStep(Vector2Int.right,Sprint);
    }

    void LoadSector(int index,bool restoreProgress=true)
    {
        if(!wallet.certified) { StartTraining(); return; }
        training=false;
        walkingHub=false;
        selected=index;
        sector=FacilitySector.Create(index);
        player=sector.Entry;
        facing=Vector2Int.down;
        carts.Clear();
        foreach(var p in sector.Carts) carts.Add(p);
        power=new FacilityPower(sector);
        power.Update(carts);
        if(restoreProgress && index==0 && index<unlocked) power.RestoreCompleted(carts);
        StartRun();
        scan=false; motion=0; workPose=0; alarm=-1; movingCart=null;
        notice=""; lastClear=-1; earned=0;
        introTime=IntroSeconds;
        CreateBoard();
        Show(Mode.Play);
    }

    bool Step(Vector2Int direction)
    {
        facing=direction;
        Vector2Int next=player+direction;
        if(!sector.Walkable(next) || next==sector.Exit && !ExitReady) return false;
        if(next==sector.Machine || station!=null && next==station.Console) return false;
        foreach(var panel in sector.Panels) if(next==panel.Cell) return false;
        movingCart=null;
        if(carts.Contains(next))
        {
            var beyond=next+direction;
            if(!sector.Walkable(beyond)||carts.Contains(beyond)||beyond==sector.Exit||beyond==sector.Machine) return false;
            foreach(var panel in sector.Panels) if(beyond==panel.Cell) return false;
            foreach(var cell in sector.Hazards) if(beyond==cell) return false;
            if(sector.Tiles[beyond.x,beyond.y]=='#') return false;
            if(station!=null && (beyond==station.Console || beyond==station.Pad ||
                System.Array.IndexOf(station.Locations,beyond)>=0 || OnTrap(beyond))) return false;
            movingCart=cartViews[next];
            cartViews.Remove(next); cartViews[beyond]=movingCart;
            carts.Remove(next); carts.Add(beyond);
            cartFrom=At(next); cartTo=At(beyond);
        }
        bool door=ExitReady;
        int docks=DockCount();
        if(movingCart!=null)
        {
            var before=next;
            var after=before+direction;
            foreach(var socket in sector.Sockets)
            {
                if(socket==before) docks++;
                if(socket==after) docks--;
            }
        }
        BeginStep(next,movingCart!=null);
        if(tokenView!=null && player==tokenCell)
        {
            tokenView.enabled=false;
            Credit(wallet.Award(ref wallet.tokens,sector.Index,10));
        }
        if(station!=null)
        {
            if(movingCart!=null) battery-=1.5f;
            if(battery<=0) { Fail("Battery depleted"); return true; }
            if(PulseLive && OnTrap(player) && ElectricHit("Pulse grid overload")) return true;
            Pickup();
        }
        power.Update(carts);
        if(door!=ExitReady) PlaySound("door");
        else if(movingCart!=null && docks!=DockCount()) PlaySound("activate");
        CheckAlarm();
        RefreshPower(movingCart!=null);
        foreach(var hazard in sector.Hazards)
            if(player==hazard && power.Hazard && ElectricHit("Live test floor")) return true;
        if(player==sector.Exit && ExitReady)
        {
            unlocked=Mathf.Max(unlocked,sector.Index+1);
            earned=wallet.Clear(sector.Index,hints==HintLimit,!died);
            lastClear=sector.Index;
            clearResult=new[]{true,hints==HintLimit,!died};
            SaveWallet();
            PlaySound("clear");
            if(sector.Index==FacilitySector.Count-1) Show(Mode.Won);
            else EnterHub(sector.Index);
        }
        return true;
    }

    void BeginStep(Vector2Int next,bool pushing)
    {
        from=At(player);
        player=next;
        moveDuration=pushing ? PushTime : StepTime/(Sprint ? 1.55f : 1f)/(wallet.Has(2) ? 1.1f : 1f);
        if(!training && mode==Mode.Play && Sprint && station!=null && !pushing) battery-=.18f;
        motion=moveDuration;
        stepCount++;
        leftFoot=!leftFoot;
        contactPlayed=false;
    }

    int DockCount()
    {
        int count=0;
        foreach(var socket in sector.Sockets) if(carts.Contains(socket)) count++;
        return count;
    }

    void CheckAlarm()
    {
        if(sector.Index==FacilitySector.Count-1 && ExitReady && alarm<0)
        {
            alarm=35;
            alarm=remaining=Mathf.Min(remaining,alarm);
            notice="Evacuation window open. Reach the airlock.";
            PlaySound("alarm");
        }
    }

    void Fail(string reason)
    {
        died=true;
        notice=reason;
        PlaySound("failure");
        robot.Pose(facing,0,false,overloaded:true);
        Show(Mode.Failed);
    }

    void Show(Mode state)
    {
        mode=state;
        if(board!=null) board.gameObject.SetActive(state!=Mode.Menu && state!=Mode.Shop && state!=Mode.Won &&
            (state!=Mode.Hub || walkingHub));
        DrawUi();
    }
}
