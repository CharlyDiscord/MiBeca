using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavegacionMaui.Models;
using NavegacionMaui.Services;
using NavegacionMaui.Views;

namespace NavegacionMaui.ViewModels;

public abstract partial class ConvocatoriasViewModelBase : ObservableObject
{
    [RelayCommand]
    private async Task VerDetallesAsync(Convocatoria? conv)
    {
        if (conv is null) return;

        string avisos = conv.Avisos.Count > 0
            ? string.Join("\n", conv.Avisos.Select(a => $"• {a.Titulo}: {a.Contenido}"))
            : "Sin avisos publicados.";

        string detalle = $"{conv.TipoTexto} · {conv.EstatusTexto}\n\n" +
                         $"{conv.Descripcion}\n\n" +
                         $"Objetivos: {conv.Objetivos}\n" +
                         $"Requisitos: {conv.Requisitos}\n" +
                         $"Documentación: {conv.Documentacion}\n\n" +
                         $"Avisos:\n{avisos}";

        await Shell.Current.DisplayAlert($"{conv.Folio} - {conv.Titulo}", detalle, "Cerrar");
    }

    [RelayCommand]
    private async Task UnirseAsync(Convocatoria? conv)
    {
        if (conv is null) return;

        if (!conv.EstaActiva)
        {
            await Shell.Current.DisplayAlert(
                "Beca inactiva",
                "Esta beca no está activa en este momento y no recibe solicitudes.",
                "Entendido");
            return;
        }

        var usuario = BecaService.Instancia.UsuarioActual;
        if (usuario is not null &&
            BecaService.Instancia.YaEstaInscrito(conv.Id, usuario.Correo))
        {
            await Shell.Current.DisplayAlert(
                "Ya te postulaste",
                $"Ya enviaste una solicitud para \"{conv.Titulo}\". Solo se permite una por cuenta.",
                "Entendido");
            return;
        }

        await Shell.Current.Navigation.PushAsync(new InscripcionPage(conv));
    }
} 