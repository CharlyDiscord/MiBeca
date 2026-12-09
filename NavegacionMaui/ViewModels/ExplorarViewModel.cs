using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using NavegacionMaui.Models;
using NavegacionMaui.Services;

namespace NavegacionMaui.ViewModels;

public partial class ExplorarViewModel : ConvocatoriasViewModelBase
{
    private const string TodasLasAreas = "Todas";
    private const string TodosLosTipos = "Todos";
    private const string TodosLosEstatus = "Todas";
    private const string SoloActivas = "Activas";
    private const string SoloInactivas = "Inactivas";

    private List<Convocatoria> _todas = new();
    private bool _cargando;

    public ObservableCollection<Convocatoria> Resultados { get; } = new();
    public ObservableCollection<string> Areas { get; } = new();
    public string[] Tipos { get; } = { TodosLosTipos, "Beca interna", "Beca externa" };
    public string[] Estatuses { get; } = { TodosLosEstatus, SoloActivas, SoloInactivas };

    [ObservableProperty] private string textoBusqueda = string.Empty;
    [ObservableProperty] private string areaSeleccionada = TodasLasAreas;
    [ObservableProperty] private string tipoSeleccionado = TodosLosTipos;
    [ObservableProperty] private string estatusSeleccionado = SoloActivas;
    [ObservableProperty] private string resumen = string.Empty;
    [ObservableProperty] private bool sinResultados;

    partial void OnTextoBusquedaChanged(string value) => Filtrar();
    partial void OnAreaSeleccionadaChanged(string value) => Filtrar();
    partial void OnTipoSeleccionadoChanged(string value) => Filtrar();
    partial void OnEstatusSeleccionadoChanged(string value) => Filtrar();

    [RelayCommand]
    private void Cargar()
    {
        _cargando = true;

        _todas = BecaService.Instancia.ObtenerConvocatoriasVisibles();

        Areas.Clear();
        Areas.Add(TodasLasAreas);
        foreach (var area in _todas
                     .Select(c => c.Area)
                     .Where(a => !string.IsNullOrWhiteSpace(a))
                     .Distinct()
                     .OrderBy(a => a))
            Areas.Add(area);

        AreaSeleccionada = TodasLasAreas;
        TipoSeleccionado = TodosLosTipos;
        EstatusSeleccionado = SoloActivas;
        TextoBusqueda = string.Empty;

        _cargando = false;
        Filtrar();
    }

    private void Filtrar()
    {
        if (_cargando) return;

        string texto = (TextoBusqueda ?? string.Empty).Trim();
        string area = AreaSeleccionada;
        string tipo = TipoSeleccionado;
        string estatus = EstatusSeleccionado;

        bool todasAreas = string.IsNullOrEmpty(area) || area == TodasLasAreas;
        bool todosTipos = string.IsNullOrEmpty(tipo) || tipo == TodosLosTipos;

        bool Coincide(Convocatoria c) =>
            (todasAreas || c.Area == area) &&
            (todosTipos || c.TipoTexto == tipo) &&
            (estatus != SoloActivas || c.EstaActiva) &&
            (estatus != SoloInactivas || !c.EstaActiva) &&
            (texto.Length == 0 ||
             c.Titulo.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
             c.Folio.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
             c.Area.Contains(texto, StringComparison.OrdinalIgnoreCase) ||
             c.Descripcion.Contains(texto, StringComparison.OrdinalIgnoreCase));

        Resultados.Clear();
        foreach (var c in _todas.Where(Coincide))
            Resultados.Add(c);

        SinResultados = Resultados.Count == 0;
        Resumen = Resultados.Count == 1 ? "1 beca encontrada" : $"{Resultados.Count} becas encontradas";
    }
} 