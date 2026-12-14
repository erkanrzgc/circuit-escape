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
    public readonly int[] Ports={0,1,2,3};
    public int Linked { get; private set; }
    public bool Connected(int wire) => (Linked & (1<<wire))!=0;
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
        // Keep the same socket order until the player restarts the room.
        for(int i=Ports.Length-1;i>0;i--)
        {
            int j=Random.Range(0,i);
            (Ports[i],Ports[j])=(Ports[j],Ports[i]);
        }
    }

    public int Collect(Vector2Int p)
    {
        for(int i=0;i<3;i++)
            if(Needed(i) && Locations[i]==p) { Inventory|=1<<i; return i; }
        return -1;
    }

    public bool Connect(int wire,int socket)
    {
        if(!Complete || Startup>=0 || socket<0 || socket>=Ports.Length ||
           Ports[socket]!=wire || Connected(wire)) return false;
        Linked|=1<<wire;
        if(Linked==(1<<Ports.Length)-1) Startup=BootSeconds;
        return true;
    }

    public bool Advance(float dt)
    {
        if(Startup<=0) return false;
        Startup=Mathf.Max(0,Startup-dt);
        return Ready;
    }
}
