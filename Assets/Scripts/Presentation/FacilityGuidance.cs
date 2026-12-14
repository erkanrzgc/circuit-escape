using UnityEngine;
using UnityEngine.UI;

// Chapter guidance: the intro card, the always-on next step and the gold target marker.
public sealed partial class FacilityGame
{
    const float IntroSeconds=5, GuideMargin=105;
    float introTime;
    CanvasGroup introCard;

    void DrawChapterIntro()
    {
        var plate=ColorBox(ui,"Chapter intro",0,176,660,124,new Color32(4,15,24,236));
        ColorBox(plate.transform,"Signal edge",0,60,54,4,Mint);
        int index=sector.Index;
        TextAt(plate.transform,$"CHAPTER  {index+1:00}",0,36,600,24,15,Mint);
        TextAt(plate.transform,FacilitySector.Names[index],0,5,600,40,30,White);
        TextAt(plate.transform,FacilitySector.Briefs[index],0,-34,620,26,17,new Color32(190,214,222,255));
        introCard=plate.gameObject.AddComponent<CanvasGroup>();
        introCard.blocksRaycasts=false;
        UpdateChapterIntro();
    }

    // After charging, the bottom prompt keeps naming the goal; the exact panel order stays behind [H].
    string NextStep()
    {
        string help=hints>0 ? "     [H] Hint" : "     [Tab] Map";
        if(DockCount()<sector.Sockets.Length) return "Push the amber cart onto its marked socket"+help;
        return FacilitySector.Briefs[sector.Index]+help;
    }

    // The bobbing gold chevron from the Training Facility, shared with the chapters.
    RectTransform CreateGuide()
    {
        var marker=Box(ui,"Target",0,0,36,30);
        for(int i=0;i<2;i++)
        {
            var arm=ColorBox(marker,"Arrow",i==0 ? -7 : 7,0,23,8,Amber);
            arm.rectTransform.localRotation=Quaternion.Euler(0,0,i==0 ? -40 : 40);
            arm.gameObject.AddComponent<Shadow>().effectDistance=new Vector2(1,-2);
        }
        return marker;
    }

    void PlaceGuide(Vector2Int cell)
    {
        var p=cameraView.WorldToViewportPoint(At(cell));
        var size=((RectTransform)ui).rect.size;
        // Stay between the top HUD row and the bottom prompt; an off-screen target above flips the chevron up.
        float y=(p.y-.5f)*size.y+62, top=size.y/2-GuideMargin;
        guide.localRotation=Quaternion.Euler(0,0,y>top ? 180 : 0);
        guide.anchoredPosition=new Vector2(Mathf.Clamp((p.x-.5f)*size.x,40-size.x/2,size.x/2-40),
            Mathf.Clamp(y,GuideMargin-size.y/2,top)+6*Mathf.Sin(Time.unscaledTime*5));
    }

    void UpdateChapterGuide()
    {
        if(guide==null) return;
        var goal=ChapterGoal();
        bool show=!scan && goal.HasValue && goal.Value!=player;
        guide.gameObject.SetActive(show);
        if(show) PlaceGuide(goal.Value);
    }

    // Points at the next station step, the exit once it opens, and during a hint at the cart socket or panel to use.
    Vector2Int? ChapterGoal()
    {
        if(station==null) return ExitReady ? sector.Exit : (Vector2Int?)null;
        if(charged && battery<20) return station.Pad;
        if(!station.Complete) return NearestPart();
        if(station.Startup<0) return station.Console;
        if(!station.Ready) return null;
        if(!charged) return station.Pad;
        if(hintTime>0 && !ExitReady) return HintTarget();
        if(ExitReady && !power.Hazard) return sector.Exit;
        return null;
    }

    Vector2Int? NearestPart()
    {
        Vector2Int? best=null; int distance=int.MaxValue;
        for(int i=0;i<3;i++)
        {
            if(!station.Needed(i)) continue;
            var cell=station.Locations[i];
            int d=Mathf.Abs(cell.x-player.x)+Mathf.Abs(cell.y-player.y);
            if(d<distance) { distance=d; best=cell; }
        }
        return best;
    }

    // Mirrors the hint text in ServicePrompt so the marker and the words name the same target.
    Vector2Int? HintTarget()
    {
        foreach(var socket in sector.Sockets) if(!carts.Contains(socket)) return socket;
        Vector2Int? source=null;
        foreach(var panel in sector.Panels) if(panel.Gate=="source") source=panel.Cell;
        foreach(var panel in sector.Panels)
        {
            if(panel.Gate=="source") continue;
            bool desired=panel.Gate!="hazard" && panel.Gate!="damaged";
            if(power.Active(panel.Gate)==desired) continue;
            return panel.Service && power.SourceEnabled ? source : panel.Cell;
        }
        return !power.SourceEnabled ? source : null;
    }

    void UpdateChapterIntro()
    {
        if(introCard==null) return;
        introCard.alpha=Mathf.Clamp01(introTime);
        introCard.gameObject.SetActive(introTime>0 && !scan);
    }
}
