using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows.Input;
using RagnarokCompanion.Models;
using RagnarokCompanion.Services;
namespace RagnarokCompanion.ViewModels;
public sealed class ZenyFarmAccountRow:Observable
{
 readonly ZenyFarmViewModel owner;public ZenyFarmAccount Model {get;}public ZenyFarmAccountRow(ZenyFarmAccount model,ZenyFarmViewModel owner){Model=model;this.owner=owner;}
 public string Name {get=>Model.Name;set{Model.Name=(value??"").Trim();if(Model.Name.Length>40)Model.Name=Model.Name[..40];Changed();owner.ProfileChanged();}}
 public int Rebirths {get=>Model.Rebirths;set{if(value<0)throw new ArgumentOutOfRangeException();Model.Rebirths=value;Changed();owner.ProfileChanged();}}
 public int GearScore {get=>Model.GearScore;set{if(value<0)throw new ArgumentOutOfRangeException();Model.GearScore=value;Changed();owner.ProfileChanged();}}
}
public sealed class ZenyFarmMapRow:Observable
{
 readonly ZenyFarmViewModel owner;public ZenyFarmMap Map {get;}public ZenyFarmMapRow(ZenyFarmMap map,ZenyFarmViewModel owner){Map=map;this.owner=owner;AddCommand=new RelayCommand(_=>owner.Adjust(this,1));RemoveCommand=new RelayCommand(_=>owner.Adjust(this,-1));EnterCommand=new RelayCommand(_=>owner.Enter(this));}
 public string Name=>Map.Name;public string Sphere=>"Esfera de "+Map.Sphere+" · "+Map.Value.ToString("N0",CultureInfo.GetCultureInfo("pt-BR"))+" Zeny";
 public string Requirements=>Map.GearScore==0?"Entrada livre":$"{Map.Rebirths} renascimentos · GearScore > {Map.GearScore:N0}";
 public string Seal=>Map.Seal;public bool HasCost=>Map.Seal.Length>0;public bool Eligible=>owner.Service.Eligible(owner.SelectedAccount.Model,Map);public string Status=>Eligible?"Requisitos atendidos":"Requisitos não atingidos";public string Color=>Eligible?"#6CD9A5":"#FFB767";
 public string Count=>owner.SelectedAccount.Model.Spheres.GetValueOrDefault(Map.Id)+" esferas";
 public bool Paid {get=>owner.SelectedAccount.Model.PaidMaps.Contains(Map.Id);set{owner.EnsureCurrentCycle();if(value)owner.SelectedAccount.Model.PaidMaps.Add(Map.Id);else owner.SelectedAccount.Model.PaidMaps.Remove(Map.Id);owner.ProfileChanged();Changed();}}
 int amount=1;public int Amount {get=>amount;set{if(value<1||value>400)throw new ArgumentOutOfRangeException();amount=value;Changed();}}
 public ICommand AddCommand {get;}public ICommand RemoveCommand {get;}public ICommand EnterCommand {get;}
 public void Refresh(){foreach(var name in new[]{nameof(Eligible),nameof(Status),nameof(Color),nameof(Count),nameof(Paid)})Changed(name);}
}
public sealed class ZenyFarmViewModel:Observable
{
 readonly Func<DateTimeOffset> clock;readonly Func<TimeZoneInfo> zone;public ZenyFarmService Service {get;}public ObservableCollection<ZenyFarmAccountRow> Accounts {get;}=new();public ObservableCollection<ZenyFarmMapRow> Maps {get;}=new();ZenyFarmAccountRow selected=null!;
 public ZenyFarmAccountRow SelectedAccount {get=>selected;set{if(value==null||selected==value)return;selected=value;Changed();Refresh();}}
 public string Message {get;private set;}="Registro manual por conta; o Companion não lê o jogo. Informe o personagem que está usando para verificar os requisitos.";
 public string Quota=>$"{Service.Total(selected.Model)}/400 esferas";public double Progress=>Service.Total(selected.Model)/4d;
 public string Income=>Service.Value(selected.Model).ToString("N0",CultureInfo.GetCultureInfo("pt-BR"))+" Zeny · valor base, sem Superfaturar";
 public string Summary=>$"{Quota} · {Service.Value(selected.Model):N0} Zeny";
 public string Computer=>$"{Service.State.Accounts.Count(a=>a.Entered)}/3 contas registradas neste ciclo · {Service.State.Accounts.Sum(a=>Service.Total(a))}/1200 esferas";
 public string ResetCountdown {get{var now=clock();var t=Service.NextReset(now)-now;return $"Reset às 21h do servidor · {(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";}}
 public string Zone=>"Fuso: "+zone().Id;
 public ICommand WikiCommand {get;}public ICommand BrowseCommand {get;}
 public ZenyFarmViewModel(PersistenceService store,Func<TimeZoneInfo>? zone=null,Func<DateTimeOffset>? clock=null,Action? browse=null){this.clock=clock??(()=>DateTimeOffset.UtcNow);this.zone=zone??(()=>SpotlightRotationService.ServerZone);Service=new(store,this.zone);Service.EnsureCycle(this.clock());foreach(var a in Service.State.Accounts)Accounts.Add(new(a,this));SelectedAccount=Accounts[0];foreach(var m in ZenyFarmService.Maps)Maps.Add(new(m,this));WikiCommand=new RelayCommand(_=>Process.Start(new ProcessStartInfo("https://farmland.net.br/wiki/index.php/Farm_de_Zeny"){UseShellExecute=true}));BrowseCommand=new RelayCommand(_=>browse?.Invoke());}
 public void EnsureCurrentCycle(){Service.EnsureCycle(clock());}
 public void ProfileChanged(){try{EnsureCurrentCycle();Service.Save();Refresh();}catch{Tell("Não foi possível salvar o registro local.");}}
 public void Adjust(ZenyFarmMapRow map,int direction){try{Service.Adjust(selected.Model,map.Map,map.Amount*direction,clock());Refresh();Tell("Contagem atualizada. O valor exibido é uma estimativa de venda base.");}catch(Exception e){Refresh();Tell(e.Message);}}
 public void Enter(ZenyFarmMapRow map){try{Service.Enter(selected.Model,map.Map,clock());Refresh();Tell("Entrada registrada. Sair do mapa não devolve a vaga da conta neste ciclo.");}catch(Exception e){Refresh();Tell(e.Message);}}
 void Tell(string text){Message=text;Changed(nameof(Message));}
 public void Tick(){try{if(Service.EnsureCycle(clock())){Refresh();Tell("Novo ciclo iniciado às 21h. O registro anterior foi preservado no histórico local.");}Changed(nameof(ResetCountdown));Changed(nameof(Zone));}catch{Tell("Não foi possível atualizar o ciclo. Verifique a pasta de dados.");}}
 void Refresh(){foreach(var row in Maps)row.Refresh();foreach(var name in new[]{nameof(Quota),nameof(Progress),nameof(Income),nameof(Summary),nameof(Computer),nameof(ResetCountdown)})Changed(name);}
}
