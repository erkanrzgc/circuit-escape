using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class FacilityGame
{
    void Start()
    {
        var args=Environment.GetCommandLineArgs();
        int flag=Array.IndexOf(args,"-facility-verify");
        if(flag>=0 && flag+1<args.Length)
            StartCoroutine(VerifyFacility(args[flag+1],Array.IndexOf(args,"-facility-slice")>=0));
        int demoFlag=Array.IndexOf(args,"-facility-demo");
        if(demoFlag>=0 && demoFlag+1<args.Length) StartCoroutine(RunDemo(args[demoFlag+1]));
    }

    bool WalkTo(Vector2Int destination)
    {
        var queue=new Queue<Vector2Int>();
        var previous=new Dictionary<Vector2Int,Vector2Int> { [player]=player };
        queue.Enqueue(player);
        while(queue.Count!=0 && !previous.ContainsKey(destination))
        {
            var cell=queue.Dequeue();
            foreach(var offset in new[] {Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
            {
                var next=cell+offset;
                if(previous.ContainsKey(next) || !sector.Walkable(next) || carts.Contains(next) ||
                    next==sector.Machine || (next==sector.Exit && !ExitReady) || station!=null && next==station.Console || OnTrap(next) && PulseLive) continue;
                if(Array.Exists(sector.Panels,p=>p.Cell==next) || power.Hazard && Array.IndexOf(sector.Hazards,next)>=0) continue;
                previous.Add(next,cell); queue.Enqueue(next);
            }
        }
        if(!previous.ContainsKey(destination)) return false;
        var route=new Stack<Vector2Int>();
        for(var p=destination;p!=player;p=previous[p]) route.Push(p);
        while(route.Count!=0)
            if(!Step(route.Pop()-player)) return false;
        return true;
    }

    void VerifySwitch(string gate)
    {
        var panel=Array.Find(sector.Panels,p=>p.Gate==gate);
        foreach(var step in new[] {Vector2Int.up,Vector2Int.down,Vector2Int.left,Vector2Int.right})
        {
            if(!WalkTo(panel.Cell+step)) continue;
            Require(power.Operate(panel),"Unable to toggle "+gate);
            RefreshPower();
            CheckAlarm();
            return;
        }
        throw new InvalidOperationException("No route to "+gate);
    }

    void ConnectLeads()
    {
        Vector2 ScreenPoint(float x,float y) =>
            RectTransformUtility.WorldToScreenPoint(null,patch.TransformPoint(new Vector3(x,y,0)));
        void Drag(int wire,float x,float y)
        {
            RepairControls(ScreenPoint(-138,Row(wire)),true,true,0,false);
            Require(held==wire && dragging,"Failed to grab plug");
            RepairControls(ScreenPoint(0,0),false,true,0,false);
            Require(plugs[wire].anchoredPosition.sqrMagnitude<.1f,"Plug did not follow pointer");
            RepairControls(ScreenPoint(x,y),false,false,0,false);
        }
        // Layout must be up to date for screen-space hit testing.
        Canvas.ForceUpdateCanvases();
        Drag(0,0,0);
        Require(station.Linked==0 && held<0,"Blank drop accepted");
        Drag(0,250,Row((Array.IndexOf(station.Ports,0)+1)%4));
        Require(station.Linked==0 && station.Startup<0,"Mismatched lead accepted");
        for(int i=0;i<4;i++)
        {
            int socket=Array.IndexOf(station.Ports,i);
            if(i%2==0) Drag(i,i==0 ? 203 : 370,Row(socket)+31);
            else
            {
                RepairControls(Vector2.zero,false,false,0,true);
                Require(held==i,"Keyboard selected wrong lead");
                for(int n=0;n<4 && targetPort!=socket;n++)
                    RepairControls(Vector2.zero,false,false,1,false);
                RepairControls(Vector2.zero,false,false,0,true);
            }
            Require(station.Connected(i) && !station.Connect(i,socket),"Cable failed or duplicated");
            if(i<3) Require(mode==Mode.Repair && station.Startup<0,"Premature boot");
        }
        Debug.Log("WIRING INPUT VERIFIED");
    }

    void CheckStation()
    {
        Require(!ExitReady && !station.Connect(0,Array.IndexOf(station.Ports,0)),"Parts requirement bypassed");
        for(int i=0;i<3;i++)
            if(station.Needed(i)) Require(WalkTo(station.Locations[i]),"Unreachable spare part");
        Require(station.Complete && WalkTo(station.Console+Vector2Int.up) && NearStation,"Console access failed");
        Debug.Log($"ROUTE {sector.Index+1} entry to console via parts {stepCount} steps");
        Show(Mode.Repair);
        ConnectLeads();
        Require(mode==Mode.Play && station.Startup==StationCircuit.BootSeconds,"Circuit did not connect");
        float budget=remaining;
        Show(Mode.Pause);
        RunClock(12);
        Require(remaining==budget && station.Startup==StationCircuit.BootSeconds && battery==100,"Pause leaked game time");
        Show(Mode.Play);
        RunClock(StationCircuit.BootSeconds-1);
        Require(!station.Ready && !charged,"Premature station activation");
        RunClock(1);
        Require(station.Ready && WalkTo(station.Pad),"Pad inaccessible");
        float prior=remaining, low=battery;
        RunClock(.1f);
        Require(charged && battery>low && remaining<prior,"Charge and clock incorrect");
        Require(WalkTo(station.Pad+Vector2Int.left),"No pad exit");
        battery=.01f;
        RunClock(.1f);
        Require(mode==Mode.Failed,"Battery failure missed");
        prior=remaining;
        Recover();
        Require(mode==Mode.Play && remaining==prior && player==station.Pad && battery==100,"Checkpoint failed");
        if(sector.Index>=3)
        {
            pulseTime=0;
            Require(WalkTo(new Vector2Int(sector.Width-9,sector.Height/2)),"Trap inaccessible");
            RunClock(4);
            Require(mode==Mode.Failed,"Grid did not trip");
            Recover();
        }
    }

    // Every chapter opens with its goal card, a target on the nearest part and a non-empty next step.
    void CheckGuidance()
    {
        Require(introTime>0 && introCard!=null && introCard.gameObject.activeSelf,"Chapter intro card missing");
        if(station!=null) Require(NearestPart().HasValue && ChapterGoal()==NearestPart(),"Target marker not on a part");
        Require(NextStep().Length>0,"Next step prompt empty");
    }

    void SolveSector(int index)
    {
        LoadSector(index,false);
        stepCount=0;
        Require(!power.Exit,"Exit started powered");
        CheckGuidance();
        if(index>0) CheckStation();
        if(index>0 && !ExitReady) Require(ServicePrompt(false).Length>0,"Prompt went blank after charging");
        stepCount=0;
        if(index>0) Debug.Log($"ROUTE {index+1} limit {StationCircuit.Limits[index]}s");
        foreach(var cart in sector.Carts)
        {
            Require(WalkTo(cart+Vector2Int.left),"No access to power cart");
            for(int i=0;i<3;i++) Require(Step(Vector2Int.right),"Unable to dock power cart");
        }
        if(index==0)
        {
            Require(DockCount()==1 && !power.Exit,"Intake must distinguish docking from completing the return");
            Require(TrainingHint().Contains("return"),"Intake hint must advance after docking");
        }
        switch(index)
        {
            case 0: case 1:
                var link=Array.Find(sector.Panels,p=>p.Gate=="return0");
                Require(!power.Operate(link),"Unsafe live return operation accepted");
                VerifySwitch("source");
                Require(power.Measure(link,true).Contains("OPEN CIRCUIT"),"Open return not detected");
                VerifySwitch("return0");
                Require(power.Measure(link,true).Contains("CLOSED"),"Repaired return not detected");
                if(index==1) VerifySwitch("junction");
                VerifySwitch("source");
                break;
            case 2:
                VerifySwitch("source"); VerifySwitch("feed0"); VerifySwitch("source"); break;
            case 3: VerifySwitch("control"); break;
            case 4: case 7:
                VerifySwitch("feed0");
                Require(power.Machine && !power.Exit,"Branches not independent");
                VerifySwitch("feed1"); break;
            case 5:
                Require(power.Hazard,"Test floor not live");
                Require(power.Exit,"Isolation puzzle must begin with a powered airlock");
                VerifySwitch("hazard");
                Require(!power.Hazard && power.Exit,"Breaker must isolate only the test floor");
                Require(power.Measure(Array.Find(sector.Panels,p=>p.Gate=="hazard"),false).StartsWith("0 V"),
                    "Isolated floor probe did not report zero voltage"); break;
            case 6:
                VerifySwitch("damaged"); VerifySwitch("transfer"); break;
        }
        Require(power.Exit,"Repair failed to power airlock");
        if(index==7) Require(alarm>0,"Evacuation timer failed");
        Require(WalkTo(sector.Exit),"No route to powered airlock");
        UpdateHud();
        Require(mode==(index==7 ? Mode.Won : Mode.Hub),"Exit did not complete sector");
        Require(lastClear==index && clearResult[0] && wallet.Stars(index)>=1,"Chapter stars not recorded");
        Debug.Log($"ROUTE {index+1} pad to airlock {stepCount} steps");
    }

    void CheckEvacuationCheckpoint()
    {
        LoadSector(7,false);
        charged=true;
        savedCarts=new HashSet<Vector2Int>(carts);
        savedGates=Array.ConvertAll(sector.Panels,p=>power.Active(p.Gate));
        alarm=20; battery=.01f;
        RunClock(.1f);
        Require(mode==Mode.Failed && !expired,"Evacuation checkpoint setup failed");
        Recover();
        Require(mode==Mode.Play && !ExitReady && alarm<0,"Evacuation alarm survived an unpowered checkpoint");
        var ledger=new EnergyWallet();
        Require(ledger.Stars(3)==0 && ledger.Clear(3,false,true)==125 && ledger.Stars(3)==2 &&
            ledger.Clear(3,true,false)==50 && ledger.Stars(3)==3 && ledger.TotalStars()==3,"Star ledger incorrect");
        Debug.Log("STARS AND EVACUATION CHECKPOINT VERIFIED");
    }

    static void Require(bool condition,string reason)
    {
        if(!condition) throw new InvalidOperationException(reason);
    }

    void CheckGraduation()
    {
        var right=Vector2Int.right;
        void Walk(Vector2Int dir,int count=1)
        {
            for(int i=0;i<count;i++) TrainStep(dir,true);
        }
        Require(training && lesson==0 && !wallet.certified,"Training gate bypass");
        CheckTrainingSkip();
        Walk(right);
        TrainStep(right,false);
        Require(player.x==3,"Sprint not required");
        Walk(right,4);
        Require(lesson==3 && DockCount()==1,"Training cart failed");
        Walk(Vector2Int.down,2);
        Walk(right); Walk(Vector2Int.up);
        TrainingKey(KeyCode.E);
        Require(lesson==4 && battery==15,"Switch exercise failed");
        Walk(right,2); Walk(Vector2Int.up,3); Walk(right);
        TrainingClock(3);
        Require(lesson==5,"Charge exercise failed");
        Walk(right); Walk(Vector2Int.down,3);
        Walk(Vector2Int.left,2); Walk(Vector2Int.up);
        TrainingKey(KeyCode.E);
        Require(mode==Mode.Repair,"Training panel unavailable");
        ConnectLeads();
        Require(lesson==7,"Training repair failed");
        Walk(right); Walk(Vector2Int.up,2);
        TrainingClock(StationCircuit.BootSeconds);
        Require(lesson==8,"Startup exercise failed");
        Walk(Vector2Int.down); Walk(right,5);
        Require(player.x==15,"Active grid crossed");
        TrainingClock(2.1f); Walk(right,2);
        TrainingKey(KeyCode.Tab); TrainingKey(KeyCode.H);
        Walk(right,4);
        Require(mode==Mode.Shop && wallet.credits==100 && wallet.certified,"Graduation failed");
        Require(wallet.Graduate()==0 && !wallet.Buy(2),"Duplicate or overpriced purchase");
        Purchase(0);
        Require(wallet.credits==0 && wallet.Has(0) && !wallet.Buy(0),"Purchase failed");
        var copy=JsonUtility.FromJson<EnergyWallet>(JsonUtility.ToJson(wallet));
        Require(copy.Has(0) && copy.certified && copy.credits==0,"Profile round trip failed");
        Require(copy.Clear(2,true,true)==175 && copy.Clear(2,true,true)==0,"Duplicate clear reward");
        Debug.Log("TRAINING AND CREDITS VERIFIED");
    }

    // Presses the pause menu's Skip training button on a throwaway profile, then restarts the real lesson run.
    void CheckTrainingSkip()
    {
        var profile=wallet;
        wallet=new EnergyWallet();
        Show(Mode.Pause);
        var skip=GameObject.Find("Skip training")?.GetComponent<UnityEngine.UI.Button>();
        Require(skip!=null,"Skip training button missing");
        skip.onClick.Invoke();
        Require(mode==Mode.Shop && !training && wallet.certified && wallet.credits==100,"Training skip failed");
        wallet=profile;
        StartTraining();
        Require(training && lesson==0 && mode==Mode.Play && !wallet.certified,"Training restart after skip failed");
        Debug.Log("TRAINING SKIP VERIFIED");
    }

    IEnumerator VerifyFacility(string path,bool slice)
    {
        Directory.CreateDirectory(path);
        Application.runInBackground=true;
        yield return new WaitForSecondsRealtime(.4f);
        Require(mode==Mode.Menu && !training && menuRows.Count==3,"Uncertified campaign accessible");
        Require(GameObject.Find("Play (locked)")!=null && menuRows.TrueForAll(row=>row.name!="Play"),"Play must stay locked before training");
        yield return new WaitForSecondsRealtime(.3f);
        foreach(string title in new[]{"CIRCUIT","ESCAPE"})
        {
            var label=Array.Find(ui.GetComponentsInChildren<UnityEngine.UI.Text>(),t=>t.text==title);
            Require(label!=null && label.cachedTextGenerator.vertexCount>0,"Invisible title "+title);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-menu.png"));
        yield return new WaitForSecondsRealtime(.5f);
        OpenDirectory();
        yield return new WaitForSecondsRealtime(.7f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"training.png"));
        yield return new WaitForSecondsRealtime(.45f);
        Show(Mode.Pause);
        yield return new WaitForSecondsRealtime(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"training-pause.png"));
        yield return new WaitForSecondsRealtime(.45f);
        Show(Mode.Play);
        try
        {
            CheckGraduation();
            string sample=Path.Combine(path,"profile-"+Guid.NewGuid().ToString("N")+".json");
            var demo=new EnergyWallet { certified=true, unlocked=4, credits=275, upgrades=3 };
            Require(demo.Write(sample),"Profile creation failed");
            demo.credits=125;
            Require(demo.Write(sample),"Profile replacement failed");
            var saved=EnergyWallet.Read(sample);
            Require(saved.certified && saved.unlocked==4 && saved.credits==125 && saved.Has(1),"Profile persistence failed");
            File.Delete(sample);
            var fresh=EnergyWallet.Read(sample);
            Require(!fresh.certified && fresh.credits==0 && fresh.unlocked==0 && fresh.upgrades==0,"Reset failed");
            Debug.Log("SINGLE SAVE RESET VERIFIED");
        }
        catch(Exception error) { Debug.LogException(error); Application.Quit(1); yield break; }
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"shop.png"));
        yield return new WaitForSecondsRealtime(.45f);
        LeaveShop();
        Require(mode==Mode.Menu && !graduation && menuRows.Count==6 && menuRows[0].name=="Play","Graduation must return to the menu");
        Debug.Log("TRAINING RETURNS TO MENU VERIFIED");
        menuRows[0].onClick.Invoke();
        var introBoard=board;
        yield return new WaitForSecondsRealtime(1.4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"intro-plant.png"));
        yield return new WaitForSecondsRealtime(5.9f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"intro-robot.png"));
        yield return new WaitForSecondsRealtime(4.1f);
        // Frame hitches on a busy machine can delay the 11 s intro slightly; wait for the handoff itself.
        float handoffLimit=Time.realtimeSinceStartup+5;
        while(mode==Mode.Story && Time.realtimeSinceStartup<handoffLimit) yield return null;
        if(!(mode==Mode.Play && sector.Index==0 && board==introBoard && player==sector.Entry &&
            cameraView.orthographicSize==playSize))
        {
            Debug.LogError($"Intro handoff failed: mode={mode} story={storyTime:0.00}s sector={sector.Index} " +
                $"sameBoard={board==introBoard} entry={player==sector.Entry} size={cameraView.orthographicSize}/{playSize}");
            Application.Quit(1);
            yield break;
        }
        StartStory();
        FinishStory();
        Require(mode==Mode.Play && cameraView.transform.position==playCamera,"Intro skip failed");
        Debug.Log("INTRO HANDOFF VERIFIED");
        OpenProfile();
        Require(mode==Mode.Menu && menuRows.Count==6,"Returning menu missing");
        HighlightMenu(-1);
        Require(menuIndex==5,"Menu wrap failed");
        HighlightMenu(menuIndex+3);
        Require(menuRows[menuIndex].name=="Training","Keyboard training selection failed");
        yield return new WaitForSecondsRealtime(.3f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"return-menu.png"));
        yield return new WaitForSecondsRealtime(.4f);
        menuRows[menuIndex].onClick.Invoke();
        Require(training && lesson==0 && wallet.Has(0),"Replay lost progress");
        training=false;
        Debug.Log("PROFILE AND MENU VERIFIED");
        OpenDirectory();
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-directory.png"));
        yield return new WaitForSecondsRealtime(.45f);
        LoadSector(1,false);
        player=station.Pad;
        robot.transform.position=At(player)+Vector3.down*.27f;
        station.Collect(station.Locations[0]);
        loot[0].enabled=false;
        for(int i=0;i<4;i++) station.Connect(i,Array.IndexOf(station.Ports,i));
        RunClock(StationCircuit.BootSeconds);
        battery=35;
        yield return new WaitForSecondsRealtime(.65f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"charging.png"));
        yield return new WaitForSecondsRealtime(.45f);
        LoadSector(1,false);
        yield return new WaitForSecondsRealtime(.6f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-charger.png"));
        yield return new WaitForSecondsRealtime(.45f);
        WalkTo(station.Locations[0]);
        WalkTo(station.Console+Vector2Int.up);
        Show(Mode.Repair);
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-repair.png"));
        yield return new WaitForSecondsRealtime(.4f);
        for(int i=0;i<3;i++) { PickLead(i,true); DropLead(Array.IndexOf(station.Ports,i)); }
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"leads.png"));
        yield return new WaitForSecondsRealtime(.5f);
        LoadSector(0,false);
        yield return new WaitForSecondsRealtime(.6f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-intake.png"));
        yield return new WaitForSecondsRealtime(.5f);
        scan=true; DrawUi(); RefreshPower();
        yield return new WaitForSecondsRealtime(.35f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-schematic.png"));
        yield return new WaitForSecondsRealtime(.5f);
        var terminal=Array.Find(sector.Panels,p=>p.Gate=="return0");
        activePanel=terminal;
        continuity=true;
        VerifySwitch("source");
        Show(Mode.Diagnostics);
        yield return new WaitForSecondsRealtime(.4f);
        ScreenCapture.CaptureScreenshot(Path.Combine(path,"facility-diagnostics.png"));
        yield return new WaitForSecondsRealtime(.5f);
        try
        {
            CircuitNetworkChecks.Run();
            FacilitySectorChecks.Run();
            foreach(var name in AudioNames) Require(effects[name]!=null,"Missing audio cue "+name);
            foreach(var clip in areaAmbience) Require(clip!=null,"Missing sector ambience");
            Require(machineHum.clip!=null,"Missing machine ambience");
            EnterHub();
            Require(HubFloor(HubDoors[0]+Vector2Int.up),"First substation door has no access");
            for(int i=0;i<(slice ? 1 : FacilitySector.Count);i++)
            {
                SolveSector(i);
                Debug.Log("FACILITY SECTOR VERIFIED "+(i+1));
            }
            if(!slice)
            {
                LoadSector(1);
                remaining=.01f;
                RunClock(.1f);
                Require(mode==Mode.Failed && expired,"Sector deadline missed");
                Recover();
                Require(remaining==360 && !station.Ready,"Sector timeout reset failed");
                EnterHub(1);
                Require(HubFloor(new Vector2Int(7,4)),"Restored corridor shortcut missing");
                LoadSector(5,false);
                var cart=sector.Carts[0];
                Require(WalkTo(cart+Vector2Int.left),"Live floor test setup failed");
                for(int i=0;i<3;i++) Require(Step(Vector2Int.right),"Live floor cart failed");
                var hazard=sector.Hazards[1];
                Require(WalkTo(hazard+Vector2Int.left),"No path to live floor");
                Require(Step(Vector2Int.right) && mode==Mode.Failed,"Live floor should fail");
                LoadSector(5,false);
                Require(player==sector.Entry && carts.SetEquals(sector.Carts) && !power.Hazard,"Sector reset failed");
                CheckEvacuationCheckpoint();
                LoadSector(7,false);
                alarm=.4f;
                Show(Mode.Pause);
            }

            Debug.Log($"FACILITY VERIFIED {UnityEngine.Screen.width}x{UnityEngine.Screen.height}");
        }
        catch(Exception error)
        {

            Debug.LogException(error);
            Application.Quit(1);
            yield break;
        }
        yield return new WaitForSecondsRealtime(.55f);
        if(!slice)
        {
            if(alarm!=.4f) { Debug.LogError("Alarm changed while paused"); Application.Quit(1); yield break; }
            Show(Mode.Play);
            yield return new WaitForSecondsRealtime(.7f);
            if(mode!=Mode.Failed) { Debug.LogError("Evacuation timeout failed"); Application.Quit(1); yield break; }
            Debug.Log("FACILITY RECOVERY VERIFIED");
            Show(Mode.Won);
        }
        ScreenCapture.CaptureScreenshot(Path.Combine(path,slice ? "facility-hub.png" : "facility-victory.png"));
        yield return new WaitForSecondsRealtime(.5f);
        if(!slice)
        {
            LoadSector(3,false);
            pulseTime=0;
            if(!WalkTo(new Vector2Int(sector.Width-11,sector.Height/2)) || gridGlow.Count!=3)
            {
                Debug.LogError("Pulse grid glow missing");
                Application.Quit(1);
                yield break;
            }
            pulseTime=3.7f;
            UpdateServiceArt();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(path,"pulse-grid.png"));
            yield return new WaitForSecondsRealtime(.45f);
            lastClear=6; clearResult=new[]{true,false,true}; earned=150;
            EnterHub(6);
            yield return new WaitForSecondsRealtime(.6f);
            ScreenCapture.CaptureScreenshot(Path.Combine(path,"chapter-clear.png"));
            yield return new WaitForSecondsRealtime(.45f);
            OpenDirectory();
            yield return new WaitForSecondsRealtime(.4f);
            ScreenCapture.CaptureScreenshot(Path.Combine(path,"chapter-stars.png"));
            yield return new WaitForSecondsRealtime(.45f);
        }
        Application.Quit();
    }
}
