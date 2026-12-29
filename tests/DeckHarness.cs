// SPDX-License-Identifier: GPL-3.0-only
using System;
using System.Collections.Generic;

public class FakeHost
{
    public FakeHost CPH { get { return this; } }
    private static Dictionary<string,object> globals = new Dictionary<string,object>();
    private static Dictionary<string,string> inputs = new Dictionary<string,string>();
    private static Dictionary<string,string> faces = new Dictionary<string,string>();
    private static string type;
    private static int posts, draws;
    private static bool connected;
    private static Deck6 draw = new Deck6();
    public static void Check(bool value) { if(!value) throw new Exception("Deck check failed"); }
    public string GetEventType() { return type; }
    public bool TryGetArg(string name, out string value) { return inputs.TryGetValue(name,out value); }
    public bool TryGetArg(string name, out int index) { index=4; return name=="wsIdx"; }
    public T GetGlobalVar<T>(string key, bool persist) { return globals.ContainsKey(key)?(T)globals[key]:default(T); }
    public void SetGlobalVar(string key, object value, bool persist) { globals[key]=value; }
    public void UnsetGlobalVar(string key, bool persist) { globals.Remove(key); }
    public void RunAction(string name,bool now) { if(name=="RockList - Draw playlist keys") Check(draw.Execute()); }
    public void StreamDeckSetTitle(string button,string title) {}
    public void StreamDeckSetBackgroundUrl(string button,string image) { Check(image.Length>100); faces[button]=image; draws++; }
    public void StreamDeckShowAlert(string button) {}
    public void LogWarn(string message) {}
    public bool WebsocketIsConnected(int index) { Check(index==4); return connected; }
    public void WebsocketConnect(int index) { Check(index==4); connected=true; }
    public void WebsocketDisconnect(int index) { Check(index==4); connected=false; }
    public bool ObsIsConnected(int index) { return false; }
    public string ObsSendRaw(string method,string data,int index) { throw new Exception(); }
    public static object NoNetwork(Uri url) { posts++; throw new System.Net.WebException(); }

    public static void Main()
    {
        const string id="11111111-1111-4111-a111-111111111111";
        const string button="rocklist-requests-"+id;
        var receiver=new Deck0();
        var follow=new Deck1();
        var press=new Deck5();
        connected=true;
        globals["rocklistLiveClientIndex"]="8";
        Check(follow.Execute() && connected);
        type="WebsocketClientOpen";
        Check(receiver.Execute() && draws==0);
        type="WebsocketClientMessage";
        inputs["message"]=@"{""type"":""snapshot"",""version"":1,""connectionId"":"""+id+@""",""settings"":{""requestsEnabled"":true},""keyStates"":{""requests"":{""enabled"":true}}}";
        Check(receiver.Execute() && faces.ContainsKey(button) && faces.Count==17);
        string first=faces[button];
        Check(receiver.Execute() && draws==17);
        inputs["sdButtonId"]=button;
        inputs["endpointUrl"]="https://example.invalid/api/integrations/streamdeck/endpoints/test";
        Check(!press.Execute() && posts==1);
        inputs["sdButtonId"]=button.Replace("111","222");
        Check(!press.Execute() && posts==1);
        inputs["message"]=inputs["message"].Replace("true","false");
        Check(receiver.Execute() && faces[button]!=first);
        inputs["sdButtonId"]=button;
        Check(press.Execute() && posts==1);
        type="StreamDeckConnected";
        int before=draws;
        Check(receiver.Execute() && draws==before+17);
        Check(follow.Execute() && !connected);
        type="WebsocketClientClose";
        Check(receiver.Execute() && !globals.ContainsKey("rocklistLiveSnapshot"));
        Check(press.Execute() && posts==1);
        Console.WriteLine("Passed all 17 key faces, redraw, binding, offline and OBS isolation checks.");
    }
}
