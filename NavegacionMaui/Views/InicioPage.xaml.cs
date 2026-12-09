using NavegacionMaui.ViewModels;

namespace NavegacionMaui.Views;

public partial class InicioPage : ContentPage
{
    private readonly InicioViewModel _vm = new();

    public InicioPage()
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