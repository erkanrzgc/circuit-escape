using System.Collections.Generic;
using UnityEngine;

public sealed class FacilityPower
{
    public struct Wire
    {
        public int Link;
        public int A,B;
        public bool Return;
        public Vector2Int From, To;
    }

    readonly FacilitySector sector;
    readonly CircuitNetwork network;
    readonly List<Wire> wires = new List<Wire>();
    readonly int branches;
    public IReadOnlyList<Wire> Wires => wires;
    public bool SourceEnabled => network.SourceEnabled;
    public bool Hazard => network.Powered(24,25);
    public bool Machine => network.Powered(4,5);
    public bool Exit => Machine && (branches == 1 || network.Powered(12,13));
    public bool LoadFeedPresent => network.Live(4);

    public FacilityPower(FacilitySector sector)
    {
        this.sector = sector;
        branches = sector.Sockets.Length;
        network = new CircuitNetwork(30,0,1);
        foreach (var panel in sector.Panels)
            if (panel.Gate != "source") network.SetGate(panel.Gate,panel.Initial);
        var main = sector.Panels[0].Cell;
        for (int branch=0;branch<branches;branch++)
        {
            int supply=2+branch*8, ret=supply+1, feed=supply+2, loadReturn=supply+3;
            var socket=sector.Sockets[branch];
            var load=branch==0 ? sector.Machine : sector.Exit;
            var feedGate=Find("feed"+branch,main);
            var returnGate=Find("return"+branch,load+Vector2Int.down);
            Link(0,supply,"dock"+branch,false,main,socket);
            Link(1,ret,"dock"+branch,true,socket,main);
            string gate=branch==0 && sector.Index==3 ? "relay" : "feed"+branch;
            if (branch==0 && sector.Index==6)
            {
                var transfer=Find("transfer",load);
                Link(supply,supply+4,"transfer",false,socket,transfer);
                Link(supply+4,feed,null,false,transfer,load);
            }
            else
            {
                Link(supply,supply+4,gate,false,socket,feedGate);
                Link(supply+4,feed,null,false,feedGate,load);
                if (sector.Index!=2 && sector.Index!=3 && branches==1) network.SetGate(gate,true);
            }
            Link(ret,ret+4,"return"+branch,true,socket,returnGate);
            if(sector.Index==1 && branch==0)
            {
                var junction=Find("junction",load);
                Link(ret+4,ret+5,"junction",true,returnGate,junction);
                Link(ret+5,loadReturn,null,true,junction,load);
            }
            else Link(ret+4,loadReturn,null,true,returnGate,load);
            if (sector.Index!=0 && sector.Index!=1) network.SetGate("return"+branch,true);
        }
        if (sector.Index==3)
        {
            var panel=Find("control",main);
            Link(2,20,"control",false,sector.Sockets[0],panel);
            Link(3,21,null,true,sector.Sockets[0],panel);
            network.AddRelay("relay",20,21);
        }
        if (sector.Hazards.Length!=0)
        {
            string hazardGate=sector.Index==5 ? "hazard" : "damaged";
            var breaker=Find(hazardGate,main);
            Link(2,26,null,false,sector.Sockets[0],breaker);
            Link(26,24,hazardGate,false,breaker,sector.Hazards[1]);
            Link(3,25,null,true,sector.Sockets[0],sector.Hazards[1]);
        }
        Update(new HashSet<Vector2Int>());
    }

    Vector2Int Find(string gate, Vector2Int fallback)
    {
        foreach (var panel in sector.Panels)
            if (panel.Gate==gate) return panel.Cell;
        return fallback;
    }

    void Link(int a,int b,string gate,bool ret,Vector2Int from,Vector2Int to)
    {
        wires.Add(new Wire{ Link=network.AddLink(a,b,gate),A=a,B=b,Return=ret,From=from,To=to });
    }

    public void Update(HashSet<Vector2Int> carts)
    {
        for(int i=0;i<branches;i++) network.SetGate("dock"+i,carts.Contains(sector.Sockets[i]));
        network.Solve();
    }

    public bool Active(string gate) => gate=="source" ? network.SourceEnabled : network.Gate(gate);
    public bool Energized(Wire wire) => network.LinkEnergized(wire.Link);
    public bool ConnectedReturn(Wire wire) => wire.Return && network.Grounded(wire.A) && network.Grounded(wire.B);
    public bool Operate(FacilitySector.Panel panel)
    {
        if(panel.Service && SourceEnabled) return false;
        if(panel.Gate=="source") network.SourceEnabled=!SourceEnabled;
        else network.SetGate(panel.Gate,!network.Gate(panel.Gate));
        network.Solve();
        return true;
    }

    public string Measure(FacilitySector.Panel panel,bool continuity)
    {
        if(continuity && SourceEnabled) return "ISOLATE SUPPLY BEFORE CONTINUITY TEST";
        if(panel.Service)
        {
            if(continuity) return Active(panel.Gate) ? "CONTINUITY  /  CLOSED" : "CONTINUITY  /  OPEN CIRCUIT";
            string role=panel.Gate.StartsWith("return") ? "RETURN" : "FEED";
            if(!SourceEnabled) return "0 V  /  SUPPLY ISOLATED";
            if(role=="RETURN" && LoadFeedPresent && !Active(panel.Gate)) return "24 V ON FEED  /  RETURN LINK OPEN";
            return role + (Active(panel.Gate) ? " LINK CLOSED" : " LINK OPEN");
        }
        int feed=4+panel.Branch*8, ret=feed+1;
        if(panel.Gate=="hazard" || panel.Gate=="damaged") { feed=24; ret=25; }
        if(panel.Gate=="control") { feed=20; ret=21; }
        if(continuity)
            return (network.Connected(0,feed) ? "FEED CLOSED" : "FEED OPEN") + "  /  " +
                   (network.Connected(1,ret) ? "RETURN CLOSED" : "RETURN OPEN");
        if(!SourceEnabled) return "0 V  /  SUPPLY ISOLATED";
        if(network.Powered(feed,ret)) return "24 V DC  /  LOAD POWERED";
        if(network.Live(feed)) return "24 V TO SOURCE RETURN  /  LOCAL RETURN OPEN";
        return "0 V AT LOAD FEED  /  TRACE UPSTREAM";
    }

    public void RestoreSwitches(bool[] saved,HashSet<Vector2Int> carts)
    {
        for(int i=0;i<sector.Panels.Length;i++)
        {
            string key=sector.Panels[i].Gate;
            if(key=="source") network.SourceEnabled=saved[i];
            else network.SetGate(key,saved[i]);
        }
        Update(carts);
    }

    public void RestoreCompleted(HashSet<Vector2Int> carts)
    {
        carts.Clear();
        foreach(var socket in sector.Sockets) carts.Add(socket);
        foreach(var panel in sector.Panels)
        {
            if(panel.Gate=="source") continue;
            network.SetGate(panel.Gate,panel.Gate!="hazard" && panel.Gate!="damaged");
        }
        Update(carts);
    }
}
