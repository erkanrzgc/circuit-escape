using UnityEngine;
using UnityEngine.UI;

public sealed partial class FacilityGame
{
    const float IntroLength=11f;
    float storyTime, playSize;
    Vector3 playCamera;
    Text storyLabel, storyTag, skipLabel;
    Image blackout;
    RectTransform topMatte,bottomMatte;
    SpriteRenderer beacon;

    void StartStory() => StartStory(false);

    void StartStory(bool replayIntro)
    {
        graduation=false;
        if(!replayIntro && unlocked>0 && unlocked<FacilitySector.Count)
        {
            LoadSector(unlocked,false);
            return;
        }
        LoadSector(0,false);
        playSize=cameraView.orthographicSize;
        float halfWidth=playSize*cameraView.aspect;
        playCamera=new Vector3(Mathf.Max(player.x,Mathf.Min(halfWidth-.5f,(sector.Width-1)*.5f)),
            -Mathf.Max(player.y+.27f,playSize-.5f),-10);
        beacon=LightAt(sector.Machine,6,Mint);
        storyTime=0;
        Show(Mode.Story);
        PlaySound("relay");
        RenderIntro();
    }

    void DrawStory()
    {
        blackout=ColorBox(ui,"Emergency lighting",0,0,0,0,Ink);
        Stretch(blackout.rectTransform);
        RectTransform Matte(float edge)
        {
            var bar=ColorBox(ui,"Letterbox",0,0,0,80,Ink).rectTransform;
            bar.anchorMin=new Vector2(0,edge);
            bar.anchorMax=new Vector2(1,edge);
            bar.pivot=new Vector2(.5f,edge);
            return bar;
        }
        topMatte=Matte(1);
        bottomMatte=Matte(0);
        storyTag=TextAt(topMatte,"",-120,0,935,48,18,Mint,TextAnchor.MiddleLeft);
        skipLabel=TextAt(topMatte,"Space   /   Skip",510,0,160,44,16,Dim);
        storyLabel=TextAt(bottomMatte,"",0,0,1150,54,26,White);
    }

    void StoryFrame()
    {
        float before=storyTime;
        storyTime+=Time.unscaledDeltaTime;
        if(storyTime>=IntroLength || Input.GetKeyDown(KeyCode.Space))
        {
            FinishStory();
            return;
        }
        if(before<2.6f && storyTime>=2.6f) PlaySound("breaker");
        if(before<3.05f && storyTime>=3.05f) PlaySound("alarm");
        if(before<6.2f && storyTime>=6.2f) PlaySound("activate");
        if(before<8.5f && storyTime>=8.5f) PlaySound("relay");
        RenderIntro();
    }

    void RenderIntro()
    {
        float t=storyTime;
        float Ease(float a,float b)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));
        float travel=Ease(3.1f,7.1f), reveal=Ease(7.9f,IntroLength);
        Vector3 plant=At(sector.Machine)+new Vector3(-1.4f-.37f*t,0,-10);
        Vector3 close=At(player)+new Vector3(.78f,.18f,-10);
        cameraView.transform.position=Vector3.Lerp(Vector3.Lerp(plant,close,travel),playCamera,reveal);
        cameraView.orthographicSize=Mathf.Lerp(2.1f+1.4f*Mathf.Sin(travel*Mathf.PI),playSize,reveal);
        float edge=Mathf.Min(cameraView.orthographicSize*cameraView.aspect-.5f,(sector.Width-1)*.5f);
        var pos=cameraView.transform.position;
        pos.x=Mathf.Clamp(pos.x,edge,sector.Width-1-edge);
        cameraView.transform.position=pos;
        bool outage=t>=2.6f;
        float pulse=.5f+.5f*Mathf.Sin(t*5);
        beacon.color=outage ? new Color(1,.16f,.04f,.28f+.26f*pulse) : new Color(.18f,1,.82f,.42f);
        machine.sprite=FacilityArt.Get(outage ? "machine" : "machine-on",sector.Theme);
        if(!outage)
            foreach(var path in stripes) path.startColor=path.endColor=Mint;
        else if(t<3.1f) RefreshPower(false);
        robot.Pose(facing,t>=6.2f && t<7 ? (t-6.2f)*1.25f : -1,false,t>=6.2f && t<7);
        robot.Renderer.color=Color.Lerp(new Color(.2f,.25f,.27f),wallet.Has(5) ? Amber : Color.white,Ease(6.2f,6.9f));
        float darkness=outage ? Mathf.Lerp(.96f,.49f+.1f*pulse,Ease(2.65f,3.6f))*(1-Ease(5.7f,8.5f)) : 1-Ease(0,.7f);
        blackout.color=new Color(.006f,.022f,.04f,darkness);
        storyTag.text=t<2.6f ? "02:17   /   NIGHT SHIFT" : t<6.2f ? "EMERGENCY POWER" :
            t<8.5f ? "MAINTENANCE UNIT   /   C-07" : "CHAPTER 01   /   INTAKE AND DIAGNOSTICS";
        storyTag.color=outage && t<6.2f ? Amber : Mint;
        storyLabel.text=t<2.6f ? "The last crew had already gone home." :
            t<6.2f ? "Then the grid failed. Every exit sealed." :
            t<8.5f ? "One maintenance robot woke up." : "C-07, restore power and find a way out.";
        float fade=1-Ease(9.8f,10.65f);
        storyTag.canvasRenderer.SetAlpha(fade);
        storyLabel.canvasRenderer.SetAlpha(fade);
        skipLabel.canvasRenderer.SetAlpha(fade);
        topMatte.anchoredPosition=Vector2.up*80*Ease(10,IntroLength);
        bottomMatte.anchoredPosition=-topMatte.anchoredPosition;
    }

    void FinishStory()
    {
        cameraView.orthographicSize=playSize;
        cameraView.transform.position=playCamera;
        Destroy(beacon.gameObject);
        robot.Pose(facing,-1,false);
        robot.Renderer.color=wallet.Has(5) ? Amber : Color.white;
        RefreshPower(false);
        Show(Mode.Play);
    }
}
