using Microsoft.Maui.Controls.Shapes;
using NavegacionMaui.Models;
using NavegacionMaui.Services;
using Path = System.IO.Path;

namespace NavegacionMaui.Views;

public partial class InscripcionPage : ContentPage
{
    private readonly Convocatoria _convocatoria;
    private int _etapaActual = 1;
    private readonly Dictionary<int, string> _respuestas = new();
    private readonly Dictionary<int, Documento> _documentosAdjuntos = new();

    public InscripcionPage(Convocatoria convocatoria)
    {
        InitializeComponent();
        _convocatoria = convocatoria;
        FolioLabel.Text = _convocatoria.Folio;
        TituloBecaLabel.Text = _convocatoria.Titulo;
        RenderizarEtapa();
    }

    private void RenderizarEtapa()
    {
        CamposContainer.Children.Clear();
        ActualizarIndicadorProgreso();
        BtnAnterior.IsVisible = _etapaActual > 1;
        BtnSiguiente.Text = _etapaActual == 3 ? "Enviar solicitud" : "Siguiente";

        if (_etapaActual == 1)
            EtapaTituloLabel.Text = "Etapa 1 de 3: Datos personales";
        else if (_etapaActual == 2)
            EtapaTituloLabel.Text = "Etapa 2 de 3: Escolaridad y documentos";
        else
            EtapaTituloLabel.Text = "Etapa 3 de 3: Revisión y confirmación";

        
        if (_etapaActual == 3)
        {
            CamposContainer.Children.Add(new Label
            {
                Text = "Verifica que tus datos y documentos sean correctos antes de confirmar:",
                FontSize = 14,
                TextColor = (Color)Application.Current!.Resources["BrandMuted"]
            });

            var todosCampos = _convocatoria.FormularioConfigurado?.Campos.OrderBy(c => c.Orden).ToList() ?? new();
            foreach (var campo in todosCampos)
            {
                string valorMostrar = "(Sin responder)";
                if (EsCampoDeArchivo(campo.CampoBase.Tipo) && _documentosAdjuntos.ContainsKey(campo.Id))
                    valorMostrar = $"📄 {_documentosAdjuntos[campo.Id].NombreArchivo}";
                else if (_respuestas.ContainsKey(campo.Id) && !string.IsNullOrWhiteSpace(_respuestas[campo.Id]))
                    valorMostrar = _respuestas[campo.Id];

                CamposContainer.Children.Add(new Label
                {
                    Text = $"{campo.CampoBase.Etiqueta}: {valorMostrar}",
                    FontSize = 14,
                    TextColor = (Color)Application.Current!.Resources["BrandInk"]
                });
            }
            return;
        }

     
        var camposEtapa = _convocatoria.FormularioConfigurado?.Campos
            .Where(c => c.Etapa == _etapaActual)
            .OrderBy(c => c.Orden)
            .ToList() ?? new();

        if (camposEtapa.Count == 0)
        {
            CamposContainer.Children.Add(new Label
            {
                Text = "No hay campos configurados en esta etapa. Presiona Siguiente.",
                TextColor = (Color)Application.Current!.Resources["BrandMuted"]
            });
            return;
        }

        foreach (var campo in camposEtapa)
        {
            string asterisco = campo.Obligatorio ? " *" : "";
            CamposContainer.Children.Add(new Label
            {
                Text = campo.CampoBase.Etiqueta + asterisco,
                FontSize = 14,
                FontAttributes = FontAttributes.Bold,
                TextColor = (Color)Application.Current!.Resources["BrandInk"]
            });

            if (campo.CampoBase.Tipo == TipoCampo.Texto || campo.CampoBase.Tipo == TipoCampo.Correo)
            {
                var entry = new Entry
                {
                    Placeholder = $"Ingresa {campo.CampoBase.Etiqueta.ToLower()}",
                    Keyboard = campo.CampoBase.Tipo == TipoCampo.Correo ? Keyboard.Email : Keyboard.Default,
                    Text = _respuestas.ContainsKey(campo.Id) ? _respuestas[campo.Id] : string.Empty,
                    TextColor = (Color)Application.Current!.Resources["BrandInk"],
                    BackgroundColor = (Color)Application.Current!.Resources["BrandBackground"]
                };
                entry.TextChanged += (s, e) => _respuestas[campo.Id] = e.NewTextValue ?? string.Empty;
                CamposContainer.Children.Add(entry);
            }
            else if (campo.CampoBase.Tipo == TipoCampo.Fecha)
            {
                var picker = new DatePicker
                {
                    TextColor = (Color)Application.Current!.Resources["BrandInk"],
                    BackgroundColor = (Color)Application.Current!.Resources["BrandBackground"]
                };
                if (!_respuestas.ContainsKey(campo.Id))
                    _respuestas[campo.Id] = (picker.Date ?? DateTime.Now).ToString("dd/MM/yyyy");

                picker.DateSelected += (s, e) => _respuestas[campo.Id] = (e.NewDate ?? DateTime.Now).ToString("dd/MM/yyyy");
                CamposContainer.Children.Add(picker);
            }
            else if (campo.CampoBase.Tipo == TipoCampo.Seleccion)
            {
                var picker = new Picker
                {
                    Title = "Selecciona una opción",
                    ItemsSource = campo.CampoBase.Opciones,
                    TextColor = (Color)Application.Current!.Resources["BrandInk"],
                    BackgroundColor = (Color)Application.Current!.Resources["BrandBackground"]
                };
                if (_respuestas.ContainsKey(campo.Id))
                    picker.SelectedItem = _respuestas[campo.Id];

                picker.SelectedIndexChanged += (s, e) =>
                {
                    if (picker.SelectedItem != null)
                        _respuestas[campo.Id] = picker.SelectedItem.ToString() ?? string.Empty;
                };
                CamposContainer.Children.Add(picker);
            }

            else if (campo.CampoBase.Tipo == TipoCampo.FotoCamara)
            {
                bool yaTieneFoto = _documentosAdjuntos.ContainsKey(campo.Id);

                var infoFotoLabel = new Label
                {
                    Text = yaTieneFoto
                           ? $"Adjunto: {_documentosAdjuntos[campo.Id].NombreArchivo}"
                           : "Aún no has tomado la foto (se toma con la cámara del teléfono)",
                    FontSize = 12,
                    TextColor = (Color)Application.Current!.Resources["BrandMuted"]
                };

                var vistaPrevia = new Image
                {
                    HeightRequest = 180,
                    Aspect = Aspect.AspectFit,
                    IsVisible = yaTieneFoto,
                    Source = yaTieneFoto
                        ? ImageSource.FromStream(() => File.OpenRead(_documentosAdjuntos[campo.Id].RutaLocal))
                        : null
                };

                var btnFoto = new Button
                {
                    Text = yaTieneFoto ? "Volver a tomar foto" : "Tomar foto con la cámara",
                    BackgroundColor = (Color)Application.Current!.Resources["Primary"],
                    TextColor = (Color)Application.Current!.Resources["PrimaryDarkText"],
                    CornerRadius = 4
                };

                btnFoto.Clicked += async (s, e) =>
                {
                    await TomarFotoDocumentoAsync(campo.Id, infoFotoLabel);

                    if (_documentosAdjuntos.TryGetValue(campo.Id, out var doc))
                    {
                        vistaPrevia.Source = ImageSource.FromStream(() => File.OpenRead(doc.RutaLocal));
                        vistaPrevia.IsVisible = true;
                        btnFoto.Text = "Volver a tomar foto";
                    }
                };

                CamposContainer.Children.Add(btnFoto);
                CamposContainer.Children.Add(vistaPrevia);
                CamposContainer.Children.Add(infoFotoLabel);
            }
            else if (campo.CampoBase.Tipo == TipoCampo.ArchivoPdf)

            {
                var infoDocLabel = new Label
                {
                    Text = _documentosAdjuntos.ContainsKey(campo.Id)
                           ? $"Adjunto: {_documentosAdjuntos[campo.Id].NombreArchivo}"
                           : "Ningún archivo seleccionado (PDF o foto, máx. 4 MB)",
                    FontSize = 12,
                    TextColor = (Color)Application.Current!.Resources["BrandMuted"]
                };

                var btnAdjuntar = new Button
                {
                    Text = "Seleccionar archivo PDF",
                    BackgroundColor = (Color)Application.Current!.Resources["Secondary"],
                    TextColor = (Color)Application.Current!.Resources["SecondaryDarkText"],
                    CornerRadius = 4
                };

                btnAdjuntar.Clicked += async (s, e) => await SeleccionarPdfAsync(campo.Id, infoDocLabel);

                var btnCamara = new Button
                {
                    Text = "Tomar foto con la cámara",
                    BackgroundColor = (Color)Application.Current!.Resources["Primary"],
                    TextColor = (Color)Application.Current!.Resources["PrimaryDarkText"],
                    CornerRadius = 4
                };
                btnCamara.Clicked += async (s, e) => await TomarFotoDocumentoAsync(campo.Id, infoDocLabel);

                CamposContainer.Children.Add(btnAdjuntar);
                CamposContainer.Children.Add(btnCamara);
                CamposContainer.Children.Add(infoDocLabel); 
            }
        }
    }

