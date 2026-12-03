using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using RagnarokCompanion.Models;
namespace RagnarokCompanion.Services;
public sealed class ZenyFarmService
{
 public const string Source="https://farmland.net.br/wiki/index.php?title=Farm_de_Zeny&oldid=6116";
 public const int AccountQuota=400,AccountLimit=3;
 public static readonly ZenyFarmMap[] Maps={new("topaz","Fábrica de Brinquedos","Topázio",1500,0,0,""),new("aquamarine","Pirâmide de Morocc","Aquamarina",2500,2,30000,"2× Selo da Vila Poring"),new("jade","Campo de Audumbla","Jade",4000,4,60000,"2× Selo de Memórias de Sarah"),new("sapphire","Túnel Submarino","Safira",6000,6,100000,"2× Selo Palácio das Mágoas"),new("ruby","Vulcão de Thor","Rubi",8000,8,150000,"2× Selo de Nidhog"),new("diamond","Laboratório de Verus","Diamante",11000,10,200000,"2× Selo do Espaço Infinito")};
 readonly PersistenceService store;readonly Func<TimeZoneInfo> zone;
 public ZenyFarmState State {get;}
 public ZenyFarmService(PersistenceService store,Func<TimeZoneInfo>? zone=null){this.store=store;this.zone=zone??(()=>SpotlightRotationService.ServerZone);State=store.Load<ZenyFarmState>("farm-zeny.json");State.Accounts??=new();State.History??=new();State.Accounts=State.Accounts.Take(AccountLimit).ToList();while(State.Accounts.Count<AccountLimit)State.Accounts.Add(new(){Name="Conta "+(State.Accounts.Count+1)});foreach(var a in State.Accounts){a.Spheres??=new();a.PaidMaps??=new();a.Rebirths=Math.Max(0,a.Rebirths);a.GearScore=Math.Max(0,a.GearScore);int remaining=AccountQuota;foreach(var map in Maps){int n=Math.Clamp(a.Spheres.GetValueOrDefault(map.Id),0,remaining);a.Spheres[map.Id]=n;remaining-=n;}}}
 public static string Cycle(DateTimeOffset now,TimeZoneInfo zone)=>TimeZoneInfo.ConvertTime(now,zone).DateTime.AddHours(-21).ToString("yyyy-MM-dd",CultureInfo.InvariantCulture);
 public DateTimeOffset NextReset(DateTimeOffset now){var z=zone();var local=TimeZoneInfo.ConvertTime(now,z).DateTime;var next=DateTime.SpecifyKind(local.Date.AddHours(21),DateTimeKind.Unspecified);if(local>=next)next=next.AddDays(1);return new DateTimeOffset(next,z.GetUtcOffset(next)).ToUniversalTime();}
 public bool EnsureCycle(DateTimeOffset now){string key=Cycle(now,zone());if(State.Cycle==key||string.CompareOrdinal(key,State.Cycle)<0)return false;var before=JsonSerializer.Serialize(State);try{if(State.Cycle.Length>0)State.History.Add(new(){Cycle=State.Cycle,Accounts=JsonSerializer.Deserialize<System.Collections.Generic.List<ZenyFarmAccount>>(JsonSerializer.Serialize(State.Accounts))!});foreach(var a in State.Accounts){a.Spheres.Clear();a.PaidMaps.Clear();a.Entered=false;}State.Cycle=key;Save();return true;}catch{var prior=JsonSerializer.Deserialize<ZenyFarmState>(before)!;for(int i=0;i<State.Accounts.Count;i++){State.Accounts[i].Spheres=prior.Accounts[i].Spheres;State.Accounts[i].PaidMaps=prior.Accounts[i].PaidMaps;State.Accounts[i].Entered=prior.Accounts[i].Entered;}State.Cycle=prior.Cycle;State.History=prior.History;throw;}}
 public int Total(ZenyFarmAccount a)=>Maps.Sum(m=>a.Spheres.GetValueOrDefault(m.Id));
 public long Value(ZenyFarmAccount a)=>Maps.Sum(m=>(long)a.Spheres.GetValueOrDefault(m.Id)*m.Value);
 public bool Eligible(ZenyFarmAccount a,ZenyFarmMap m)=>a.Rebirths>=m.Rebirths&&(m.GearScore==0||a.GearScore>m.GearScore);
 public void Save()=>store.Save("farm-zeny.json",State);
 public void Enter(ZenyFarmAccount a,ZenyFarmMap m,DateTimeOffset now){EnsureCycle(now);Check(a,m);bool prior=a.Entered;a.Entered=true;try{Save();}catch{a.Entered=prior;throw;}}
 void Check(ZenyFarmAccount a,ZenyFarmMap m){if(!State.Accounts.Contains(a))throw new InvalidOperationException("Conta inválida.");if(!Eligible(a,m))throw new InvalidOperationException("Informe renascimentos e GearScore suficientes para este mapa.");if(m.Seal.Length>0&&!a.PaidMaps.Contains(m.Id))throw new InvalidOperationException("Marque o pagamento dos selos deste mapa no ciclo atual.");}
 public void Adjust(ZenyFarmAccount a,ZenyFarmMap m,int change,DateTimeOffset now){EnsureCycle(now);if(!State.Accounts.Contains(a))throw new InvalidOperationException("Conta inválida.");int before=a.Spheres.GetValueOrDefault(m.Id);long next=(long)before+change;if(next<0||next>AccountQuota||Total(a)+change>AccountQuota)throw new InvalidOperationException("A cota é de 400 esferas por conta, somando todos os mapas.");if(change>0)Check(a,m);bool entered=a.Entered;a.Spheres[m.Id]=(int)next;if(change>0)a.Entered=true;try{Save();}catch{a.Spheres[m.Id]=before;a.Entered=entered;throw;}}
}
