using NavegacionMaui.ViewModels;

namespace NavegacionMaui.Views;

public partial class LoginPage : ContentPage
{
    private readonly LoginViewModel _vm = new();

    public LoginPage()
    {
        InitializeComponent();
        BindingContext = _vm;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _vm.Limpiar();
    }
}