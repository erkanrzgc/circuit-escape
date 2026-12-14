using UnityEngine;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    string MissingParts()
    {
        string missing="";
        for(int i=0;i<3;i++)
            if(station.Needed(i)) missing+=(missing=="" ? "" : " + ")+StationCircuit.Parts[i];
        return missing;
    }

    string ServicePrompt(bool near)
    {
        if(flashTime>0) return flash;
        if(hintTime>0)
        {
            if(station!=null && !charged)
                return !station.Complete ? "Follow the gold markers on Tab. Walk over each part." :
                    station.Startup<0 ? "Use E at the striped panel. Match each lead to its letter." :
                    "Stand on the lightning pad to save your progress.";
            if(ExitReady && !power.Hazard) return "Follow the powered line to the exit on the right.";
            if(DockCount()<sector.Sockets.Length) return "Push each amber cart three tiles right onto its socket.";
            foreach(var panel in sector.Panels)
            {
                if(panel.Gate=="source") continue;
                bool desired=panel.Gate!="hazard" && panel.Gate!="damaged";
                if(power.Active(panel.Gate)==desired) continue;
                if(panel.Service && power.SourceEnabled) return "Switch off the main isolator beside the entrance first.";
                return (desired ? "Activate " : "Switch off ")+panel.Name+"   /   [E] at the panel";
            }
            return !power.SourceEnabled ? "Restore the main isolator near the entrance." : TrainingHint();
        }
        if(near) return "[E]   "+activePanel.Name;
        if(station==null) return TrainingHint();
        if(OnTrap(player)) return "Move off the pulse grid!";
        if(sector.Index>=3 && Mathf.Abs(player.x-sector.Width+9)<=2 && Mathf.Abs(player.y-sector.Height/2)<=1)
            return PulseLive ? "Live grid   /   Wait" : pulseTime>=2.4f ? "Grid arming   /   Wait" : "Grid safe   /   Cross now";
        if(!station.Complete) return "Find   "+MissingParts()+"     [Tab] Map";
        if(station.Startup<0) return NearStation ? "[E]   Repair charger" : "Repair the striped panel     [Tab] Map";
        if(!station.Ready) return "Charger starting   "+Mathf.CeilToInt(station.Startup)+"s";
        if(!charged) return "Stand on the lightning pad to unlock the exit circuit";
        if(player==station.Pad && battery<100) return "Charging";
        if(battery<20) return "Low battery   /   Return to the lightning pad";
        if(power.Hazard) return "Live floor   /   Isolate the hazard";
        if(ExitReady) return "Exit open";
        return NextStep();
    }

    static readonly Color[] Jackets={
        new Color32(255,141,46,255),new Color32(46,213,243,255),
        new Color32(198,135,255,255),new Color32(142,230,86,255)
    };
    readonly PatchLead[] leads=new PatchLead[4];
    readonly RectTransform[] plugs=new RectTransform[4];
    readonly Image[] outlets=new Image[4];
    RectTransform patch;
    Text instruction;
    int held=-1, targetPort;
    bool dragging;
    float mismatch;
    static float Row(int i)=>99-i*68;
    static Vector2 Jack(int i)=>new Vector2(245,Row(i));

    void DrawRepair(Transform card)
    {
        patch=(RectTransform)card;
        held=-1; dragging=false; mismatch=0;
        cursor=0;
        while(cursor<3 && station.Connected(cursor)) cursor++;
        TextAt(card,"Charger wiring",-135,203,455,54,32,White,TextAnchor.MiddleLeft);
        int count=0;
        for(int i=0;i<4;i++) if(station.Connected(i)) count++;
        TextAt(card,$"{count} / 4   linked",263,202,196,36,18,Mint,TextAnchor.MiddleRight);
        ColorBox(card,"Bay",0,0,744,304,new Color32(3,12,20,255));
        for(int x=-210;x<=210;x+=20)
        for(int y=-120;y<=120;y+=20)
            if(x%60==0 && y%60==0) ColorBox(card,"Mount",x,y,3,3,new Color32(30,53,64,255));
        for(int i=0;i<4;i++)
        {
            int code=station.Ports[i];
            float y=Row(i);
            foreach(int side in new[]{-1,1})
            {
                var rail=ColorBox(card,"Connector",side*313,y,103,52,new Color32(28,48,61,255));
                var tint=Jackets[side<0 ? i : code];
                ColorBox(rail.transform,"Band",side*46,0,5,42,tint);
                TextAt(rail.transform,((char)('A'+(side<0 ? i : code))).ToString(),side*9,0,45,38,25,tint);
                ColorBox(rail.transform,"Seat",-side*40,0,32,32,Ink);
                for(int j=0;j<3;j++) ColorBox(rail.transform,"Collar",-side*(34+j*7),0,3,24,Dim);
            }
            outlets[i]=ColorBox(card,"Socket",251,y,35,30,Jackets[code]);
            ColorBox(card,"Contact",248,y,27,20,Ink);
            ColorBox(card,"Pin",252,y,12,7,Jackets[code]);
            if(station.Connected(code)) ColorBox(card,"Linked",378,y,5,24,Mint);
        }
        for(int i=0;i<4;i++)
        {
            var lead=Box(card,"Lead",0,0,744,304).gameObject.AddComponent<PatchLead>();
            lead.color=Jackets[i]; lead.raycastTarget=false;
            leads[i]=lead;
            var plug=plugs[i]=Box(card,"Plug",0,0,44,28);
            ColorBox(plug,"Tip",14,0,24,9,new Color32(230,185,109,255));
            ColorBox(plug,"Grip",-4,0,34,24,new Color32(6,13,20,255));
            ColorBox(plug,"Sleeve",3,0,13,20,Jackets[i]);
            for(int j=0;j<3;j++) ColorBox(plug,"Rib",-17+j*5,0,2,18,Dim);
        }
        instruction=TextAt(card,"",0,-177,780,34,17,White);
        ButtonAt(card,"Back   [Esc]",0,-220,175,()=>Show(Mode.Play));
        UpdateLeads(Vector2.zero);
    }

    void UpdateLeads(Vector2 mouse)
    {
        for(int i=0;i<4;i++)
        {
            bool active=i==held;
            var tip=station.Connected(i) ? Jack(System.Array.IndexOf(station.Ports,i)) :
                active ? dragging ? mouse : Jack(targetPort)-Vector2.right*36 :
                new Vector2(cursor==i && held<0 ? -118 : -156,Row(i));
            plugs[i].anchoredPosition=tip;
            leads[i].SetEnds(new Vector2(-267,Row(i)),tip-Vector2.right*14);
            bool focus=held>=0 && targetPort==i;
            outlets[i].color=focus ? White : Jackets[station.Ports[i]];
            outlets[i].rectTransform.localScale=Vector3.one*(focus ? 1.25f : 1);
        }
        instruction.color=mismatch>0 ? Amber : White;
        instruction.text=mismatch>0 ? "Wrong socket. Match the letter and colour." :
            hintTime>0 ? $"Connect {(char)('A'+cursor)} to socket {System.Array.IndexOf(station.Ports,cursor)+1} from the top." :
            held<0 ? "Drag to the same letter   /   W, S or arrows to select   /   E to pick up" :
            dragging ? "Release over the matching socket" : "W, S or arrows to choose a socket   /   E to connect";
    }

    void PickLead(int i,bool withMouse)
    {
        if(station.Connected(i)) return;
        held=cursor=i; dragging=withMouse; targetPort=i;
        leads[i].transform.SetAsLastSibling();
        plugs[i].SetAsLastSibling();
    }

    void DropLead(int socket)
    {
        int wire=held;
        held=-1; dragging=false;
        if(socket<0 || wire<0) return;
        if(!station.Connect(wire,socket))
        {
            mismatch=1.3f; PlaySound("breaker"); return;
        }
        hintTime=0;
        if(station.Startup<0) { PlaySound("relay"); DrawUi(); return; }
        PlaySound("activate");
        consoleView.sprite=FacilityArt.Get("repair-on",sector.Theme);
        flashTime=0;
        if(training) NextLesson();
        else Credit(wallet.Award(ref wallet.repairs,sector.Index,25));
        Show(Mode.Play);
    }

    void RepairInput()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) { Show(Mode.Play); return; }
        mismatch-=Time.unscaledDeltaTime;
        if(training) hintTime-=Time.unscaledDeltaTime;
        if(Input.GetKeyDown(KeyCode.H) && hints>0 && hintTime<=0)
        {
            if(!training) hints--;
            hintTime=5;
        }
        RepairControls(Input.mousePosition,Input.GetMouseButtonDown(0),Input.GetMouseButton(0),
            Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.UpArrow) ? -1 :
            Input.GetKeyDown(KeyCode.S)||Input.GetKeyDown(KeyCode.DownArrow) ? 1 : 0,
            Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return));
    }

    void RepairControls(Vector2 screen,bool pressed,bool down,int step,bool select)
    {
        if(!RectTransformUtility.ScreenPointToLocalPointInRectangle(patch,screen,null,out var mouse)) return;
        if(pressed)
            for(int i=0;i<4;i++)
                if(mouse.x>=-355 && mouse.x<=-85 && Mathf.Abs(mouse.y-Row(i))<30) PickLead(i,true);
        if(dragging)
        {
            targetPort=-1;
            for(int i=0;i<4;i++)
                if(mouse.x>=202 && mouse.x<=371 && Mathf.Abs(mouse.y-Row(i))<=32) targetPort=i;
            if(!down) DropLead(targetPort);
            mouse.x=Mathf.Clamp(mouse.x,-215,246); mouse.y=Mathf.Clamp(mouse.y,-140,140);
        }
        else
        {
            if(step!=0)
            {
                if(held>=0) targetPort=(targetPort+step+4)%4;
                else do { cursor=(cursor+step+4)%4; } while(station.Connected(cursor));
            }
            if(select)
            {
                if(held<0) PickLead(cursor,false);
                else DropLead(targetPort);
            }
        }
        if(mode==Mode.Repair) UpdateLeads(mouse);
    }
}
