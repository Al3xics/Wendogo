// Network conditions for this instance: "DELAY JITTER LOSS" (ms, ms, %), or "off". Add before the session starts.
using Unity.Multiplayer.Tools.NetworkSimulator.Runtime;
using UnityEngine;
var nm = Unity.Netcode.NetworkManager.Singleton;
if (nm == null) return "no NetworkManager";
var args = "ARGS".Split(' ');
var sim = nm.GetComponent<NetworkSimulator>() ?? nm.gameObject.AddComponent<NetworkSimulator>();
if (args[0] == "off") { sim.ConnectionPreset = NetworkSimulatorPresets.None; return "simulator off"; }
sim.ConnectionPreset = NetworkSimulatorPreset.Create("Stress", "", int.Parse(args[0]), int.Parse(args[1]), 0, int.Parse(args[2]));
return $"simulator {args[0]}ms +-{args[1]}ms {args[2]}% loss, available {sim.IsAvailable} connected {sim.IsConnected}";