    private async Task SeleccionarPdfAsync(int campoId, Label statusLabel)
    {
        try
        {
            var pdfFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.Android, new[] { "application/pdf" } },
                { DevicePlatform.WinUI, new[] { ".pdf" } }
            });

            var resultado = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Selecciona un documento PDF (máx. 4 MB)",
                FileTypes = pdfFileType
            });

            if (resultado == null) return;

            if (!resultado.FileName.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                await DisplayAlert("Formato inválido", "Solo se permiten archivos en formato PDF.", "Entendido");
                return;
            }

            using var stream = await resultado.OpenReadAsync();
            long maxBytes = 4 * 1024 * 1024; // 4 MB exactos (Regla RN-08)

            if (stream.Length > maxBytes)
            {
                await DisplayAlert("Archivo demasiado pesado", "El documento PDF no debe superar los 4 MB.", "Entendido");
                return;
            }

            _documentosAdjuntos[campoId] = new Documento
            {
                Id = _documentosAdjuntos.Count + 1,
                NombreArchivo = resultado.FileName,
                RutaLocal = resultado.FullPath,
                TamanoBytes = stream.Length
            };

            statusLabel.Text = $"✔ {_documentosAdjuntos[campoId].NombreArchivo} ({stream.Length / 1024} KB)";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo cargar el archivo: {ex.Message}", "OK");
        }
    }
    private async Task TomarFotoDocumentoAsync(int campoId, Label statusLabel)
    {
        try
        {
            var foto = await MediaHelper.TomarFotoAsync("Foto del documento");
            if (foto is null) return;

            var (ruta, bytes) = await MediaHelper.GuardarAsync(foto, "doc");

            if (bytes > 4 * 1024 * 1024)
            {
                File.Delete(ruta);
                await DisplayAlert("Foto demasiado pesada",
                    "La foto no debe superar los 4 MB. Intenta de nuevo con buena luz y sin acercarte tanto.", "Entendido");
                return;
            }

            _documentosAdjuntos[campoId] = new Documento
            {
                Id = _documentosAdjuntos.Count + 1,
                NombreArchivo = Path.GetFileName(ruta),
                RutaLocal = ruta,
                TamanoBytes = bytes
            };

            statusLabel.Text = $"{Path.GetFileName(ruta)} ({bytes / 1024} KB)";
        }
        catch (Exception ex)
        {
            await DisplayAlert("Error", $"No se pudo tomar la foto: {ex.Message}", "OK");
        }
    }

    private static bool EsCampoDeArchivo(TipoCampo tipo)
    => tipo == TipoCampo.ArchivoPdf || tipo == TipoCampo.FotoCamara;

    private void ActualizarIndicadorProgreso()
    {
        var recursos = Application.Current!.Resources;
        var primary = (Color)recursos["Primary"];
        var primaryDark = (Color)recursos["PrimaryDark"];
        var blanco = (Color)recursos["PrimaryDarkText"];
        var superficie = (Color)recursos["BrandSurface"];
        var borde = (Color)recursos["BrandBorder"];
        var apagado = (Color)recursos["BrandMuted"];
        var tinta = (Color)recursos["BrandInk"];

        var circulos = new[] { Paso1Circulo, Paso2Circulo, Paso3Circulo };
        var numeros = new[] { Paso1Numero, Paso2Numero, Paso3Numero };
        var textos = new[] { Paso1Texto, Paso2Texto, Paso3Texto };
        var lineas = new[] { Linea1, Linea2 };

        for (int i = 0; i < 3; i++)
        {
            int paso = i + 1;

            if (paso < _etapaActual)            
            {
                circulos[i].BackgroundColor = primary;
                circulos[i].Stroke = primary;
                numeros[i].Text = "✓";
                numeros[i].TextColor = blanco;
                textos[i].TextColor = tinta;
                textos[i].FontAttributes = FontAttributes.None;
            }
            else if (paso == _etapaActual)      
            {
                circulos[i].BackgroundColor = primaryDark;
                circulos[i].Stroke = primary;
                numeros[i].Text = paso.ToString();
                numeros[i].TextColor = blanco;
                textos[i].TextColor = primaryDark;
                textos[i].FontAttributes = FontAttributes.Bold;
            }
            else                                
            {
                circulos[i].BackgroundColor = superficie;
                circulos[i].Stroke = borde;
                numeros[i].Text = paso.ToString();
                numeros[i].TextColor = apagado;
                textos[i].TextColor = apagado;
                textos[i].FontAttributes = FontAttributes.None;
            }
        }

       
        for (int i = 0; i < lineas.Length; i++)
            lineas[i].Color = (i + 1) < _etapaActual ? primary : borde;

        double progreso = _etapaActual / 3.0;
        PorcentajeLabel.Text = $"{(int)Math.Round(progreso * 100)}% completado";
        _ = BarraProgreso.ProgressTo(progreso, 350, Easing.CubicOut);
    }

    private void OnAnteriorClicked(object sender, EventArgs e)
    {
        if (_etapaActual > 1)
        {
            _etapaActual--;
            RenderizarEtapa();
        }
    }

    private async void OnSiguienteClicked(object sender, EventArgs e)
    {
        if (_etapaActual < 3)
        {
            if (!ValidarEtapaActual()) return;
            _etapaActual++;
            RenderizarEtapa();
        }
        else
        {
            await GuardarSolicitudAsync();
        }
    }

    private bool ValidarEtapaActual()
    {
        var camposEtapa = _convocatoria.FormularioConfigurado?.Campos
            .Where(c => c.Etapa == _etapaActual && c.Obligatorio)
            .ToList() ?? new();

        foreach (var campo in camposEtapa)
        {
            if (EsCampoDeArchivo(campo.CampoBase.Tipo))
            {
                if (!_documentosAdjuntos.ContainsKey(campo.Id))
                {
                    DisplayAlert("Campo obligatorio", $"Debes adjuntar el documento: {campo.CampoBase.Etiqueta}", "OK");
                    return false;
                }
            }
            else
            {
                if (!_respuestas.ContainsKey(campo.Id) || string.IsNullOrWhiteSpace(_respuestas[campo.Id]))
                {
                    DisplayAlert("Campo obligatorio", $"Por favor completa: {campo.CampoBase.Etiqueta}", "OK");
                    return false;
                }
            }
        }
        return true;
    }

    private async Task GuardarSolicitudAsync()
    {
        var todosCampos = _convocatoria.FormularioConfigurado?.Campos ?? new();
        string nombre = "Participante";
        string correo = string.Empty;

        var respuestasLista = new List<RespuestaCampo>();

        foreach (var campo in todosCampos)
        {
            if (campo.CampoBase.Clave == "nombre" && _respuestas.ContainsKey(campo.Id))
                nombre = _respuestas[campo.Id];

            if (campo.CampoBase.Clave == "correo" && _respuestas.ContainsKey(campo.Id))
                correo = _respuestas[campo.Id];

            if (!EsCampoDeArchivo(campo.CampoBase.Tipo) && _respuestas.ContainsKey(campo.Id))
            {
                respuestasLista.Add(new RespuestaCampo
                {
                    EtiquetaCampo = campo.CampoBase.Etiqueta,
                    Valor = _respuestas[campo.Id]
                });
            }
        }

        string correoCuenta = BecaService.Instancia.UsuarioActual?.Correo ?? correo;

        if (!string.IsNullOrWhiteSpace(correoCuenta) && BecaService.Instancia.YaEstaInscrito(_convocatoria.Id, correoCuenta))
        {
            await DisplayAlert("Registro duplicado", "Ya enviaste una solicitud para esta convocatoria con tu cuenta.", "Entendido");
            return;
        } 

        var nuevaSolicitud = new Solicitud
        {
            Id = BecaService.Instancia.Solicitudes.Count + 1,
            ConvocatoriaId = _convocatoria.Id,
            FolioConvocatoria = _convocatoria.Folio,
            TituloConvocatoria = _convocatoria.Titulo,
            NombreParticipante = nombre,
            CorreoParticipante = correoCuenta,
            Respuestas = respuestasLista,
            Documentos = _documentosAdjuntos.Values.ToList()
        };

        BecaService.Instancia.AgregarSolicitud(nuevaSolicitud);

        await DisplayAlert("¡Solicitud enviada!", $"Tu inscripción a {_convocatoria.Titulo} quedó registrada correctamente.", "Finalizar");
        await Navigation.PopAsync();
    }
}