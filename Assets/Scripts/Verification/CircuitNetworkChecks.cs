using System;

public static class CircuitNetworkChecks
{
    public static void Run()
    {
        var network = new CircuitNetwork(6, 0, 1);
        int feedLink = network.AddLink(0, 2);
        int returnLink = network.AddLink(1, 3, "return");
        network.AddLink(0, 4, "breaker", inverted: true);
        network.AddLink(1, 5);
        network.Solve();
        Expect(network.Live(2) && !network.Grounded(3) && !network.Powered(2, 3), "Open return isolates its load");
        Expect(network.LinkEnergized(feedLink) && !network.LinkEnergized(returnLink), "Feed wire is live without load");
        Expect(network.Powered(4, 5), "Independent branch stays powered");

        network.SetGate("return", true);
        network.SetGate("breaker", true);
        network.Solve();
        Expect(network.Powered(2, 3) && !network.Powered(4, 5), "Closed return and isolated branch");
        Expect(network.Connected(1, 3) && !network.Connected(0, 4), "Continuity follows current link configuration");

        network.SourceEnabled = false;
        network.Solve();
        Expect(!network.Live(2) && !network.Powered(2, 3) && network.Connected(1, 3), "Source isolation preserves continuity");

        var control = new CircuitNetwork(6, 0, 1);
        control.AddLink(0, 2, "enable");
        control.AddLink(1, 3);
        control.AddLink(0, 4, "relay");
        control.AddLink(1, 5);
        control.AddRelay("relay", 2, 3);
        control.Solve();
        Expect(!control.Gate("relay") && !control.Powered(4, 5), "Unpowered coil leaves contact open");
        control.SetGate("enable", true);
        control.Solve();
        Expect(control.Gate("relay") && control.Powered(4, 5), "Powered coil closes its contact");
        control.SetGate("enable", false);
        control.Solve();
        Expect(!control.Gate("relay") && !control.Powered(4, 5), "Contact drops when coil power is lost");

        var shorted = new CircuitNetwork(4, 0, 1);
        shorted.AddLink(0, 2);
        shorted.AddLink(2, 3);
        shorted.AddLink(3, 0);
        shorted.AddLink(1, 3, "short");
        shorted.Solve();
        Expect(!shorted.Shorted && shorted.Live(3), "Conductor cycles remain valid");
        shorted.SetGate("short", true);
        shorted.Solve();
        Expect(shorted.Shorted && !shorted.Live(3) && !shorted.Powered(2, 1), "Short circuit disables loads");
        shorted.SetGate("short", false);
        shorted.Solve();
        Expect(!shorted.Shorted && shorted.Live(3), "Isolating the short restores the source");

        var loop = new CircuitNetwork(4, 0, 1);
        loop.AddLink(0, 2, "relay", inverted: true);
        loop.AddLink(1, 3);
        loop.AddRelay("relay", 2, 3);
        loop.Solve();
        Expect(loop.RelayFault && !loop.Powered(2, 3), "Oscillating relay fails safe");
    }

    static void Expect(bool condition, string description)
    {
        if (!condition) throw new InvalidOperationException("Circuit check failed: " + description);
    }

#if CIRCUIT_CHECKS_STANDALONE
    public static void Main()
    {
        Run();
        Console.WriteLine("Circuit checks passed: open return, branches, isolation, relays, loops and shorts.");
    }
#endif
}
