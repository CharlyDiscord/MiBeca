using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Media;

namespace NavegacionMaui.Services;

public static class MediaHelper
{
   
    private static MediaPickerOptions Opciones(string titulo) => new()
    {
        Title = titulo,
        MaximumWidth = 1600,
        MaximumHeight = 1600,
        CompressionQuality = 80,
        RotateImage = true
    };

    public static async Task<FileResult?> TomarFotoAsync(string titulo = "Tomar foto")
    {
        if (!MediaPicker.Default.IsCaptureSupported)
        {
            await Shell.Current.DisplayAlert("Cámara no disponible",
                "Este dispositivo no permite tomar fotos desde la app.", "OK");
            return null;
        }

        try
        {
            return await MediaPicker.Default.CapturePhotoAsync(Opciones(titulo));
        }
        catch (PermissionException)
        {
            await Shell.Current.DisplayAlert("Permiso necesario",
                "Activa el permiso de cámara para Mi Beca en los ajustes del teléfono.", "OK");
            return null;
        }
    }

    public static async Task<FileResult?> ElegirFotoAsync(string titulo = "Elegir foto")
    {
        try
        {
            var lista = await MediaPicker.Default.PickPhotosAsync(Opciones(titulo));
            return lista?.FirstOrDefault();
        }
        catch (PermissionException)
        {
            await Shell.Current.DisplayAlert("Permiso necesario",
                "Activa el permiso de acceso a fotos para Mi Beca en los ajustes del teléfono.", "OK");
            return null;
        }
    }

   
    public static async Task<(string Ruta, long Bytes)> GuardarAsync(FileResult origen, string prefijo)
    {
        string carpeta = Path.Combine(FileSystem.AppDataDirectory, "fotos");
        Directory.CreateDirectory(carpeta);

        string extension = Path.GetExtension(origen.FileName);
        if (string.IsNullOrWhiteSpace(extension)) extension = ".jpg";

        string destino = Path.Combine(carpeta, $"{prefijo}_{DateTime.Now:yyyyMMdd_HHmmssfff}{extension.ToLowerInvariant()}");

        using (var entrada = await origen.OpenReadAsync())
        using (var salida = File.Create(destino))
        {
            await entrada.CopyToAsync(salida);
        }

        return (destino, new FileInfo(destino).Length);
    }
}
