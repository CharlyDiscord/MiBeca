using NavegacionMaui.ViewModels;

namespace NavegacionMaui.Views;

public partial class ExplorarPage : ContentPage
{
    private readonly ExplorarViewModel _vm = new();

    public ExplorarPage()
    {
        InitializeComponent(); 
        BindingContext = _vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.CargarCommand.Execute(null);
    }
}