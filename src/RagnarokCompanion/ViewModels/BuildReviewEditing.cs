using System;
using System.Threading.Tasks;
using System.Windows.Input;
using RagnarokCompanion.Services;
namespace RagnarokCompanion.ViewModels;
public sealed partial class BuildViewModel
{
 bool moderationEditor;
 public bool IsPersonalEditor=>!moderationEditor;
 BuildViewModel? reviewEditor;
 public BuildViewModel? ReviewEditor=>reviewEditor;
 public bool IsReviewEditing=>reviewEditor!=null&&IsAdmin;
 public string ReviewCreator=>ReviewPreview?.PreviewAuthor??"Autor não informado";
 void ClearReviewEditor(){reviewEditor?.Dispose();reviewEditor=null;Changed(nameof(ReviewEditor));Changed(nameof(IsReviewEditing));}
 public ICommand EditReviewCommand=>new RelayCommand(_=>{
  if(Busy||!IsAdmin||SelectedSubmission is not {HasContent:true,Issue:""} row)return;
  ClearReviewEditor();reviewEditor=Preview(row.Build);reviewEditor.readOnlyPreview=false;reviewEditor.moderationEditor=true;
  Changed(nameof(ReviewEditor));Changed(nameof(IsReviewEditing));
 });
 public ICommand CancelReviewEditCommand=>new RelayCommand(_=>{if(!Busy)ClearReviewEditor();});
 public ICommand SaveReviewEditsCommand=>new RelayCommand(async _=>await SaveReviewEdits());
 async Task SaveReviewEdits(){
  if(Busy||!IsAdmin||SelectedSubmission is not {} row||reviewEditor is not {} editor||editor.IsSlotEditorOpen||community is not FirestoreBuildGateway gateway)return;
  if(!FirebaseOnline){Tell("Conecte-se para salvar as alterações na solicitação.");return;}
  string notes=AdminNotes,reason=ModerationReason;Busy=true;
  try{var fresh=await gateway.SaveSubmissionEdits(row,editor.Document,cancellation.Token);int index=PendingBuilds.IndexOf(row);if(index>=0)PendingBuilds[index]=fresh;SelectedSubmission=fresh;AdminNotes=notes;ModerationReason=reason;Tell("Alterações salvas. Criador original preservado. Revise novamente antes de aprovar.");}
  catch(Exception e){Tell("Não foi possível confirmar o salvamento. Se a solicitação mudou, atualize a fila. "+e.Message);}
  finally{Busy=false;}
 }
}
