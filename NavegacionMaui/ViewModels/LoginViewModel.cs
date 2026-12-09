using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavegacionMaui.Services;

namespace NavegacionMaui.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    public string[] Roles { get; } = { "Usuario", "Admin" };

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Titulo))]
    [NotifyPropertyChangedFor(nameof(Subtitulo))]
    [NotifyPropertyChangedFor(nameof(TextoAccion))]
    [NotifyPropertyChangedFor(nameof(TextoCambiarModo))]
    private bool esModoRegistro;

    [ObservableProperty] private string nombre = string.Empty;
    [ObservableProperty] private string correo = string.Empty;
    [ObservableProperty] private string contrasena = string.Empty;
    [ObservableProperty] private string rolSeleccionado = "Usuario";

    public string Titulo => EsModoRegistro ? "Crear Cuenta" : "Iniciar Sesión";

    public string Subtitulo => EsModoRegistro
        ? "Registra un nuevo usuario o administrador en la base de datos SQLite."
        : "Ingresa con tu cuenta de administrador o aspirante, o crea una cuenta nueva.";

    public string TextoAccion => EsModoRegistro ? "Registrar cuenta" : "Iniciar sesión";

    public string TextoCambiarModo => EsModoRegistro
        ? "¿Ya tienes cuenta? Iniciar sesión"
        : "¿No tienes cuenta? Crear cuenta nueva";

    [RelayCommand]
    private void CambiarModo() => EsModoRegistro = !EsModoRegistro;

    [RelayCommand]
    private async Task AccionPrincipalAsync()
    {
        if (EsModoRegistro)
            await RegistrarAsync();
        else
            await IniciarSesionAsync();
    }

    private async Task RegistrarAsync()
    {
        string rol = string.IsNullOrWhiteSpace(RolSeleccionado) ? "Usuario" : RolSeleccionado;
        var resultado = BecaService.Instancia.RegistrarUsuario(Nombre, Correo, Contrasena, rol);

        if (resultado.Exito)
        {
            await Shell.Current.DisplayAlert("Cuenta creada",
                $"{resultado.Mensaje}\nYa puedes iniciar sesión como {rol}.", "Continuar");
            Nombre = string.Empty;
            Contrasena = string.Empty;
            EsModoRegistro = false;
        }
        else
        {
            await Shell.Current.DisplayAlert("No se pudo registrar", resultado.Mensaje, "Corregir");
        }
    }

    private async Task IniciarSesionAsync()
    {
        var usuario = BecaService.Instancia.IniciarSesion(Correo, Contrasena);
        if (usuario is null)
        {
            await Shell.Current.DisplayAlert("Acceso denegado", "Correo o contraseña incorrectos.", "Reintentar");
            return;
        }

        Contrasena = string.Empty;

        if (usuario.Rol == "Admin")
            await Shell.Current.GoToAsync("admin");
        else
            await Shell.Current.GoToAsync("//principal/inicio");
    }

    public void Limpiar()
    {
        Nombre = string.Empty;
        Correo = string.Empty;
        Contrasena = string.Empty;
        RolSeleccionado = "Usuario";
        EsModoRegistro = false;
    }
}