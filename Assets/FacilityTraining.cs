using UnityEngine;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    bool training, graduation;
    int lesson;
    float storyTime;
    Text taskLabel, storyLabel;
    RectTransform guide;
    SpriteRenderer practiceGrid;
    static readonly string[] Lessons={
        "Move to the marker   /   WASD or arrow keys",
        "Sprint   /   Hold Shift + D or Shift + Right Arrow",
        "Stand left of the battery and push it right onto the socket",
        "Walk around the battery to the switch, then press E",
        "Battery low! Stand on the lightning pad to recharge",
        "Charger offline. Walk over the spare cable",
        "Press E beside the striped panel. Rotate tiles to link IN and OUT",
        "Wait for startup, then stand on the lightning pad",
        "Cross the grid when it goes dark. Red means stop",
        "Press Tab to open the circuit map",
        "Press H for a hint",
        "Hint: follow the marker to the open exit"
    };

    Vector2Int Goal()
    {
        switch(lesson)
        {
            case 0:return new Vector2Int(3,8);
            case 1:return new Vector2Int(5,8);
            case 2:return sector.Sockets[0];
            case 3:return sector.Panels[0].Cell;
            case 4: case 7:return station.Pad;
            case 5:return station.Locations[0];
            case 6:return station.Console;
            case 8:return new Vector2Int(17,8);
            default:return sector.Exit;
        }
    }

    void StartTraining()
    {
        training=true; graduation=walkingHub=false;
        sector=FacilitySector.Training();
        player=sector.Entry; facing=Vector2Int.right;
        carts.Clear(); carts.Add(sector.Carts[0]);
        power=new FacilityPower(sector);
        power.Operate(sector.Panels[0]);
        power.Update(carts);
        StartRun();
        station.Locations[0]=new Vector2Int(12,6);
        motion=workPose=0; movingCart=null; alarm=-1;
        scan=false; lesson=0;
        CreateBoard();
        loot[0].enabled=false;
        practiceGrid=Tile("hazard",new Vector2Int(16,8),1);
        Show(Mode.Play);
    }

    void NextLesson()
    {
        lesson++;
        PlaySound("activate");
        if(lesson==4)
        {
            battery=15;
            padView.sprite=FacilityArt.Get("charger-on",sector.Theme);
        }
        if(lesson==5)
        {
            loot[0].enabled=true;
            padView.sprite=FacilityArt.Get("charger",sector.Theme);
            PlaySound("breaker");
        }
        if(lesson==8) pulseTime=3.6f;


        if(lesson==11) { scan=false; RefreshPower(false); PlaySound("door"); }
        DrawUi();
    }

    void TrainingHud()
    {
        status=FloatingLabel(-470,308,277,17,Mint);
        status.text=$"C-07     /     TRAINING    {lesson+1:00}  of  12";
        taskLabel=FloatingLabel(0,-301,750,19,White);
        guide=Box(ui,"Target",0,0,36,30);
        for(int i=0;i<2;i++)
        {
            var arm=ColorBox(guide,"Arrow",i==0 ? -7 : 7,0,23,8,Amber);
            arm.rectTransform.localRotation=Quaternion.Euler(0,0,i==0 ? -40 : 40);
            arm.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
        }
        DrawEnergy();
        if(scan) DrawSchematic();
        Guide();
    }

    void Guide()
    {
        taskLabel.text=lesson==7 && !station.Ready ? $"Charger starting   {Mathf.CeilToInt(station.Startup)}s" :
            lesson==2 && player.x==6 ? "Keep pushing   /   D or Right Arrow" :
            lesson==8 && PulseLive ? "Red grid   /   Wait for the lights to go dark" : Lessons[lesson];
        guide.gameObject.SetActive(!scan && lesson!=10);
        var p=cameraView.WorldToViewportPoint(At(Goal()));
        var size=((RectTransform)ui).rect.size;
        guide.anchoredPosition=new Vector2(Mathf.Clamp((p.x-.5f)*size.x,40-size.x/2,size.x/2-40),
            (p.y-.5f)*size.y+62+6*Mathf.Sin(Time.unscaledTime*5));
    }

    void TrainingClock(float dt)
    {
        if(mode!=Mode.Play) return;
        pulseTime=Mathf.Repeat(pulseTime+dt,5.5f);
        practiceGrid.sprite=FacilityArt.Get(PulseLive ? "hazard-on" : "hazard",sector.Theme);
        if(station.Advance(dt)) { padView.sprite=FacilityArt.Get("charger-on",sector.Theme); PlaySound("relay"); }
        if(lesson==4 && player==station.Pad)
        {
            battery=Mathf.Min(100,battery+dt*40);
            if(battery>=100) NextLesson();
        }
        if(lesson==7 && station.Ready && player==station.Pad) NextLesson();
        if(lesson==8 && player.x==16 && PulseLive)
        {
            player=new Vector2Int(15,8);
            robot.transform.position=At(player)+Vector3.down*.27f;
            motion=0; PlaySound("breaker");
        }
        padHalo.color=lesson==4 || station.Ready ? new Color(.1f,1,.8f,.4f) : new Color(1,.55f,.1f,.22f);
        AnimateCharge(dt);
        Guide(); UpdateEnergy();
    }

    void TrainingKey(KeyCode key)
    {
        if(lesson==3 && key==KeyCode.E && FindPanel())
        {
            power.Operate(activePanel); RefreshPower(); NextLesson();
        }
        else if(lesson==6 && key==KeyCode.E && NearStation) Show(Mode.Repair);
        else if(lesson==9 && key==KeyCode.Tab) { scan=true; NextLesson(); }
        else if(lesson==10 && key==KeyCode.H) NextLesson();
    }

    void TrainStep(Vector2Int dir,bool sprint)
    {
        Vector2Int next=player+dir;
        if(!sector.Walkable(next) || next==station.Console || next==sector.Panels[0].Cell) return;
        if(lesson==2 && dir!=Vector2Int.right) return;
        if(lesson<2 && (next.y!=8 || next.x<2 || next.x>5 || lesson==1 && !sprint && dir.x>0)) return;
        if(lesson<8 && next.x>=16 || lesson==8 && next.x==16 && PulseLive || lesson<11 && next==sector.Exit) return;
        movingCart=null;
        if(carts.Contains(next))
        {
            if(lesson!=2 || dir!=Vector2Int.right) return;
            movingCart=cartViews[next]; cartViews.Remove(next);
            carts.Remove(next); carts.Add(next+dir); cartViews[next+dir]=movingCart;
            cartFrom=At(next); cartTo=At(next+dir);
            power.Update(carts); RefreshPower();
        }
        BeginStep(next,movingCart!=null);
        if(lesson==0 && player==Goal() || lesson==1 && sprint && player==Goal() ||
            lesson==2 && DockCount()==1 || lesson==8 && player.x>16) NextLesson();
        else if(lesson==5 && station.Collect(player)>=0) { loot[0].enabled=false; NextLesson(); }
        else if(lesson==11 && player==sector.Exit)
        {
            training=false;
            graduation=!wallet.certified;
            earned=wallet.Graduate();
            SaveWallet();
            PlaySound("clear");
            Show(Mode.Shop);
        }
    }

    void StartStory()
    {
        graduation=false;
        storyTime=0;
        Show(Mode.Story);
        PlaySound("breaker");
    }

    void StoryFrame()
    {
        float previous=storyTime;
        storyTime+=Time.unscaledDeltaTime;
        if(previous<2 && storyTime>=2) PlaySound("alarm");
        storyLabel.text=storyTime<2 ? "C-07   /   Calibration complete" :
            storyTime<5 ? "Blackout detected. All eight sectors are offline." :
            "Restore the circuits. Find your way out.";
        storyLabel.color=storyTime<2 ? Mint : storyTime<5 ? Amber : White;
        storyLabel.canvasRenderer.SetAlpha(Mathf.Clamp01((storyTime<2 ? storyTime : storyTime<5 ? storyTime-2 : storyTime-5)*3));
        if(storyTime>=8 || Input.GetKeyDown(KeyCode.Space)) LoadSector(unlocked==8 ? 0 : unlocked,false);
    }
}
