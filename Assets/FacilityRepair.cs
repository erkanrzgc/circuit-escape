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
                    station.Startup<0 ? "Use E at the striped panel. Join IN to OUT." :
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
        return "";
    }

    void RepairInput()
    {
        if(Input.GetKeyDown(KeyCode.Escape)) { Show(Mode.Play); return; }
        if(Input.GetKeyDown(KeyCode.H) && hints>0 && hintTime<=0)
        {
            hints--; hintTime=7; DrawUi(); return;
        }
        int x=cursor%3,y=cursor/3;
        if(Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.A)) x--;
        if(Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.D)) x++;
        if(Input.GetKeyDown(KeyCode.UpArrow)||Input.GetKeyDown(KeyCode.W)) y--;
        if(Input.GetKeyDown(KeyCode.DownArrow)||Input.GetKeyDown(KeyCode.S)) y++;
        int next=Mathf.Clamp(x,0,2)+3*Mathf.Clamp(y,0,2);
        if(cursor!=next) { cursor=next; DrawUi(); }
        if(Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space)) TurnTrace(cursor);
    }

    void TurnTrace(int i)
    {
        if(mode!=Mode.Repair) return;
        cursor=i;
        if(station.Turn(i))
        {
            PlaySound("activate");
            consoleView.sprite=FacilityArt.Get("repair-on",sector.Theme);
            flashTime=hintTime=0;
            if(training) NextLesson();
            else Credit(wallet.Award(ref wallet.repairs,sector.Index,25));
            Show(Mode.Play);
        }
        else { PlaySound("relay"); DrawUi(); }
    }

    void DrawRepair(Transform card)
    {
        TextAt(card,"Charger circuit",0,207,720,50,32,White);
        TextAt(card,"IN",-202,0,70,40,21,Mint);
        TextAt(card,"OUT",207,0,80,40,21,Amber);
        ColorBox(card,"Source",-153,0,28,8,Mint);
        ColorBox(card,"Load",153,0,28,8,Amber);
        for(int i=0;i<9;i++)
        {
            int cell=i;
            int x=(i%3-1)*94,y=(1-i/3)*94;
            Color copper=(station.Lit&(1<<i))!=0 ? Mint : new Color32(216,135,67,255);
            if(cursor==i) ColorBox(card,"Focus",x,y,94,94,White);
            var tile=ColorBox(card,"Circuit tile",x,y,90,90,new Color32(11,57,54,255));
            tile.raycastTarget=true;
            var button=tile.gameObject.AddComponent<Button>();
            button.targetGraphic=tile;
            button.navigation=new Navigation {mode=Navigation.Mode.None};
            button.onClick.AddListener(()=>TurnTrace(cell));
            for(int d=0;d<4;d++)
            {
                int dx=d==1 ? 1 : d==3 ? -1 : 0;
                int dy=d==0 ? 1 : d==2 ? -1 : 0;
                ColorBox(tile.transform,"Via",dx*36+dy*36,dy*36-dx*36,4,4,Dim);
                if((station.Traces[i]&(1<<d))==0) continue;
                ColorBox(tile.transform,"Copper",dx*23,dy*23,dx!=0 ? 46 : 9,dy!=0 ? 46 : 9,copper);
            }
            ColorBox(tile.transform,"Solder",0,0,17,17,copper);
            ColorBox(tile.transform,"Pin",0,0,7,7,Ink);
        }
        TextAt(card,hintTime>0 ? "Start at IN. The powered path glows turquoise." :
            "Click to rotate   /   WASD or arrows + E   /   H hint",0,-169,730,32,17,White);
        ButtonAt(card,"Back   [Esc]",0,-214,180,()=>Show(Mode.Play));
    }
}
