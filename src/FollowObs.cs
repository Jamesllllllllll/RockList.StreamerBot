// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    private DateTime nextConnect = DateTime.MinValue;

    private string IdleLabel()
    {
        if (!CPH.ObsIsConnected(0)) return "No OBS";
        var json = CPH.ObsSendRaw("GetStreamStatus", "{}", 0);
        var status = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
        object nested;
        if (status != null && status.TryGetValue("responseData", out nested))
            status = nested as Dictionary<string, object>;
        object active, reconnecting;
        if (status == null || !status.TryGetValue("outputActive", out active) || !(active is bool) ||
            !status.TryGetValue("outputReconnecting", out reconnecting) || !(reconnecting is bool)) return "No OBS";
        if ((bool)reconnecting) return "No link";
        return (bool)active ? null : "Offline";
    }

    private void ShowIdle(string label)
    {
        const string state = "rocklistPlaylistIdle";
        if (CPH.GetGlobalVar<string>(state, false) == label) return;
        CPH.SetGlobalVar(state, label, false);
        CPH.UnsetGlobalVar("rocklistLiveSnapshot",false);
        CPH.RunAction("RockList - Draw playlist keys",true);
    }

    public bool Execute()
    {
        int index;
        if (!Int32.TryParse(CPH.GetGlobalVar<string>("rocklistPlaylistClientIndex", false), out index) || index < 0)
            return true;

        string label;
        try { label = IdleLabel(); }
        catch { label = "No OBS"; }

        if (label != null)
        {
            ShowIdle(label);
            if (CPH.WebsocketIsConnected(index)) CPH.WebsocketDisconnect(index);
            CPH.UnsetGlobalVar("rocklistLiveSnapshot", false);
            return true;
        }
        if (CPH.WebsocketIsConnected(index)) return true;
        ShowIdle("No link");
        if (DateTime.UtcNow >= nextConnect)
        {
            nextConnect = DateTime.UtcNow.AddSeconds(30);
            CPH.WebsocketConnect(index);
        }
        return true;
    }
}
