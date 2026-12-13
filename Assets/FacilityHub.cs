using UnityEngine;

public sealed partial class FacilityGame
{
    static readonly Vector2Int[] HubDoors={
        new Vector2Int(5,3),new Vector2Int(11,3),new Vector2Int(17,3),new Vector2Int(23,3),
        new Vector2Int(5,12),new Vector2Int(11,12),new Vector2Int(17,12),new Vector2Int(23,12)
    };
    bool walkingHub;

    bool HubFloor(Vector2Int p) =>
        p.x>0 && p.x<28 && p.y>0 && p.y<15 &&
        (p.y>=5 && p.y<=10 || (p.x+1)%6<=2 && p.x>=5 && p.x<=25 ||
            p.y==4 && unlocked>=2 && p.x>=5 && p.x<=HubDoors[Mathf.Min(unlocked-1,3)].x ||
            p.y==11 && unlocked>=6 && p.x>=5 && p.x<=HubDoors[Mathf.Min(unlocked-1,7)].x);

    void EnterHub(int fromSector=-1)
    {
        if(!wallet.certified) { StartTraining(); return; }
        walkingHub=true;
        if(fromSector<0) lastClear=-1;
        cartViews.Clear();
        if(board!=null) { board.gameObject.SetActive(false); Destroy(board.gameObject); }
        board=new GameObject("Central substation").transform;
        sector=FacilitySector.Create(0);
        walls.Clear();
        for(int y=0;y<16;y++)
        for(int x=0;x<29;x++)
        {
            var cell=new Vector2Int(x,y);
            if(HubFloor(cell)) Tile((x+y)%2==0 ? "floor0" : "floor1",cell,-10);
            else walls[cell]=Tile("wall",cell,y*3+4);
        }
        for(int i=0;i<HubDoors.Length;i++) Tile(i<=unlocked ? "door-on" : "door",HubDoors[i],HubDoors[i].y*3+2);
        Tile("hub",new Vector2Int(14,8),25);
        player=fromSector<0 ? new Vector2Int(3,8) : HubDoors[fromSector]+(fromSector<4 ? Vector2Int.up : Vector2Int.down);
        robot=FacilityRobot.Create(board);
        robot.transform.position=At(player)+Vector3.down*.27f;
        facing=Vector2Int.down; motion=0; movingCart=null;
        cameraView.transform.position=At(player)+Vector3.back*10;
        Show(Mode.Hub);
    }

    int HubGate()
    {
        for(int i=0;i<HubDoors.Length;i++)
            if(Mathf.Abs(player.x-HubDoors[i].x)+Mathf.Abs(player.y-HubDoors[i].y)<=1) return i;
        return -1;
    }

    void HubStep(Vector2Int direction)
    {
        var next=player+direction;
        if(!HubFloor(next) || next==new Vector2Int(14,8)) return;
        foreach(var doorCell in HubDoors) if(next==doorCell) return;
        facing=direction;
        BeginStep(next,false);
        UpdateHubLabel();
    }

    void UpdateHubLabel()
    {
        if(status==null) return;
        int gate=HubGate();
        status.transform.parent.gameObject.SetActive(gate>=0);
        status.text=gate<0 ? "" :
            $"Chapter {gate+1:00}  {FacilitySector.Names[gate]}   /   {(gate<=unlocked ? "E  ENTER" : "SEALED")}";
    }
}
