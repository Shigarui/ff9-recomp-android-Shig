// Auto escape (FF7Recomp's GitHub #166): while it is on, the party runs from battles by itself, as if L1 + R1 were
// held, wherever the game allows running; bosses and other battles without an escape are played as usual, with no
// "Can't escape!". Turned on and off where the other boosters are (command 9); off at each start.
// BattleHUD._isTryingToRun is Memoria's own "run" button (OnRunPress): Update counts it like the held buttons.
//
// EXP for everyone (Settings > Game rules, FF9_BENCH_EXP=1; FF7Recomp's GitHub #171): FF9 gives those who aren't in
// the party nothing. With it on, each member who has joined and could be picked now (PLAYER_INFO.party) gets what one
// fighter gets, when the results come up. Levels grow by the game's own FF9Play_GrowLevel, so with the gear they wear.
using System;
using System.Collections;
using System.Reflection;

namespace FF9Engine.Core;

public static class AutoEscape {
    public static bool On;
    static bool set, failed;
    static readonly bool bench = Environment.GetEnvironmentVariable("FF9_BENCH_EXP") == "1";
    static bool benchFailed;
    static object? lastResult;
    const BindingFlags F = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
    const uint MaxExp = 9999999;

    public static void Toggle() { On = !On; Log.Info("panel: auto escape " + (On ? "on" : "off")); }

    public static void Tick() {
        if (Player.LastSceneLoaded != "BattleMap") { set = false; return; }
        if (!failed && (On || set)) try { Run(); } catch (Exception e) { failed = true; Log.Warn("auto escape: " + (e.InnerException ?? e)); }
        if (bench && !benchFailed) try { Bench(); } catch (Exception e) { benchFailed = true; Log.Warn("EXP for everyone: " + (e.InnerException ?? e)); }
    }

    static void Run() {
        var battle = Companion.Get(Companion.Get(typeof(FF9StateSystem), "Battle"), "FF9Battle");
        var hud = Companion.Get(Companion.T("UIManager"), "Battle");
        if (battle == null || hud == null) return;
        bool run = On && Companion.L(Companion.Get(battle, "btl_phase")) == 4        // PHASE_NORMAL
                      && Companion.Get(Companion.Get(Companion.Get(battle, "btl_scene"), "Info"), "Runaway") is true;
        if (!run && !set) return;
        hud.GetType().GetField("_isTryingToRun", F)!.SetValue(hud, run);
        if (run && !set) Log.Info("auto escape: running");
        set = run;
    }

    static void Bench() {
        var ui = Companion.Get(typeof(PersistenSingleton<>).MakeGenericType(Companion.T("UIManager")!), "Instance");
        var res = Companion.Get(ui, "BattleResultScene");
        if (Companion.Get(res, "expValue") is not Array values || values.Length == 0) return;
        // InitialInfo makes new ones for each battle's results, once it has worked out each fighter's share (defaultExp)
        object? now = values.GetValue(0);
        bool results = Companion.Get(ui, "State")?.ToString() == "BattleResult";
        if (!results) { lastResult = now; return; }
        if (now == null || ReferenceEquals(now, lastResult)) return;
        lastResult = now;
        var ff9 = Companion.Get(Companion.Get(typeof(FF9StateSystem), "Common"), "FF9");
        long share = Companion.L(Companion.Get(res, "defaultExp")), how = Companion.L(Companion.Get(ff9, "btl_result"));
        if (how != 1 || share <= 0) return;                 // 1: won
        var party = (Array)Companion.Get(Companion.Get(ff9, "party"), "member")!;
        var enabled = res!.GetType().GetMethod("IsEnable", F)!;
        var grow = Companion.T("ff9play")!.GetMethod("FF9Play_GrowLevel", F)!;
        var steps = (Array)Companion.Get(Companion.T("ff9level"), "CharacterLevelUps")!;
        foreach (var p in (IEnumerable)Companion.Get(ff9, "PlayerList")!) {
            if (p == null || Array.IndexOf(party, p) >= 0) continue;
            if (Companion.L(Companion.Get(Companion.Get(p, "info"), "party")) == 0) continue;     // not joined, or away for the story
            if (enabled.Invoke(res, new[] { p }) is not true) continue;                          // as a fighter: not when fallen or stone
            uint had = Convert.ToUInt32(Companion.Get(p, "exp"));
            if (had >= MaxExp) continue;
            uint exp = (uint)Math.Min(MaxExp, had + share);
            p.GetType().GetField("exp", F)!.SetValue(p, exp);
            long lv0 = Companion.L(Companion.Get(p, "level")), lv = lv0;
            while (lv < 99 && lv < steps.Length && Convert.ToUInt32(Companion.Get(steps.GetValue(lv), "ExperienceToLevel")) <= exp) {
                grow.Invoke(null, new object[] { p, (int)(lv + 1) });
                long next = Companion.L(Companion.Get(p, "level"));
                if (next <= lv) break;
                lv = next;
            }
            Log.Info($"EXP for everyone: {Companion.Get(p, "Name")} {had} + {share}, level {lv0}{(lv > lv0 ? " -> " + lv : "")}");
        }
    }
}
