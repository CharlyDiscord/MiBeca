using NavegacionMaui.ViewModels;

namespace NavegacionMaui.Views;

public partial class PerfilPage : ContentPage
{
    private readonly PerfilViewModel _vm = new();

    public PerfilPage()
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