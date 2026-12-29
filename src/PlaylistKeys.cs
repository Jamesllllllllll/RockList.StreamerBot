// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Web.Script.Serialization;

public class CPHInline
{
    private const string prefix = "rocklist-";

    public bool Execute()
    {
        string connection = CPH.GetGlobalVar<string>("rocklistDeckConnection", false);
        if (String.IsNullOrEmpty(connection)) return false;
        string suffix = "-" + connection;
        string button, link;
        if (!CPH.TryGetArg("sdButtonId", out button) || String.IsNullOrEmpty(button) ||
            button.Length <= prefix.Length + suffix.Length || !button.StartsWith(prefix, StringComparison.Ordinal) ||
            !button.EndsWith(suffix, StringComparison.Ordinal) ||
            !CPH.TryGetArg("endpointUrl", out link)) return false;

        string key = button.Substring(prefix.Length, button.Length - prefix.Length - suffix.Length);
        string snapshot = CPH.GetGlobalVar<string>("rocklistLiveSnapshot", false);
        if (String.IsNullOrEmpty(snapshot)) return true;
        var json = new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue };
        var data = json.Deserialize<Dictionary<string, object>>(snapshot);
        object value;
        var keys = data.TryGetValue("keyStates", out value) ? value as Dictionary<string, object> : null;
        var state = keys != null && keys.TryGetValue(key, out value) ? value as Dictionary<string, object> : null;
        if (state == null || !state.TryGetValue("enabled", out value) || !Object.Equals(value,true)) return true;

        Uri url;
        if (!Uri.TryCreate(link,UriKind.Absolute,out url) || url.Scheme != Uri.UriSchemeHttps ||
            !url.AbsolutePath.StartsWith("/api/integrations/streamdeck/endpoints/",StringComparison.Ordinal)) return false;
        try
        {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Method = "POST";
            request.ContentLength = 0;
            request.Timeout = 10000;
            request.AllowAutoRedirect = false;
            using (var response = (HttpWebResponse)request.GetResponse())
            {
                if ((int)response.StatusCode != 200) throw new InvalidDataException();
                if (key == "current-chart" || key == "next-chart")
                {
                    using (var reader = new StreamReader(response.GetResponseStream()))
                    {
                        var result = json.Deserialize<Dictionary<string, object>>(reader.ReadToEnd());
                        Uri chart;
                        if (!result.TryGetValue("url", out value) || !Uri.TryCreate(value as string, UriKind.Absolute, out chart) ||
                            chart.Scheme != "https" || chart.Host != "ignition4.customsforge.com" || !chart.IsDefaultPort ||
                            chart.UserInfo.Length != 0 || !System.Text.RegularExpressions.Regex.IsMatch(chart.AbsolutePath, @"^/cdlc/[0-9]+/?$"))
                            throw new InvalidDataException();
                        Process.Start(new ProcessStartInfo(chart.AbsoluteUri){ UseShellExecute = true });
                    }
                }
            }
            return true;
        }
        catch (Exception e)
        {
            CPH.LogWarn("RockList key failed: " + key + " (" + e.GetType().Name + ")");
            CPH.StreamDeckShowAlert(button);
            return false;
        }
    }
}
