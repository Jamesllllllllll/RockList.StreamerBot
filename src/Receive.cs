// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    private bool? ReadRequests(string snapshot)
    {
        if (String.IsNullOrWhiteSpace(snapshot)) return null;
        try
        {
            var data = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }
                .Deserialize<Dictionary<string, object>>(snapshot);
            object value;
            if (data == null || !data.TryGetValue("version", out value) || !Object.Equals(value,1) ||
                !data.TryGetValue("type", out value) || !Object.Equals(value, "snapshot")) return null;
            var settings = data.TryGetValue("settings", out value) ? value as Dictionary<string, object> : null;
            if (settings != null && settings.TryGetValue("requestsEnabled", out value) && value is bool)
            {
                bool enabled = (bool)value;
                Guid id;
                if (data.TryGetValue("connectionId", out value) && Guid.TryParseExact(value as string, "D", out id))
                {
                    string connection = id.ToString();
                    if (connection != CPH.GetGlobalVar<string>("rocklistDeckConnection", false))
                    {
                        CPH.SetGlobalVar("rocklistDeckConnection", connection, false);
                        CPH.SetGlobalVar("rocklistPlaylistRedraw", true, false);
                    }
                }
                else CPH.UnsetGlobalVar("rocklistDeckConnection", false);
                return enabled;
            }
        }
        catch (ArgumentException) { }
        catch (InvalidOperationException) { }
        return null;
    }

    public bool Execute()
    {
        const string idleState = "rocklistPlaylistIdle";

        var eventType = CPH.GetEventType().ToString();
        var snapshot = CPH.GetGlobalVar<string>("rocklistLiveSnapshot", false);
        bool opened = eventType == "WebsocketClientOpen";
        bool? requestsEnabled;
        int index;
        if (eventType == "WebsocketClientMessage")
        {
            if (!CPH.TryGetArg("message", out snapshot)) return true;
            requestsEnabled = ReadRequests(snapshot);
            if (!requestsEnabled.HasValue) return true;
            CPH.SetGlobalVar("rocklistLiveSnapshot", snapshot, false);
            CPH.SetGlobalVar("rocklistLiveLastReceived", DateTime.UtcNow.ToString("o"), false);
        }
        else if (opened || eventType == "StreamDeckConnected")
        {
            if (opened)
            {
                if (CPH.TryGetArg("wsIdx", out index) && index >= 0)
                    CPH.SetGlobalVar("rocklistPlaylistClientIndex", index.ToString(), false);
                CPH.UnsetGlobalVar(idleState, false);
                CPH.UnsetGlobalVar("rocklistLiveSnapshot", false);
                snapshot = null;
            }
            requestsEnabled = ReadRequests(snapshot);
        }
        else if (eventType == "WebsocketClientClose")
        {
            if (CPH.TryGetArg("wsIdx", out index) && index >= 0 && CPH.WebsocketIsConnected(index)) return true;
            CPH.UnsetGlobalVar("rocklistLiveSnapshot", false);
            requestsEnabled = null;
        }
        else return true;

        if (opened && !requestsEnabled.HasValue) CPH.SetGlobalVar(idleState,"Syncing",false);
        if (eventType == "WebsocketClientClose" && CPH.GetGlobalVar<string>(idleState,false) == "Syncing")
            CPH.UnsetGlobalVar(idleState,false);
        if (opened || eventType == "StreamDeckConnected")
        {
            CPH.SetGlobalVar("rocklistPlaylistRedraw", true, false);
            CPH.SetGlobalVar("rocklistLegacyRedraw", true, false);
        }
        CPH.RunAction("RockList - Draw playlist keys",true);
        if (!String.IsNullOrEmpty(CPH.GetGlobalVar<string>("rocklistNextButtonId", true)) ||
            !String.IsNullOrEmpty(CPH.GetGlobalVar<string>("rocklistMarkPlayedButtonId", true)))
            CPH.RunAction("RockList - Draw Next key", true);
        return true;
    }
}
