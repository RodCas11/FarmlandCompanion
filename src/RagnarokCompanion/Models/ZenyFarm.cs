using System.Collections.Generic;
namespace RagnarokCompanion.Models;
public sealed record ZenyFarmMap(string Id,string Name,string Sphere,int Value,int Rebirths,int GearScore,string Seal);
public sealed class ZenyFarmAccount {public string Name {get;set;}="";public int Rebirths {get;set;}public int GearScore {get;set;}public bool Entered {get;set;}public Dictionary<string,int> Spheres {get;set;}=new();public HashSet<string> PaidMaps {get;set;}=new();}
public sealed class ZenyFarmDay {public string Cycle {get;set;}="";public List<ZenyFarmAccount> Accounts {get;set;}=new();}
public sealed class ZenyFarmState {public string Cycle {get;set;}="";public List<ZenyFarmAccount> Accounts {get;set;}=new();public List<ZenyFarmDay> History {get;set;}=new();}
