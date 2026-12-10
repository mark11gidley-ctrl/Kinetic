// Test-only adapters: exercise real sockets and transport code without Unity.
// These do NOT validate Unity JsonUtility, frame timing or engine APIs.
namespace UnityEngine
{
    public struct Vector2{public float x,y;}
    public struct Vector3{public float x,y,z;}
    public static class Time{static readonly System.Diagnostics.Stopwatch Clock=System.Diagnostics.Stopwatch.StartNew();public static float unscaledTime=>(float)Clock.Elapsed.TotalSeconds;}
    public static class JsonUtility
    {
        static readonly System.Text.Json.JsonSerializerOptions Options=new(){IncludeFields=true};
        public static string ToJson<T>(T value)=>System.Text.Json.JsonSerializer.Serialize(value,Options);
        public static T FromJson<T>(string value){try{return System.Text.Json.JsonSerializer.Deserialize<T>(value,Options);}catch(System.Text.Json.JsonException error){throw new System.ArgumentException("Invalid JSON",error);}}
    }
}
