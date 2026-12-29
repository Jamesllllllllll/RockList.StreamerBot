// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

public class CPHInline
{
    private readonly Dictionary<string, string> labels = new Dictionary<string, string> { __KEY_LABELS__ };
    private readonly Dictionary<string, string> previous = new Dictionary<string, string>();

    public bool Execute()
    {
        string connection = CPH.GetGlobalVar<string>("rocklistDeckConnection", false);
        if (String.IsNullOrEmpty(connection)) return true;
        var snapshot = CPH.GetGlobalVar<string>("rocklistLiveSnapshot", false);
        var data = String.IsNullOrEmpty(snapshot) ? null :
            new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.Deserialize<Dictionary<string, object>>(snapshot);
        var keys = RockList.KeyFace.ObjectAt(data, "keyStates");
        var settings = RockList.KeyFace.ObjectAt(data, "settings");
        var idle = CPH.GetGlobalVar<string>("rocklistPlaylistIdle", false) ?? "No link";
        if (CPH.GetGlobalVar<bool>("rocklistPlaylistRedraw", false))
        {
            previous.Clear();
            CPH.UnsetGlobalVar("rocklistPlaylistRedraw", false);
        }

        if (keys != null)
            foreach (var key in keys.Keys)
                if (!labels.ContainsKey(key) && key.Length <= 64 && Regex.IsMatch(key, @"\A[a-z0-9]+(?:-[a-z0-9]+)*\z"))
                    labels[key] = key;
        foreach (var key in new List<string>(labels.Keys))
        {
            var state = RockList.KeyFace.ObjectAt(keys, key);
            bool? master = key == "requests" ? RockList.KeyFace.BoolAt(settings, "requestsEnabled") : null;
            var face = RockList.KeyFace.Read(state, key, labels[key], idle, false, master);
            labels[key] = face.Label;
            string signature = face.Signature();
            string last;
            if (previous.TryGetValue(key, out last) && last == signature) continue;

            string button = "rocklist-" + key + "-" + connection;
            CPH.StreamDeckSetTitle(button, "");
            CPH.StreamDeckSetBackgroundUrl(button, face.Render());
            previous[key] = signature;
        }
        return true;
    }
}
