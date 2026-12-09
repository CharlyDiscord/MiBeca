namespace NavegacionMaui.Models
{
    public enum EstadoConvocatoria { Borrador, Publicada, Cerrada }
    public enum TipoCampo { Texto, Fecha, Correo, Seleccion, ArchivoPdf, FotoCamara }
    public enum EstadoSolicitud { Enviada, EnRevision }
    public enum TipoBeca { Interna, Externa }

    public class Administrador
    {
        public int Id { get; set; }
        public string Nombre { get; set; } = string.Empty;
        public string Correo { get; set; } = string.Empty;
        public string Contrasena { get; set; } = string.Empty;
    }

    public class Convocatoria
    {
        public int Id { get; set; }
        public string Folio { get; set; } = string.Empty;
        public int Anio { get; set; }
        public int Consecutivo { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Descripcion { get; set; } = string.Empty;
        public string Area { get; set; } = string.Empty;
        public string Monto { get; set; } = string.Empty;
        public string TipoApoyo { get; set; } = string.Empty;
        public string Objetivos { get; set; } = string.Empty;
        public string Requisitos { get; set; } = string.Empty;
        public string Documentacion { get; set; } = string.Empty;
        public string Indicaciones { get; set; } = string.Empty;
        public DateTime FechaApertura { get; set; }
        public DateTime FechaCierre { get; set; }
        public EstadoConvocatoria Estado { get; set; } = EstadoConvocatoria.Borrador;
        public Formulario? FormularioConfigurado { get; set; }
        public List<Aviso> Avisos { get; set; } = new();
        public TipoBeca Tipo { get; set; } = TipoBeca.Interna;
        public bool Activa { get; set; } = true;

        [System.Text.Json.Serialization.JsonIgnore]
        public bool EstaActiva => Activa && Estado == EstadoConvocatoria.Publicada && DateTime.Now <= FechaCierre;

        [System.Text.Json.Serialization.JsonIgnore]
        public string TipoTexto => Tipo == TipoBeca.Interna ? "Beca interna" : "Beca externa";

        [System.Text.Json.Serialization.JsonIgnore]
        public string EstatusTexto => EstaActiva ? "Activa" : "Inactiva";
    }

    public class Aviso
    {
        public int Id { get; set; }
        public int ConvocatoriaId { get; set; }
        public string Titulo { get; set; } = string.Empty;
        public string Contenido { get; set; } = string.Empty;
        public DateTime FechaPublicacion { get; set; } = DateTime.Now;
    }

    public class CampoCatalogo
    {
        public int Id { get; set; }
        public string Clave { get; set; } = string.Empty;
        public string Etiqueta { get; set; } = string.Empty;
        public TipoCampo Tipo { get; set; }
        public List<string> Opciones { get; set; } = new();
    }

    public class CampoFormulario
    {
        public int Id { get; set; }
        public CampoCatalogo CampoBase { get; set; } = new();
        public int Orden { get; set; }
        public int Etapa { get; set; }
        public bool Obligatorio { get; set; }
    }

    public class Formulario
    {
        public int Id { get; set; }
        public const int MAX_CAMPOS = 7;
        public List<CampoFormulario> Campos { get; set; } = new();
        public bool EstaConfigurado => Campos.Count > 0 && Campos.Count <= MAX_CAMPOS;
    }

    public class Documento
    {
        public int Id { get; set; }
        public string NombreArchivo { get; set; } = string.Empty;
        public string RutaLocal { get; set; } = string.Empty;
        public long TamanoBytes { get; set; }
        public DateTime FechaCarga { get; set; } = DateTime.Now;
    }

    public class RespuestaCampo
    {
        public string EtiquetaCampo { get; set; } = string.Empty;
        public string Valor { get; set; } = string.Empty;
    }

    public class Solicitud
    {
        public int Id { get; set; }
        public int ConvocatoriaId { get; set; }
        public string FolioConvocatoria { get; set; } = string.Empty;
        public string TituloConvocatoria { get; set; } = string.Empty;
        public string NombreParticipante { get; set; } = string.Empty;
        public string CorreoParticipante { get; set; } = string.Empty;
        public DateTime FechaEnvio { get; set; } = DateTime.Now;
        public EstadoSolicitud Estado { get; set; } = EstadoSolicitud.Enviada;
        public List<RespuestaCampo> Respuestas { get; set; } = new();
        public List<Documento> Documentos { get; set; } = new();
    }
}