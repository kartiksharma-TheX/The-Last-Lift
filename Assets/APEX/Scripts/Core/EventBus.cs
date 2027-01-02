using System;
using System.Collections.Generic;
using UnityEngine;

namespace Apex.Core
{
    /// <summary>
    /// Decoupled typed event bus. Zero Find-calls, no per-frame allocation
    /// on publish (subscriber lists are preallocated).
    /// </summary>
    public static class EventBus
    {
        private static readonly Dictionary<Type, List<Delegate>> Subscribers =
            new Dictionary<Type, List<Delegate>>(64);

        public static void Subscribe<T>(Action<T> handler)
        {
            var type = typeof(T);
            if (!Subscribers.TryGetValue(type, out var list))
            {
                list = new List<Delegate>(8);
                Subscribers[type] = list;
            }
            if (!list.Contains(handler)) list.Add(handler);
        }

        public static void Unsubscribe<T>(Action<T> handler)
        {
            if (Subscribers.TryGetValue(typeof(T), out var list))
                list.Remove(handler);
        }

        public static void Publish<T>(T evt)
        {
            if (!Subscribers.TryGetValue(typeof(T), out var list) || list.Count == 0)
                return;
            // Iterate over a copy-safe range; handlers may unsubscribe mid-publish.
            for (int i = list.Count - 1; i >= 0; i--)
            {
                try { ((Action<T>)list[i])(evt); }
                catch (Exception ex) { Debug.LogException(ex); }
            }
        }

        public static void ClearAll() => Subscribers.Clear();
    }

    // ---- Game-wide event payloads ----

    public struct CountdownTickEvent { public int Value; public bool IsGo; }
    public struct RaceStateEvent { public Apex.Racing.RaceState State; }
    public struct LapEvent { public int RacerIndex; public int Lap; public float LapTime; public bool IsBest; }
    public struct PositionEvent { public int[] Order; }
    public struct NitroEvent { public int RacerIndex; public bool Active; public bool IsShockwave; }
    public struct CrashEvent { public int RacerIndex; public float Impact; public Vector3 Point; }
    public struct DriftEvent { public int RacerIndex; public bool Drifting; public float Score; }
    public struct EliminationEvent { public int RacerIndex; public int Remaining; }
    public struct RaceFinishedEvent { public int[] Order; public float[] Times; public bool PlayerWon; }
    public struct RewardEvent { public int Credits; public int Xp; public string Reason; }
    public struct WrongWayEvent { public bool Active; }
    public struct PauseEvent { public bool Paused; }
    public struct ScreenEvent { public string ScreenId; public bool Shown; }
}
