// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    private readonly HashSet<string> triggers = new HashSet<string>();
    private readonly string[] keys = {
        "rlGame", "rlSongTitle", "rlArtist", "rlAlbum", "rlCharter", "rlInstrument", "rlTuning",
        "rlSection", "rlNextSection", "rlSectionRemaining", "rlElapsed", "rlRemaining", "rlProgress",
        "rlAccuracy", "rlStreak", "rlHighestStreak", "rlMisses", "rlIsPaused", "rlIsPlaying", "rlInTuner"
    };
    private int sequence = -1;

    private void Register(string category, string label)
    {
        string name = label.Replace(" ", "");
        if (triggers.Add(name))
            CPH.RegisterCustomTrigger(label, "RockList." + name, new[] { "RockList", category });
    }

    public void Init()
    {
        foreach (string label in new[] { "Song Started", "Song Ended", "Song Completed", "Song Abandoned",
            "Song Paused", "Song Resumed", "Tuner Entered", "Tuner Exited", "Thirty Seconds Left" })
            Register("Gameplay", label);
        Register("Song Sections", "Section Changed");
        foreach (string section in new[] { "Solo", "Verse", "Chorus", "Breakdown", "Bridge", "Riff", "No Guitar", "Default" })
        {
            Register("Song Sections", section + " Started");
            Register("Song Sections", section + " Ended");
        }
        foreach (string label in new[] { "Streak Milestone", "Streak Broken", "First Miss" })
            Register("Performance", label);
    }

    private Dictionary<string, object> Read(Dictionary<string, object> frame)
    {
        var args = new Dictionary<string, object>();
        foreach (string key in keys)
        {
            object value;
            if (frame.TryGetValue(key, out value) && (value is string || value is bool || value is int || value is decimal || value is double))
                args[key] = value;
        }
        return args;
    }

    public bool Execute()
    {
        string type = CPH.GetEventType().ToString();
        if (type == "WebsocketClientOpen" || type == "WebsocketClientClose")
        {
            sequence = -1;
            foreach (string key in keys) CPH.UnsetGlobalVar(key, false);
            int index;
            if (type == "WebsocketClientOpen" && CPH.TryGetArg("wsIdx", out index))
                CPH.WebsocketSend("{\"type\":\"hello\",\"version\":\"__VERSION__\"}", index);
            return true;
        }
        string json;
        if (type != "WebsocketClientMessage" || !CPH.TryGetArg("message", out json)) return false;
        Dictionary<string, object> frame;
        try { frame = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json); }
        catch (Exception) { return false; }
        object raw;
        if (frame == null || !frame.TryGetValue("type", out raw) || !Object.Equals(raw, "gameplay")
            || !frame.TryGetValue("version", out raw) || !Object.Equals(raw, 1)
            || !frame.TryGetValue("sequence", out raw) || !(raw is int) || (int)raw <= sequence) return false;
        int next = (int)raw;
        if (!frame.TryGetValue("state", out raw) || !(raw is Dictionary<string, object>)) return false;
        var state = Read((Dictionary<string, object>)raw);
        bool test = frame.TryGetValue("test", out raw) && Object.Equals(raw, true);
        sequence = next;
        if (!test)
            foreach (string key in keys)
            {
                object value;
                if (state.TryGetValue(key, out value)) CPH.SetGlobalVar(key, value, false);
                else CPH.UnsetGlobalVar(key, false);
            }
        if (!frame.TryGetValue("events", out raw) || !(raw is System.Collections.IList)) return true;
        foreach (object entry in (System.Collections.IList)raw)
        {
            var item = entry as Dictionary<string, object>;
            if (item == null || !item.TryGetValue("name", out raw) || !(raw is string) || !triggers.Contains((string)raw)) continue;
            string name = (string)raw;
            var args = Read(item);
            args["rlTest"] = test;
            if (item.TryGetValue("rlMilestone", out raw) && raw is int) args["rlMilestone"] = raw;
            CPH.TriggerCodeEvent("RockList." + name, args);
        }
        return true;
    }
}
