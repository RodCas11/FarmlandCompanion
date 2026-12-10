using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using RagnarokCompanion.ViewModels;
namespace RagnarokCompanion.Views;
public partial class BuildReviewEditorView:UserControl
{
 public BuildReviewEditorView(){InitializeComponent();}
 static bool Invalid(DependencyObject root){if(Validation.GetHasError(root))return true;for(int i=0;i<VisualTreeHelper.GetChildrenCount(root);i++)if(Invalid(VisualTreeHelper.GetChild(root,i)))return true;return false;}
 void SaveClick(object sender,RoutedEventArgs e){if(DataContext is not BuildViewModel vm)return;if(Invalid(this)){vm.Tell("Confira os campos inválidos antes de salvar.");return;}vm.SaveReviewEditsCommand.Execute(null);}
}
