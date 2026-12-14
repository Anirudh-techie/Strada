using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Godot;

// Store both saves in Godot's per-user data directory, outside every export.
// The old file stays readable until the complete replacement is on disk.
internal static class LocalSave
{
    static readonly JsonSerializerOptions Format=new(){WriteIndented=true};
    public static T Load<T>(string file,Func<T,bool> valid,out bool recovered,out bool failed) where T:class{
        recovered=failed=false;
        foreach(string path in new[]{file,file+".bak"}){
            if(!File.Exists(path))continue;
            try{
                var value=JsonSerializer.Deserialize<T>(File.ReadAllText(path));
                if(value!=null&&valid(value)){recovered=path!=file;failed=false;return value;}
            }catch(Exception e) when(e is IOException or UnauthorizedAccessException or JsonException){}
            failed=true;
        }
        return null;
    }
    public static bool Store<T>(string path,T data,bool preserveBackup=false){
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using(var fs=new FileStream(tmp,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None)){
                JsonSerializer.Serialize(fs,data,Format);
                fs.Flush(true);
            }
            if(File.Exists(path))File.Replace(tmp,path,preserveBackup?null:path+".bak");
            else File.Move(tmp,path);
            return true;
        }catch(Exception ex) when(ex is IOException or UnauthorizedAccessException){
            try{File.Delete(tmp);}catch(IOException){}catch(UnauthorizedAccessException){}
            return false;
        }
    }
}

internal sealed record DriverOptions
{
    public string Car{get;init;}="rs";
    public int Camera{get;init;}
    public float Sensitivity{get;init;}=1;
    public float Smoothing{get;init;}=.074f;
    public bool Automatic{get;init;}=true;
    public bool Abs{get;init;}=true;
    public bool Traction{get;init;}=true;
    public bool Stability{get;init;}=true;
    public bool NeutralCatch{get;init;}=true;
    public int Haptics{get;init;}=2;
    public bool TyreDisplay{get;init;}
    public bool WheelControl{get;init;}=true;
    public bool LightClicks{get;init;}
    public int Resistance{get;init;}=6;
    public bool ThumbPanel{get;init;}
    public bool Finish{get;init;}=true;
    public bool Inertia{get;init;}=true;
    public bool HideHud{get;init;}
    public bool Fullscreen{get;init;}=true;
    public bool VSync{get;init;}
    public bool Timed{get;init;}
    public bool ShowGhost{get;init;}=true;
    public bool Valid()=>Array.IndexOf(Fleet.Codes,Car)>=0&&Camera is >=0 and <=2
        &&Sensitivity is >=.2f and <=3f&&Smoothing is >=.022f and <=.36f
        &&Haptics is >=0 and <=2&&Resistance is >=2 and <=15;
}

public partial class Passo
{
    DriverOptions prefs=new();
    string prefsFile,profileCheck;
    bool unsaved,recoveredSettings,saveWarning;
    long saveAfter;
    Task<bool> saving;
    bool ProfileTest=>profileCheck!=null;
    int LoadDriver(){
        // Tests use isolated files. Ordinary benchmarks always start from defaults.
        if(verify)profileCheck=Array.Find(args,x=>x.StartsWith("--profile-check="));
        if(!bench&&!scout||ProfileTest){
            prefsFile=ProfileTest?Path.Combine(path,"test-driver-v1.json"):ProjectSettings.GlobalizePath("user://driver-v1.json");
            prefs=LocalSave.Load<DriverOptions>(prefsFile,p=>p.Valid(),out recoveredSettings,out bool failed)??new();
            if(failed)GD.PushWarning("Strada could not read driver settings. Using defaults.");
            if(recoveredSettings)GD.Print("Recovered driver settings from backup");
            sensitivity=prefs.Sensitivity;controls.Smoothing=prefs.Smoothing;
            controls.Auto=prefs.Automatic?1:0;controls.Tc=prefs.Traction?1:0;
            controls.Abs=prefs.Abs?1:0;controls.Stability=prefs.Stability?1:0;
            pedals.Catch=prefs.NeutralCatch;feedback.Mode=prefs.Haptics;
            force.Configure(prefs.WheelControl,prefs.LightClicks,prefs.Resistance,prefs.ThumbPanel);
            noHud=prefs.HideHud;
            camera=Array.Exists(args,x=>x=="--inside")?2:prefs.Camera;
            if(!bench&&DisplayServer.GetName()!="headless"){
                if(!prefs.Fullscreen)DisplayServer.WindowSetMode(DisplayServer.WindowMode.Windowed);
                DisplayServer.WindowSetVsyncMode(prefs.VSync?DisplayServer.VSyncMode.Enabled:DisplayServer.VSyncMode.Disabled);
            }
        }
        return Array.Exists(args,x=>x.StartsWith("--car="))?Fleet.Parse(args):Array.IndexOf(Fleet.Codes,prefs.Car);
    }
    // Only explicit driver actions update preferences. Device failures, preview
    // overlays and one-off shortcut overrides must not become saved choices.
    void Remember(DriverOptions next){
        if(prefsFile==null||prefs==next)return;
        prefs=next;unsaved=true;saveAfter=System.Environment.TickCount64+300;
    }
    void SaveDriver(bool flush=false){
        if(prefsFile==null)return;
        if(saving!=null){
            if(!flush&&!saving.IsCompleted)return;
            bool ok=saving.GetAwaiter().GetResult();saving=null;
            if(ok){recoveredSettings=false;saveWarning=false;}
            else{
                unsaved=true;saveAfter=System.Environment.TickCount64+3000;
                if(!saveWarning){saveWarning=true;Alert("Settings could not be saved    ·    Retrying");}
            }
        }
        if(!unsaved)return;
        if(flush){
            unsaved=!LocalSave.Store(prefsFile,prefs,recoveredSettings);
            if(unsaved)GD.PushWarning("Strada driver settings could not be saved.");
            else recoveredSettings=false;
        }else if(System.Environment.TickCount64>=saveAfter){
            var snapshot=prefs;bool keep=recoveredSettings;
            unsaved=false;saving=Task.Run(()=>LocalSave.Store(prefsFile,snapshot,keep));
        }
    }
    void SaveSession(){
        SaveDriver(true);
        attack?.Save();
    }
}
