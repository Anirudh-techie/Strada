using System;
using Godot;

public static class Fleet
{
    public static readonly string[] Codes=["rs","r35","c7","nsx","c110"];
    public static readonly string[] Titles=["Porsche 911 GT3 RS","Nissan GT-R  R35","Corvette Stingray  C7","Honda NSX  NA1","Skyline GT-R  C110"];
    public static readonly string[] Engines=["4.0   F6   /   7 PDK","3.8   V6 TT   /   6 DCT","6.2   V8   /   7 MT","3.0   V6   /   5 MT","2.0   I6   /   5 MT"];
    public static readonly string[] Paint=["ffc012","d7101e","1387ce","f4f1e9","9ca9ad"];
    public static int Id {get;private set;}
    public static bool RightHand=>Id is 3 or 4;
    public static bool Original=>Id==0;
    public static string Name=>Titles[Id];
    public static string Code=>Codes[Id];
    public static float Limit=>Dynamics.Shape[6];
    public static float Idle=>Dynamics.Shape[7];
    public static float Nose=>Dynamics.Shape[9];
    public static float Tail=>Dynamics.Shape[10];
    public static int Parse(string[] args){
        foreach(var arg in args)if(arg.StartsWith("--car=")){
            int i=Array.IndexOf(Codes,arg.Substring(6).ToLowerInvariant());
            if(i>=0)return i;
            GD.PushWarning("Unknown car option "+arg);
        }
        return 0;
    }
    public static void Activate(int i){
        Dynamics.Select(i);
        Id=i;
        GD.Print("Car ",Code,"   ",Name,"   ",Engines[i],"    wheelbase ",Dynamics.Front+Dynamics.Back);
    }
}
