using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavegacionMaui.Models;
using NavegacionMaui.Services;

namespace NavegacionMaui.ViewModels;

public partial class InicioViewModel : ConvocatoriasViewModelBase
{
    public ObservableCollection<Convocatoria> Convocatorias { get; } = new();

    [ObservableProperty] private string saludo = "Bienvenido";
    [ObservableProperty] private bool sinConvocatorias;

    [RelayCommand]
    private void Cargar()
    {
        var usuario = BecaService.Instancia.UsuarioActual;
        Saludo = usuario is null
            ? "Bienvenido"
            : $"Hola, {usuario.Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? usuario.Nombre}";

        Convocatorias.Clear();

        foreach (var c in BecaService.Instancia.ObtenerConvocatoriasAbiertas()
                     .OrderBy(c => c.FechaCierre)
                     .Take(3))
            Convocatorias.Add(c);

        SinConvocatorias = Convocatorias.Count == 0;
    }

    [RelayCommand]
    private async Task IrAExplorarAsync()
    {
        await Shell.Current.GoToAsync("//principal/explorar");
    }
}