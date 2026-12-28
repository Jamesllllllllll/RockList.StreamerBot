// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    private Dictionary<string, Dictionary<string, object>> previous;
    private bool enabled;
    private int queued;
    private string playing;
    private readonly string[] keys = { "rlQueueLength", "rlRequestsOpen", "rlNextSong", "rlPlaylistTitle",
        "rlPlaylistArtist", "rlRequester", "rlIsVIP", "rlIsBumped", "rlRequestId" };

    public void Init()
    {
        foreach (string label in new[] { "Request Added", "VIP Request Added", "Request Bumped",
            "Request Removed", "Requests Opened", "Requests Closed", "Queue Empty", "Current Request Changed" })
            CPH.RegisterCustomTrigger(label, "RockList." + label.Replace(" ", ""), new[] { "RockList", "Playlist" });
    }

    private string Text(Dictionary<string, object> item, string key)
    {
        object value;
        return item != null && item.TryGetValue(key, out value) ? value as string ?? "" : "";
    }

    private bool Bumped(Dictionary<string, object> item)
    {
        object value;
        return item != null && item.TryGetValue("isBumped", out value) && Object.Equals(value, true);
    }

    private Dictionary<string, object> Values(Dictionary<string, object> item, string next)
    {
        return new Dictionary<string, object> {
            { "rlQueueLength", queued }, { "rlRequestsOpen", enabled }, { "rlNextSong", next },
            { "rlPlaylistTitle", Text(item,"songTitle") }, { "rlPlaylistArtist", Text(item,"songArtist") },
            { "rlRequester", Text(item,"requestedByDisplayName") }, { "rlRequestId", Text(item,"id") },
            { "rlIsVIP", Text(item,"requestKind") == "vip" }, { "rlIsBumped", Bumped(item) }
        };
    }

    public bool Execute()
    {
        string type = CPH.GetEventType().ToString();
        if (type == "WebsocketClientOpen" || type == "WebsocketClientClose")
        {
            previous = null;
            foreach (string key in keys) CPH.UnsetGlobalVar(key, false);
            return true;
        }
        string json;
        if (type != "WebsocketClientMessage" || !CPH.TryGetArg("message", out json)) return false;
        Dictionary<string, object> frame;
        try { frame = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.Deserialize<Dictionary<string, object>>(json); }
        catch (Exception) { return false; }
        object raw;
        if (Text(frame, "type") != "snapshot" || !frame.TryGetValue("version", out raw) || !Object.Equals(raw, 1)
            || !frame.TryGetValue("settings", out raw)) return false;
        var settings = raw as Dictionary<string, object>;
        if (settings == null || !settings.TryGetValue("requestsEnabled", out raw) || !(raw is bool)) return false;
        bool open = (bool)raw;
        if (!frame.TryGetValue("playback", out raw)) return false;
        string next = Text(raw as Dictionary<string, object>, "nextSongTitle");
        if (!frame.TryGetValue("items", out raw) || !(raw is System.Collections.IList)) return false;
        var items = new Dictionary<string, Dictionary<string, object>>();
        Dictionary<string, object> current = null;
        int count = 0;
        foreach (object row in (System.Collections.IList)raw)
        {
            var item = row as Dictionary<string, object>;
            string id = Text(item, "id");
            if (id == "" || items.ContainsKey(id)) return false;
            if (Text(item, "status") == "queued") count++;
            else if (Text(item, "status") == "current" && current == null) current = item;
            else return false;
            items[id] = item;
        }

        var before = previous;
        bool changed = enabled != open;
        bool emptied = queued > 0 && count == 0;
        bool switched = playing != Text(current, "id");
        previous = items;
        playing = Text(current, "id");
        enabled = open;
        queued = count;
        var live = Values(current, next);
        foreach (var pair in live) CPH.SetGlobalVar(pair.Key, pair.Value, false);
        // First frame after each connection establishes the baseline silently.
        if (before == null) return true;
        foreach (var pair in items)
        {
            Dictionary<string, object> old;
            var args = Values(pair.Value, next);
            if (!before.TryGetValue(pair.Key, out old))
            {
                CPH.TriggerCodeEvent("RockList.RequestAdded", args);
                if ((bool)args["rlIsVIP"]) CPH.TriggerCodeEvent("RockList.VIPRequestAdded", args);
            }
            else if (!Bumped(old) && Bumped(pair.Value)) CPH.TriggerCodeEvent("RockList.RequestBumped", args);
        }
        foreach (var pair in before)
            if (!items.ContainsKey(pair.Key) && Text(pair.Value, "status") == "queued")
                CPH.TriggerCodeEvent("RockList.RequestRemoved", Values(pair.Value, next));
        if (switched) CPH.TriggerCodeEvent("RockList.CurrentRequestChanged", live);
        if (changed) CPH.TriggerCodeEvent(open ? "RockList.RequestsOpened" : "RockList.RequestsClosed", live);
        if (emptied) CPH.TriggerCodeEvent("RockList.QueueEmpty", live);
        return true;
    }
}
