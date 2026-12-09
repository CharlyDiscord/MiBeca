using NavegacionMaui.Models;
using NavegacionMaui.Services;
using System.Text;

namespace NavegacionMaui.Views;

public partial class AdminPanelPage : ContentPage
{
    public AdminPanelPage()
    {
        InitializeComponent();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        CargarConvocatoriasAdmin();
    }

    private void CargarConvocatoriasAdmin()
    {
        AdminConvocatoriasContainer.Children.Clear();

        foreach (var conv in BecaService.Instancia.Convocatorias)
        {
            int numSolicitudes = BecaService.Instancia.Solicitudes.Count(s => s.ConvocatoriaId == conv.Id);
            int numCampos = conv.FormularioConfigurado?.Campos.Count ?? 0;

            var stack = new VerticalStackLayout { Spacing = 8 };

            stack.Children.Add(new Label
            {
                Text = $"{conv.Folio}  |  {conv.Estado.ToString().ToUpper()}  |  {conv.TipoTexto}  |  {(conv.Activa ? "ACTIVA" : "INACTIVA")}",
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                TextColor = (Color)Application.Current!.Resources["PrimaryDark"]
            });

            stack.Children.Add(new Label
            {
                Text = conv.Titulo,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = (Color)Application.Current!.Resources["BrandInk"]
            });

            stack.Children.Add(new Label
            {
                Text = $"Área: {conv.Area}  •  Monto: {conv.Monto}",
                FontSize = 13,
                TextColor = (Color)Application.Current!.Resources["BrandInk"]
            });

            stack.Children.Add(new Label
            {
                Text = $"Formulario: {numCampos}/7 campos  •  Solicitudes recibidas: {numSolicitudes}",
                FontSize = 13,
                TextColor = (Color)Application.Current!.Resources["BrandMuted"]
            });

            // Fila 1 de botones: Formulario y Publicar/Cerrar
            var gridFila1 = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                ColumnSpacing = 8,
                Margin = new Thickness(0, 6, 0, 0)
            };

            var btnFormulario = new Button
            {
                Text = "Formulario",
                FontSize = 13,
                BackgroundColor = (Color)Application.Current!.Resources["Secondary"],
                TextColor = (Color)Application.Current!.Resources["SecondaryDarkText"],
                CornerRadius = 4
            };
            btnFormulario.Clicked += async (s, e) => await ConfigurarFormularioRapidoAsync(conv);

            var btnEstado = new Button
            {
                Text = conv.Estado == EstadoConvocatoria.Publicada ? "Cerrar" : "Publicar",
                FontSize = 13,
                BackgroundColor = (Color)Application.Current!.Resources["Primary"],
                TextColor = (Color)Application.Current!.Resources["PrimaryDarkText"],
                CornerRadius = 4
            };
            btnEstado.Clicked += async (s, e) => await CambiarEstadoConvocatoriaAsync(conv);

            gridFila1.Add(btnFormulario, 0, 0);
            gridFila1.Add(btnEstado, 1, 0);
            stack.Children.Add(gridFila1);

            // Fila 2 de botones: Publicar Aviso y Ver/Exportar Solicitudes
            var gridFila2 = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Star }
                },
                ColumnSpacing = 8
            };

            var btnAviso = new Button
            {
                Text = "+ Aviso",
                FontSize = 13,
                BackgroundColor = (Color)Application.Current!.Resources["Secondary"],
                TextColor = (Color)Application.Current!.Resources["SecondaryDarkText"],
                CornerRadius = 4
            };
            btnAviso.Clicked += async (s, e) => await PublicarAvisoAsync(conv);

            var btnSolicitudes = new Button
            {
                Text = $"Solicitudes ({numSolicitudes})",
                FontSize = 13,
                BackgroundColor = (Color)Application.Current!.Resources["BrandAccent"],
                TextColor = (Color)Application.Current!.Resources["BrandInk"],
                CornerRadius = 4
            };
            btnSolicitudes.Clicked += async (s, e) => await VerYExportarSolicitudesAsync(conv);

            gridFila2.Add(btnAviso, 0, 0);
            gridFila2.Add(btnSolicitudes, 1, 0);
            stack.Children.Add(gridFila2);

            var btnActiva = new Button
            {
                Text = conv.Activa ? "Inactivar beca" : "Activar beca",
                FontSize = 13,
                BackgroundColor = (Color)Application.Current!.Resources[conv.Activa ? "BrandAccent" : "Primary"],
                TextColor = (Color)Application.Current!.Resources[conv.Activa ? "BrandInk" : "PrimaryDarkText"],
                CornerRadius = 4
            };
            btnActiva.Clicked += async (s, e) => await CambiarActivaAsync(conv);
            stack.Children.Add(btnActiva);

            var frame = new Frame
            {
                Padding = 14,
                BackgroundColor = (Color)Application.Current!.Resources["BrandSurface"],
                BorderColor = (Color)Application.Current!.Resources["BrandBorder"],
                CornerRadius = 4,
                HasShadow = false,
                Content = stack
            };

            AdminConvocatoriasContainer.Children.Add(frame);
        }
    }

    private async void OnNuevaConvocatoriaClicked(object sender, EventArgs e)
    {
        string titulo = await DisplayPromptAsync("Nueva Convocatoria", "Título de la beca:");
        if (string.IsNullOrWhiteSpace(titulo)) return;

        string area = await DisplayPromptAsync("Nueva Convocatoria", "Área (ej. Tecnología, Deporte):", initialValue: "General");
        if (string.IsNullOrWhiteSpace(area)) area = "General";

        string monto = await DisplayPromptAsync("Nueva Convocatoria", "Monto del apoyo (ej. 3000 pesos):", initialValue: "3000 pesos");
        if (string.IsNullOrWhiteSpace(monto)) monto = "Por definir";

        string desc = await DisplayPromptAsync("Nueva Convocatoria", "Descripción breve:", initialValue: "Apoyo económico para estudiantes inscritos.");

        string tipoElegido = await DisplayActionSheet("Tipo de beca", "Cancelar", null, "Beca interna", "Beca externa");
        if (string.IsNullOrEmpty(tipoElegido) || tipoElegido == "Cancelar") return;

        string folio = BecaService.Instancia.GenerarFolio(2026);
        var nueva = new Convocatoria
        {
            Id = 0, 
            Folio = folio,
            Anio = 2026,
            Consecutivo = BecaService.Instancia.Convocatorias.Count + 1,
            Titulo = titulo.Trim(),
            Area = area.Trim(),
            Monto = monto.Trim(),
            TipoApoyo = "Beca económica",
            Descripcion = desc ?? string.Empty,
            Objetivos = "Apoyar la continuidad académica.",
            Requisitos = "Ser estudiante activo.",
            Documentacion = "Constancia escolar en PDF.",
            Indicaciones = "Llena todos los campos obligatorios.",
            FechaCierre = DateTime.Now.AddDays(30),
            Tipo = tipoElegido == "Beca externa" ? TipoBeca.Externa : TipoBeca.Interna,
            Estado = EstadoConvocatoria.Borrador
        };

        BecaService.Instancia.GuardarConvocatoria(nueva);
        CargarConvocatoriasAdmin();
        await DisplayAlert("Convocatoria creada", $"Se generó el folio automático: {folio}\nGuardado en SQLite (Estado: Borrador).", "OK");
    }

    private async Task CambiarEstadoConvocatoriaAsync(Convocatoria conv)
    {
        if (conv.Estado == EstadoConvocatoria.Publicada)
        {
            conv.Estado = EstadoConvocatoria.Cerrada;
            BecaService.Instancia.GuardarConvocatoria(conv);
            CargarConvocatoriasAdmin();
            await DisplayAlert("Convocatoria cerrada", "Ya no se aceptan nuevas solicitudes. Las solicitudes recibidas se conservan.", "OK");
        }
        else
        {
            var (exito, mensaje) = BecaService.Instancia.PublicarConvocatoria(conv);
            CargarConvocatoriasAdmin();
            await DisplayAlert(exito ? "Publicada" : "Aviso", mensaje, "OK");
        }
    }

    private async Task CambiarActivaAsync(Convocatoria conv)
    {
        conv.Activa = !conv.Activa;
        BecaService.Instancia.GuardarConvocatoria(conv);
        CargarConvocatoriasAdmin();

        await DisplayAlert(
            conv.Activa ? "Beca activada" : "Beca inactivada",
            conv.Activa
                ? "La beca vuelve a estar disponible para los aspirantes."
                : "La beca ya no aparece en Inicio y los aspirantes no pueden postularse. Las solicitudes recibidas se conservan.",
            "OK");
    }

    private async Task PublicarAvisoAsync(Convocatoria conv)
    {
        string titulo = await DisplayPromptAsync($"Nuevo Aviso ({conv.Folio})", "Título del aviso:");
        if (string.IsNullOrWhiteSpace(titulo)) return;

        string contenido = await DisplayPromptAsync($"Nuevo Aviso ({conv.Folio})", "Contenido del comunicado:");
        if (string.IsNullOrWhiteSpace(contenido)) return;

        conv.Avisos.Add(new Aviso
        {
            Id = conv.Avisos.Count + 1,
            ConvocatoriaId = conv.Id,
            Titulo = titulo.Trim(),
            Contenido = contenido.Trim(),
            FechaPublicacion = DateTime.Now
        });

        BecaService.Instancia.GuardarConvocatoria(conv);
        await DisplayAlert("Aviso publicado", "El comunicado se guardó en SQLite y ya es visible en los detalles de la beca.", "OK");
    }

    private async Task VerYExportarSolicitudesAsync(Convocatoria conv)
    {
        var lista = BecaService.Instancia.Solicitudes.Where(s => s.ConvocatoriaId == conv.Id).ToList();
        if (lista.Count == 0)
        {
            await DisplayAlert("Sin solicitudes", "Aún no hay participantes inscritos en esta convocatoria.", "OK");
            return;
        }

        var sb = new StringBuilder();
        sb.AppendLine($"REPORTE DE SOLICITUDES - {conv.Folio}");
        sb.AppendLine($"Convocatoria: {conv.Titulo}");
        sb.AppendLine($"Fecha de exportación: {DateTime.Now:dd/MM/yyyy HH:mm}");
        sb.AppendLine(new string('-', 40));

        foreach (var sol in lista)
        {
            sb.AppendLine($"Participante: {sol.NombreParticipante}");
            sb.AppendLine($"Correo: {sol.CorreoParticipante}");
            sb.AppendLine($"Fecha envío: {sol.FechaEnvio:dd/MM/yyyy HH:mm}");
            foreach (var r in sol.Respuestas)
            sb.AppendLine($"  - {r.EtiquetaCampo}: {r.Valor}");
            foreach (var d in sol.Documentos)
            sb.AppendLine($"  - Documento adjunto: {d.NombreArchivo} ({d.TamanoBytes / 1024} KB)");
            sb.AppendLine(new string('-', 40));
        }

        bool exportar = await DisplayAlert($"Solicitudes ({lista.Count})", sb.ToString(), "Exportar archivo", "Cerrar");
        if (exportar)
        {
            string rutaArchivo = Path.Combine(FileSystem.CacheDirectory, $"Reporte_{conv.Folio}.txt");
            await File.WriteAllTextAsync(rutaArchivo, sb.ToString());
            await Launcher.Default.OpenAsync(new OpenFileRequest
            {
                Title = $"Exportación {conv.Folio}",
                File = new ReadOnlyFile(rutaArchivo)
            });
        }
    }

    private async Task ConfigurarFormularioRapidoAsync(Convocatoria conv)
    {
        if (BecaService.Instancia.TieneSolicitudes(conv.Id))
        {
            await DisplayAlert("Formulario bloqueado", "Esta convocatoria ya recibió solicitudes, por lo que no se pueden modificar sus campos.", "Entendido");
            return;
        }

        await Navigation.PushAsync(new ConfigurarFormularioPage(conv));
    }

    private async void OnCerrarSesionClicked(object sender, EventArgs e)
    {
        BecaService.Instancia.CerrarSesion();
        await Navigation.PopToRootAsync();
    }
}