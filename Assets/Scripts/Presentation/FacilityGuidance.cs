using UnityEngine;
using UnityEngine.UI;

// Chapter guidance: the intro card, the always-on next step and the gold target marker.
public sealed partial class FacilityGame
{
    const float IntroSeconds=5;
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

    void UpdateChapterIntro()
    {
        if(introCard==null) return;
        introCard.alpha=Mathf.Clamp01(introTime);
        introCard.gameObject.SetActive(introTime>0 && !scan);
    }
}
