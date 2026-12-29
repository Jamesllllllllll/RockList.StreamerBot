// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    private readonly Dictionary<string, string> lastFace = new Dictionary<string, string>();

    public bool Execute()
    {
        var next = CPH.GetGlobalVar<string>("rocklistNextButtonId", true);
        var played = CPH.GetGlobalVar<string>("rocklistMarkPlayedButtonId", true);
        var snapshot = CPH.GetGlobalVar<string>("rocklistLiveSnapshot", false);
        var data = String.IsNullOrEmpty(snapshot) ? null : new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }
            .Deserialize<Dictionary<string, object>>(snapshot);
        object value;
        var state = data != null && data.TryGetValue("playback", out value)
            ? value as Dictionary<string, object> : null;
        bool playing = state != null && state.TryGetValue("canMarkPlayed", out value) && Object.Equals(value, true);
        bool queued = state != null && state.TryGetValue("hasQueuedRequests", out value) && Object.Equals(value, true);
        bool random = state != null && state.TryGetValue("mode", out value) && Object.Equals(value, "random");
        string title = state != null && state.TryGetValue("nextSongTitle", out value) ? value as string : null;
        bool available = queued && (random || !String.IsNullOrWhiteSpace(title));
        string nextText = state == null ? "Offline" : !queued ? "No queued requests" :
            !available ? "No eligible requests" : random ? "Random" :
            System.Text.RegularExpressions.Regex.Replace(title, @"\s+", " ").Trim();
        var keys = RockList.KeyFace.ObjectAt(data, "keyStates");
        if (CPH.GetGlobalVar<bool>("rocklistLegacyRedraw", false))
        {
            lastFace.Clear();
            CPH.UnsetGlobalVar("rocklistLegacyRedraw", false);
        }
        Draw(RockList.KeyFace.ObjectAt(keys, "next"), next, "Next", nextText, available, "next");
        Draw(RockList.KeyFace.ObjectAt(keys, "mark-played"), played, "Mark played", state == null ? "Offline" : playing ? "Current song" : "Nothing playing",
            playing, "mark-played");
        return true;
    }

    private void Draw(Dictionary<string, object> state, string button, string labelText, string caption, bool enabled, string key)
    {
        if (String.IsNullOrEmpty(button)) return;
        var face = RockList.KeyFace.Read(state, key, labelText, caption, enabled, null);
        string signature = key + ":" + face.Signature();
        string previous;
        if (lastFace.TryGetValue(button, out previous) && previous == signature) return;
        CPH.StreamDeckSetTitle(button, "");
        CPH.StreamDeckSetBackgroundUrl(button, face.Render());
        lastFace[button] = signature;
    }
}
