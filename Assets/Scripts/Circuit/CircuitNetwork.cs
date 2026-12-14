using System;
using System.Collections.Generic;

/// <summary>
/// A discrete DC network. Wires and closed contacts are conductors. A load
/// requires a live feed and a return, but does not itself short the two rails.
/// Call Solve after authoring links or changing a source or manual contact.
/// </summary>
public sealed class CircuitNetwork
{
    readonly struct Link
    {
        public readonly int A;
        public readonly int B;
        public readonly string Gate;
        public readonly bool Inverted;

        public Link(int a, int b, string gate, bool inverted)
        {
            A = a;
            B = b;
            Gate = gate;
            Inverted = inverted;
        }
    }

    readonly struct Relay
    {
        public readonly string Gate;
        public readonly int Feed;
        public readonly int Return;

        public Relay(string gate, int feed, int returnNode)
        {
            Gate = gate;
            Feed = feed;
            Return = returnNode;
        }
    }

    readonly List<Link> links = new List<Link>();
    readonly List<Relay> relays = new List<Relay>();
    readonly Dictionary<string, bool> gates = new Dictionary<string, bool>(StringComparer.Ordinal);
    readonly HashSet<string> relayGates = new HashSet<string>(StringComparer.Ordinal);
    readonly List<bool> nextRelays = new List<bool>();
    readonly int[] parents;
    readonly int supply;
    readonly int returnNode;
    bool railsAvailable;

    public bool SourceEnabled { get; set; } = true;
    public bool Shorted { get; private set; }
    public bool RelayFault { get; private set; }

    public CircuitNetwork(int nodeCount, int supply, int returnNode)
    {
        if (nodeCount < 2) throw new ArgumentOutOfRangeException(nameof(nodeCount));
        parents = new int[nodeCount];
        CheckNode(supply);
        CheckNode(returnNode);
        if (supply == returnNode) throw new ArgumentException("Supply and return must be separate terminals.");
        this.supply = supply;
        this.returnNode = returnNode;
        ResetConnectivity();
    }

    public int AddLink(int a, int b, string gate = null, bool inverted = false)
    {
        CheckNode(a);
        CheckNode(b);
        if (inverted && gate == null) throw new ArgumentException("An inverted contact requires a gate.", nameof(gate));
        links.Add(new Link(a, b, gate, inverted));
        return links.Count - 1;
    }

    public void AddRelay(string gate, int feed, int ret)
    {
        CheckNode(feed);
        CheckNode(ret);
        if (string.IsNullOrEmpty(gate)) throw new ArgumentException("A relay requires a gate.", nameof(gate));
        if (!relayGates.Add(gate)) throw new ArgumentException("A gate can have only one controlling relay.", nameof(gate));
        relays.Add(new Relay(gate, feed, ret));
        nextRelays.Add(false);
    }

    public void SetGate(string gate, bool enabled)
    {
        if (string.IsNullOrEmpty(gate)) throw new ArgumentException("A contact requires a gate.", nameof(gate));
        if (relayGates.Contains(gate)) throw new ArgumentException("A relay contact is controlled by its coil.", nameof(gate));
        gates[gate] = enabled;
    }

    public bool Gate(string gate) => gate != null && gates.TryGetValue(gate, out var enabled) && enabled;

    public void Solve()
    {
        Shorted = false;
        RelayFault = false;
        ResetRelays();

        // Evaluate coils simultaneously so that relay declaration order has no effect.
        // An acyclic bank of N relays settles in at most N state transitions.
        for (int pass = 0; pass <= relays.Count; pass++)
        {
            BuildConnectivity();
            Shorted = SourceEnabled && Connected(supply, returnNode);
            railsAvailable = SourceEnabled && !Shorted;
            if (Shorted) return;

            bool changed = false;
            for (int i = 0; i < relays.Count; i++)
            {
                var relay = relays[i];
                bool next = Powered(relay.Feed, relay.Return);
                nextRelays[i] = next;
                changed |= next != Gate(relay.Gate);
            }
            if (!changed) return;

            for (int i = 0; i < relays.Count; i++) gates[relays[i].Gate] = nextRelays[i];
        }

        // A self-interrupting bank has no stable state. Leave its coils released
        // and logically isolate the power supply until its configuration changes.
        RelayFault = true;
        railsAvailable = false;
        ResetRelays();
        BuildConnectivity();
    }

    public bool Powered(int feed, int ret) => Live(feed) && Grounded(ret);
    public bool Live(int node) => railsAvailable && Connected(node, supply);
    public bool Grounded(int node) => railsAvailable && Connected(node, returnNode);

    public bool Connected(int a, int b)
    {
        CheckNode(a);
        CheckNode(b);
        return Find(a) == Find(b);
    }

    public bool LinkEnergized(int index)
    {
        if (index < 0 || index >= links.Count) throw new ArgumentOutOfRangeException(nameof(index));
        var link = links[index];
        return Closed(link) && Live(link.A);
    }

    bool Closed(Link link) => link.Gate == null || Gate(link.Gate) != link.Inverted;

    void ResetRelays()
    {
        foreach (var relay in relays) gates[relay.Gate] = false;
    }

    void BuildConnectivity()
    {
        ResetConnectivity();
        foreach (var link in links)
            if (Closed(link)) parents[Find(link.A)] = Find(link.B);
    }

    void ResetConnectivity()
    {
        for (int i = 0; i < parents.Length; i++) parents[i] = i;
    }

    int Find(int node)
    {
        while (parents[node] != node)
        {
            parents[node] = parents[parents[node]];
            node = parents[node];
        }
        return node;
    }

    void CheckNode(int node)
    {
        if (node < 0 || node >= parents.Length) throw new ArgumentOutOfRangeException(nameof(node));
    }
}
