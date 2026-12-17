using System.Reflection;
using UnityEngine;
using TMPro;

static class Test
{
    static void Call(object obj, string name, params object[] args) => obj.GetType().GetMethod(name, BindingFlags.NonPublic | BindingFlags.Instance)!.Invoke(obj, args);
    static void Check(bool value, string message) { if (!value) throw new Exception(message); }
    static void Main()
    {
        var p = new PlayerHealth { HealthText = new TMP_Text() };
        Call(p, "Start");
        Check(!p.HealthText.enabled, "legacy TMP must be disabled");
        GUI.labels.Clear(); Call(p, "OnGUI");
        Check(GUI.labels.Contains("Health: 3"), "HUD displays initial health");
        Call(p, "OnTriggerEnter", new Collider("Enemy"));
        GUI.labels.Clear(); Call(p, "OnGUI");
        Check(GUI.labels.Contains("Health: 2"), "HUD displays damage");
        Call(p, "OnTriggerEnter", new Collider("Healthpack"));
        GUI.labels.Clear(); Call(p, "OnGUI");
        Check(GUI.labels.Contains("Health: 3"), "HUD displays healing");
        var q = new PlayerHealth(); Call(q, "Start");
        Call(q, "OnTriggerEnter", new Collider("Enemy"));
        GUI.labels.Clear(); Call(q, "OnGUI");
        Check(GUI.labels.Contains("Health: 2"), "HUD works without legacy TMP");
        Console.WriteLine("Health HUD behavior passed");
    }
}
namespace TMPro { public class TMP_Text { public bool enabled = true; public string text = ""; } }
namespace UnityEngine
{
    public class MonoBehaviour { protected static void Destroy(object o) {} }
    public class GameObject { }
    public class Collider { string tag; public GameObject gameObject = new(); public Collider(string t) { tag=t; } public bool CompareTag(string s) => tag==s; public T GetComponentInParent<T>() where T:class => null; }
    public enum CursorLockMode { None, Locked }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public static class Time { public static float timeScale; }
    public static class Screen { public static int width=1280, height=720; }
    public enum TextAnchor { MiddleCenter, MiddleLeft }
    public struct Color { public Color(float r,float g,float b,float a=1) {} public static Color white => new(); }
    public struct Rect { public float x,y,width,height; public Rect(float x,float y,float w,float h) { this.x=x;this.y=y;width=w;height=h; } }
    public class GUIStyleState { public Color textColor; }
    public class GUIStyle { public GUIStyle(GUIStyle x) {} public TextAnchor alignment; public int fontSize; public GUIStyleState normal = new(); public Vector2 CalcSize(GUIContent c) => new() { x=c.text.Length*10 }; }
    public struct Vector2 { public float x,y; }
    public class GUIContent { public string text; public GUIContent(string s) { text=s; } }
    public class GUISkin { public GUIStyle label = new(null), button = new(null); }
    public class Texture2D { public static Texture2D whiteTexture = new(); }
    public static class GUI { public static GUISkin skin = new(); public static Color color; public static System.Collections.Generic.List<string> labels = new(); public static void Box(Rect r,string s) {} public static void Label(Rect r,string s,GUIStyle style) { labels.Add(s); } public static bool Button(Rect r,string s,GUIStyle style) => false; public static void DrawTexture(Rect r,Texture2D t) {} }
    public static class Mathf { public static float Min(float a,float b)=>Math.Min(a,b); public static float Max(float a,float b)=>Math.Max(a,b); public static float Clamp(float v,float a,float b)=>Math.Clamp(v,a,b); public static int Clamp(int v,int a,int b)=>Math.Clamp(v,a,b); public static int RoundToInt(float v)=>(int)Math.Round(v); }
}
namespace UnityEngine.SceneManagement { public struct Scene { public int buildIndex; public string path; } public static class SceneManager { public static Scene GetActiveScene()=>new(); public static void LoadScene(int i) {} } }
class WaveEnemy { public GameObject gameObject = new(); public bool TryContact()=>true; public void ReportContact(bool b) {} }
class SpikeHazard { }
class WaveDirector { public static WaveDirector Instance; public void PlayerDied() {} }
class WaveProgress { public static string FormatDuration(float f)=>""; }
