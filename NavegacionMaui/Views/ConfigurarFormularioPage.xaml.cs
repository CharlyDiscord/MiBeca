using NavegacionMaui.Models;
using NavegacionMaui.Services;

namespace NavegacionMaui.Views;

public partial class ConfigurarFormularioPage : ContentPage
{
    private readonly Convocatoria _convocatoria;
    private readonly List<CampoFormulario> _camposSeleccionados;

    public ConfigurarFormularioPage(Convocatoria convocatoria)
    {
        InitializeComponent();
        _convocatoria = convocatoria;
        TituloConvLabel.Text = $"{_convocatoria.Folio} - {_convocatoria.Titulo}";

        _camposSeleccionados = _convocatoria.FormularioConfigurado?.Campos
            .Select(c => new CampoFormulario
            {
                Id = c.Id,
                CampoBase = c.CampoBase,
                Etapa = c.Etapa,
                Orden = c.Orden,
                Obligatorio = c.Obligatorio
            }).ToList() ?? new List<CampoFormulario>();

        RenderizarCatalogo();
    }

    private void RenderizarCatalogo()
    {
        CatalogoContainer.Children.Clear();
        ContadorCamposLabel.Text = $"Campos activos: {_camposSeleccionados.Count} / {Formulario.MAX_CAMPOS}";

        foreach (var cat in BecaService.Instancia.CatalogoCampos)
        {
            var existente = _camposSeleccionados.FirstOrDefault(c => c.CampoBase.Id == cat.Id);
            bool activo = existente != null;

            var grid = new Grid
            {
                ColumnDefinitions = new ColumnDefinitionCollection
                {
                    new ColumnDefinition { Width = GridLength.Star },
                    new ColumnDefinition { Width = GridLength.Auto }
                },
                ColumnSpacing = 10
            };

            var infoStack = new VerticalStackLayout { Spacing = 4 };
            infoStack.Children.Add(new Label
            {
                Text = cat.Etiqueta,
                FontSize = 15,
                FontAttributes = FontAttributes.Bold,
                TextColor = (Color)Application.Current!.Resources["BrandInk"]
            });

            string subtitulo = activo
                ? $"Incluido en Etapa {existente!.Etapa} ({(existente.Obligatorio ? "Obligatorio" : "Opcional")})"
                : $"Tipo: {(cat.Tipo == TipoCampo.FotoCamara ? "Foto con la cámara" : cat.Tipo.ToString())}";

            infoStack.Children.Add(new Label
            {
                Text = subtitulo,
                FontSize = 12,
                TextColor = (Color)Application.Current!.Resources["BrandMuted"]
            });

            var btnAccion = new Button
            {
                Text = activo ? "Quitar" : "+ Agregar",
                FontSize = 12,
                HeightRequest = 38,
                VerticalOptions = LayoutOptions.Center,
                BackgroundColor = activo
                    ? (Color)Application.Current!.Resources["Secondary"]
                    : (Color)Application.Current!.Resources["Primary"],
                TextColor = activo
                    ? (Color)Application.Current!.Resources["SecondaryDarkText"]
                    : (Color)Application.Current!.Resources["PrimaryDarkText"],
                CornerRadius = 4
            };

            btnAccion.Clicked += async (s, e) => await AlternarCampoAsync(cat);

            grid.Add(infoStack, 0, 0);
            grid.Add(btnAccion, 1, 0);

            var frame = new Frame
            {
                Padding = 12,
                BackgroundColor = (Color)Application.Current!.Resources["BrandSurface"],
                BorderColor = (Color)Application.Current!.Resources["BrandBorder"],
                CornerRadius = 4,
                HasShadow = false,
                Content = grid
            };

            CatalogoContainer.Children.Add(frame);
        }
    }

    private async Task AlternarCampoAsync(CampoCatalogo cat)
    {
        var existente = _camposSeleccionados.FirstOrDefault(c => c.CampoBase.Id == cat.Id);
        if (existente != null)
        {
            _camposSeleccionados.Remove(existente);
            RenderizarCatalogo();
            return;
        }

        if (_camposSeleccionados.Count >= Formulario.MAX_CAMPOS)
        {
            await DisplayAlert("Límite alcanzado", "El formulario permite un máximo de 7 campos por convocatoria.", "Entendido");
            return;
        }

        string etapaStr = await DisplayActionSheet($"¿En qué etapa irá '{cat.Etiqueta}'?", "Cancelar", null,
            "Etapa 1 (Datos personales)", "Etapa 2 (Escolaridad y Documentos)");

        if (string.IsNullOrEmpty(etapaStr) || etapaStr == "Cancelar") return;
        int etapa = etapaStr.StartsWith("Etapa 1") ? 1 : 2;

        bool obligatorio = await DisplayAlert("Requisito", "¿Este campo será obligatorio?", "Sí, obligatorio", "No, opcional");

        _camposSeleccionados.Add(new CampoFormulario
        {
            Id = _camposSeleccionados.Count + 1,
            CampoBase = cat,
            Etapa = etapa,
            Orden = _camposSeleccionados.Count + 1,
            Obligatorio = obligatorio
        });

        RenderizarCatalogo();
    }

    private async void OnGuardarFormularioClicked(object sender, EventArgs e)
    {
        if (_camposSeleccionados.Count == 0)
        {
            await DisplayAlert("Formulario vacío", "Agrega al menos 1 campo antes de guardar.", "OK");
            return;
        }

        for (int i = 0; i < _camposSeleccionados.Count; i++)
            _camposSeleccionados[i].Orden = i + 1;

        _convocatoria.FormularioConfigurado = new Formulario
        {
            Id = _convocatoria.Id,
            Campos = _camposSeleccionados
        };

        BecaService.Instancia.GuardarConvocatoria(_convocatoria);

        await DisplayAlert("Guardado", $"Formulario configurado con {_camposSeleccionados.Count} campos.", "OK");
        await Navigation.PopAsync();
    }
}