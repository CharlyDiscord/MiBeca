using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavegacionMaui.Services;

namespace NavegacionMaui.ViewModels;

public partial class PerfilViewModel : ObservableObject
{
    private const string OpcionCamara = "Tomar foto con la cámara";
    private const string OpcionGaleria = "Elegir de la galería o archivos";
    private const string OpcionQuitar = "Quitar foto";

    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string correo = string.Empty;
    [ObservableProperty] private string rol = string.Empty;
    [ObservableProperty] private string inicial = "?";
    [ObservableProperty] private string nuevaContrasena = string.Empty;
    [ObservableProperty] private int totalSolicitudes;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(TieneFoto))]
    [NotifyPropertyChangedFor(nameof(SinFoto))]
    [NotifyPropertyChangedFor(nameof(FotoSource))]
    private string fotoRuta = string.Empty;

    public bool TieneFoto => !string.IsNullOrEmpty(FotoRuta) && File.Exists(FotoRuta);
    public bool SinFoto => !TieneFoto;

    public ImageSource? FotoSource => TieneFoto
        ? ImageSource.FromStream(() => File.OpenRead(FotoRuta))
        : null;

    [RelayCommand]
    private void Cargar()
    {
        var usuario = BecaService.Instancia.UsuarioActual;
        if (usuario is null) return;

        Nombre = usuario.Nombre;
        Correo = usuario.Correo;
        Rol = usuario.Rol == "Admin" ? "Administrador" : "Aspirante";
        Inicial = string.IsNullOrWhiteSpace(usuario.Nombre)
            ? "?"
            : usuario.Nombre.Trim()[0].ToString().ToUpper();
        NuevaContrasena = string.Empty;
        FotoRuta = usuario.FotoRuta ?? string.Empty;

        TotalSolicitudes = BecaService.Instancia.Solicitudes
            .Count(s => s.CorreoParticipante.Equals(usuario.Correo, StringComparison.OrdinalIgnoreCase));
    }

    [RelayCommand]
    private async Task CambiarFotoAsync()
    {
        string eleccion = await Shell.Current.DisplayActionSheet(
            "Foto de perfil",
            "Cancelar",
            TieneFoto ? OpcionQuitar : null,
            OpcionCamara,
            OpcionGaleria);

        if (string.IsNullOrEmpty(eleccion) || eleccion == "Cancelar") return;

        string rutaAnterior = FotoRuta;

        if (eleccion == OpcionQuitar)
        {
            BecaService.Instancia.ActualizarFotoPerfil(string.Empty);
            FotoRuta = string.Empty;
            BorrarArchivo(rutaAnterior);
            return;
        }

        try
        {
            FileResult? foto = eleccion == OpcionCamara
                ? await MediaHelper.TomarFotoAsync("Foto de perfil")
                : await MediaHelper.ElegirFotoAsync("Foto de perfil");

            if (foto is null) return;

            var (ruta, _) = await MediaHelper.GuardarAsync(foto, "perfil");

            BecaService.Instancia.ActualizarFotoPerfil(ruta);
            FotoRuta = ruta;
            BorrarArchivo(rutaAnterior);
        }
        catch (Exception ex)
        {
            await Shell.Current.DisplayAlert("Error", $"No se pudo cambiar la foto: {ex.Message}", "OK");
        }
    }

    private static void BorrarArchivo(string ruta)
    {
        try
        {
            if (!string.IsNullOrEmpty(ruta) && File.Exists(ruta))
                File.Delete(ruta);
        }
        catch {}
    }

    [RelayCommand]
    private async Task GuardarAsync()
    {
        var resultado = BecaService.Instancia.ActualizarPerfil(Nombre, NuevaContrasena);
        if (resultado.Exito)
        {
            NuevaContrasena = string.Empty;
            Inicial = Nombre.Trim()[0].ToString().ToUpper();
        }
        await Shell.Current.DisplayAlert(resultado.Exito ? "Perfil" : "No se pudo guardar", resultado.Mensaje, "OK");
    }

    [RelayCommand]
    private async Task CerrarSesionAsync()
    {
        BecaService.Instancia.CerrarSesion();
        await Shell.Current.GoToAsync("//login");
    }
}