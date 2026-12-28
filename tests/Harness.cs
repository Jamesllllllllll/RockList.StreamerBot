// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Linq;

// Reproduce the primitive dictionary/list shapes of .NET Framework's serializer.
namespace System.Web.Script.Serialization
{
    public class JavaScriptSerializer
    {
        public int MaxJsonLength { get; set; }
        public T Deserialize<T>(string json) => (T)Read(JsonDocument.Parse(json).RootElement);
        private object Read(JsonElement item) => item.ValueKind switch {
            JsonValueKind.Object => item.EnumerateObject().ToDictionary(p => p.Name, p => Read(p.Value)),
            JsonValueKind.Array => item.EnumerateArray().Select(Read).ToList(),
            JsonValueKind.String => item.GetString(),
            JsonValueKind.Number when item.TryGetInt32(out int value) => value,
            JsonValueKind.Number => item.GetDecimal(),
            JsonValueKind.True => true, JsonValueKind.False => false, _ => null
        };
    }
}

public class Host
{
    public Host CPH => this;
    public Dictionary<string,object> globals = new();
    public List<string> events = new();
    public HashSet<string> registered = new();
    public Dictionary<string,object> args;
    public string frame, hello, type = "WebsocketClientMessage";
    public string GetEventType() => type;
    public bool TryGetArg(string key, out string value) { value=frame; return key=="message"; }
    public bool TryGetArg(string key, out int index) { index=2; return key=="wsIdx"; }
    public void WebsocketSend(string sent, int index) { if(index==2) hello=sent; }
    public void SetGlobalVar(string key, object value, bool persist) { Check(!persist); globals[key]=value; }
    public void UnsetGlobalVar(string key, bool persist) { Check(!persist); globals.Remove(key); }
    public bool RegisterCustomTrigger(string label, string name, string[] path) => registered.Add(name);
    public void TriggerCodeEvent(string name, Dictionary<string,object> values) {
        Check(registered.Contains(name)); events.Add(name); args=values;
    }

    public static void Check(bool ok) { if(!ok) throw new Exception("Unexpected result"); }
    public static void Main() {
        var g=new Gameplay();
        g.Init();
        g.type="WebsocketClientOpen";
        Check(g.Execute() && g.hello.Contains("version"));
        g.type="WebsocketClientMessage";
        g.frame="""{"type":"gameplay","version":1,"sequence":1,"state":{"rlSection":"Verse","ignored":1},"events":[]}""";
        Check(g.Execute() && g.events.Count==0 && g.globals.Count==1);
        g.frame="""{"type":"gameplay","version":1,"sequence":2,"state":{},"test":true,"events":[{"name":"SoloStarted","rlSection":"Solo 1"},{"name":"Unknown"}]}""";
        Check(g.Execute() && (bool)g.args["rlTest"] && g.events.Single()=="RockList.SoloStarted");
        Check((string)g.globals["rlSection"]=="Verse" && !g.Execute());
        g.frame="""{"type":"gameplay","version":1,"sequence":3,"state":{},"events":[{"name":"SongEnded","rlAccuracy":99.99}]}""";
        Check(g.Execute() && g.globals.Count==0 && (decimal)g.args["rlAccuracy"]==99.99m);
        var p=new Playlist();
        p.Init();
        p.frame="""{"type":"snapshot","version":1,"settings":{"requestsEnabled":true},"playback":{},"items":[]}""";
        Check(p.Execute() && p.events.Count==0);
        p.frame="""{"type":"snapshot","version":1,"settings":{"requestsEnabled":false},"playback":{"nextSongTitle":"Test"},"items":[{"id":"1","status":"queued","requestKind":"vip"}]}""";
        Check(p.Execute() && p.Execute() && p.events.SequenceEqual(new[]{"RockList.RequestAdded","RockList.VIPRequestAdded","RockList.RequestsClosed"}));
        p.frame=p.frame.Replace("\"vip\"","\"vip\",\"isBumped\":true");
        Check(p.Execute() && p.events.Last()=="RockList.RequestBumped");
        p.frame=p.frame.Replace("queued","current");
        Check(p.Execute() && p.events.Last()=="RockList.QueueEmpty" && (bool)p.globals["rlIsVIP"]);
        p.type="WebsocketClientClose";
        Check(p.Execute() && p.globals.Count==0);
        p.type="WebsocketClientMessage";
        p.events.Clear();
        Check(p.Execute() && p.events.Count==0);
        p.frame="bad";
        Check(!p.Execute());
        Console.WriteLine($"Passed import, event and reconnect checks for {g.registered.Count + p.registered.Count} registered triggers.");
    }
}
