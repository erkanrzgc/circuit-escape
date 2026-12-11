using UnityEngine;

public sealed class StationCircuit
{
    public const float BootSeconds=6;
    public static readonly int[] Limits={0,360,300,300,240,240,210,180};
    public static readonly string[] Parts={"Cable","Fuse","Board"};
    static readonly int[] Kits={0,1,2,4,3,5,6,7};
    public readonly int Required;
    public int Inventory { get; private set; }
    public readonly Vector2Int[] Locations;
    public readonly Vector2Int Pad;
    public readonly Vector2Int Console;
    public readonly int[] Traces=new int[9];
    public int Lit {get; private set;}
    public float Startup {get; private set;}=-1;
    public bool Ready => Startup==0;
    public bool Complete => Required==Inventory;
    public bool Needed(int i) => ((Required & ~Inventory) & (1<<i))!=0;

    public StationCircuit(FacilitySector room)
    {
        int mid=room.Height/2, n=room.Index;
        Required=Kits[n];
        Locations=new[]{new Vector2Int(5,mid+1),new Vector2Int(6,room.Height-3),new Vector2Int(8,2)};
        Console=new Vector2Int(9,mid-1);
        Pad=new Vector2Int(11,mid+1);
        // N E S W are bits 0..3. Each board has a path from west to east.
        int[][] layouts={
            new[]{6,10,12,9,5,3,3,10,9},
            new[]{6,12,5,9,3,10,10,6,9},
            new[]{3,10,12,12,6,10,3,9,5},
            new[]{6,10,12,9,6,11,3,9,5}
        };
        var pattern=layouts[(n-1+4)%4];
        for(int i=0;i<9;i++)
        {
            Traces[i]=pattern[i];
            for(int j=0;j<(i*7+n+i/3)%4;j++) Rotate(i);
        }
        Trace();
        while((Traces[3]&8)!=0) Rotate(3);
        Trace();
    }

    public int Collect(Vector2Int p)
    {
        for(int i=0;i<3;i++)
            if(Needed(i) && Locations[i]==p) { Inventory|=1<<i; return i; }
        return -1;
    }

    void Rotate(int i) => Traces[i]=((Traces[i]<<1)&15)|(Traces[i]>>3);

    void Trace()
    {
        Lit=(Traces[3]&8)!=0 ? 8 : 0;
        int previous;
        do
        {
            previous=Lit;
            for(int i=0;i<9;i++)
            {
                if((Lit&(1<<i))==0) continue;
                for(int d=0;d<4;d++)
                {
                    if((Traces[i]&(1<<d))==0 || d==1 && i%3==2 || d==3 && i%3==0) continue;
                    int j=i+(d==0 ? -3 : d==1 ? 1 : d==2 ? 3 : -1);
                    if(j>=0 && j<9 && (Traces[j]&(1<<((d+2)%4)))!=0) Lit|=1<<j;
                }
            }
        } while(previous!=Lit);
    }

    public bool Turn(int i)
    {
        if(!Complete || Startup>=0) return false;
        Rotate(i);
        Trace();
        if((Lit&32)==0 || (Traces[5]&2)==0) return false;
        Startup=BootSeconds;
        return true;
    }

    public bool Advance(float dt)
    {
        if(Startup<=0) return false;
        Startup=Mathf.Max(0,Startup-dt);
        return Ready;
    }
}
