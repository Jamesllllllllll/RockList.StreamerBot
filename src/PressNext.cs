// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Net;
using System.Collections.Generic;
using System.Web.Script.Serialization;

public class CPHInline
{
    public bool Execute()
    {
#if MARK_PLAYED
        const string binding = "rocklistMarkPlayedButtonId", argument = "markPlayedUrl";
#else
        const string binding = "rocklistNextButtonId", argument = "nextUrl";
#endif
        string button, link;
        if (!CPH.TryGetArg("sdButtonId", out button) || String.IsNullOrEmpty(button)) return false;
        if (CPH.GetGlobalVar<string>(binding, true) != button)
        {
            CPH.SetGlobalVar(binding, button, true);
            CPH.RunAction("RockList - Draw Next key", true);
            return true;
        }
        var snapshot = CPH.GetGlobalVar<string>("rocklistLiveSnapshot", false);
        if (String.IsNullOrEmpty(snapshot)) return true;
        var data = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }
            .Deserialize<Dictionary<string, object>>(snapshot);
        object value;
        if (data == null || !data.TryGetValue("playback", out value)) return true;
        var state = value as Dictionary<string, object>;
        if (state == null) return true;
#if MARK_PLAYED
        if (!state.TryGetValue("canMarkPlayed", out value) || !Object.Equals(value, true)) return true;
#else
        if (!state.TryGetValue("hasQueuedRequests", out value) || !Object.Equals(value, true)) return true;
        if ((!state.TryGetValue("nextItemId", out value) || value == null) &&
            (!state.TryGetValue("mode", out value) || !Object.Equals(value, "random"))) return true;
#endif
        Uri url;
        if (!CPH.TryGetArg(argument, out link) || !Uri.TryCreate(link, UriKind.Absolute, out url) ||
            url.Scheme != Uri.UriSchemeHttps || !url.AbsolutePath.StartsWith("/api/integrations/streamdeck/", StringComparison.Ordinal))
        {
            CPH.StreamDeckShowAlert(button);
            return false;
        }
        try
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentLength = 0;
            request.Timeout = 10000;
            request.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                if ((int)response.StatusCode >= 200 && (int)response.StatusCode < 300) return true;
            }
        }
        catch (WebException) { }
        CPH.StreamDeckShowAlert(button);
        return false;
    }
}
