using System.Text.Json;
using NavegacionMaui.Models;
using SQLite;

namespace NavegacionMaui.Services;

[Table("Usuarios")]
public class UsuarioEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Correo { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Rol { get; set; } = "Usuario";
    public string FotoRuta { get; set; } = string.Empty;
}

[Table("Convocatorias")]
public class ConvocatoriaEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public string Folio { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string DataJson { get; set; } = string.Empty;
}

[Table("Solicitudes")]
public class SolicitudEntity
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }
    public int ConvocatoriaId { get; set; }
    public string CorreoParticipante { get; set; } = string.Empty;
    public string DataJson { get; set; } = string.Empty;
}

public class BecaService
{
    private static BecaService? _instancia;
    public static BecaService Instancia => _instancia ??= new BecaService();

    private readonly SQLiteConnection _db;

    public UsuarioEntity? UsuarioActual { get; private set; }
    public List<Convocatoria> Convocatorias { get; private set; } = new();
    public List<Solicitud> Solicitudes { get; private set; } = new();
    public List<CampoCatalogo> CatalogoCampos { get; private set; } = new();

    private BecaService()
    {
        string dbPath = Path.Combine(FileSystem.AppDataDirectory, "mibeca.db3");
        _db = new SQLiteConnection(dbPath);
        _db.CreateTable<UsuarioEntity>();
        _db.CreateTable<ConvocatoriaEntity>();
        _db.CreateTable<SolicitudEntity>();

        SembrarUsuariosIniciales();
        InicializarCatalogo();
        CargarDesdeSqlite();
        SembrarBecasDeEjemplo();
    }

    private void SembrarUsuariosIniciales()
    {
        if (_db.Table<UsuarioEntity>().Count() == 0)
        {
            _db.Insert(new UsuarioEntity
            {
                Nombre = "Administrador General",
                Correo = "admin@mibeca.gob.mx",
                Password = "123",
                Rol = "Admin"
            });

            _db.Insert(new UsuarioEntity
            {
                Nombre = "Estudiante Demo",
                Correo = "alumno@mibeca.gob.mx",
                Password = "123",
                Rol = "Usuario"
            });
        }
    }

    public UsuarioEntity? IniciarSesion(string correo, string password)
    {
        string correoLimpio = correo.Trim().ToLower();
        var user = _db.Table<UsuarioEntity>()
            .FirstOrDefault(u => u.Correo.ToLower() == correoLimpio && u.Password == password);

        UsuarioActual = user;
        return user;
    }

    public void CerrarSesion() => UsuarioActual = null;


    public (bool Exito, string Mensaje) ActualizarPerfil(string nombre, string nuevaPassword)
    {
        if (UsuarioActual is null)
            return (false, "No hay una sesión activa.");
        if (string.IsNullOrWhiteSpace(nombre))
            return (false, "El nombre no puede estar vacío.");

        UsuarioActual.Nombre = nombre.Trim();
        if (!string.IsNullOrWhiteSpace(nuevaPassword))
            UsuarioActual.Password = nuevaPassword;

        _db.Update(UsuarioActual);
        return (true, "Tu perfil se actualizó correctamente.");
    }


    public void ActualizarFotoPerfil(string ruta)
    {
        if (UsuarioActual is null) return;

        UsuarioActual.FotoRuta = ruta;
        _db.Update(UsuarioActual);
    } 

    public List<Convocatoria> ObtenerConvocatoriasAbiertas()
    => Convocatorias.Where(c => c.EstaActiva).ToList();

    public List<Convocatoria> ObtenerConvocatoriasVisibles()
        => Convocatorias.Where(c => c.Estado != EstadoConvocatoria.Borrador).ToList();

    public (bool Exito, string Mensaje) RegistrarUsuario(string nombre, string correo, string password, string rol)
    {
        if (string.IsNullOrWhiteSpace(nombre) || string.IsNullOrWhiteSpace(correo) || string.IsNullOrWhiteSpace(password))
            return (false, "Completa todos los campos para registrar la cuenta.");

        string correoLimpio = correo.Trim().ToLower();
        bool existe = _db.Table<UsuarioEntity>().Any(u => u.Correo.ToLower() == correoLimpio);
        if (existe)
            return (false, "Ya existe una cuenta registrada con ese correo.");

        _db.Insert(new UsuarioEntity
        {
            Nombre = nombre.Trim(),
            Correo = correoLimpio,
            Password = password,
            Rol = rol == "Admin" ? "Admin" : "Usuario"
        });

        return (true, "Cuenta registrada correctamente en SQLite.");
    }

    private void InicializarCatalogo()
    {
        CatalogoCampos = new List<CampoCatalogo>
        {
            new() { Id = 1, Clave = "nombre", Etiqueta = "Nombre completo", Tipo = TipoCampo.Texto },
            new() { Id = 2, Clave = "correo", Etiqueta = "Correo electrónico", Tipo = TipoCampo.Correo },
            new() { Id = 3, Clave = "fecha_nac", Etiqueta = "Fecha de nacimiento", Tipo = TipoCampo.Fecha },
            new() { Id = 4, Clave = "curp", Etiqueta = "CURP", Tipo = TipoCampo.Texto },
            new() { Id = 5, Clave = "nivel", Etiqueta = "Nivel educativo", Tipo = TipoCampo.Seleccion, Opciones = new List<string> { "Preparatoria", "Universidad", "Posgrado" } },
            new() { Id = 6, Clave = "promedio", Etiqueta = "Promedio general", Tipo = TipoCampo.Texto },
            new() { Id = 7, Clave = "comprobante_estudios", Etiqueta = "Comprobante de estudios (PDF)", Tipo = TipoCampo.ArchivoPdf },
            new() { Id = 8, Clave = "identificacion", Etiqueta = "Identificación oficial (PDF)", Tipo = TipoCampo.ArchivoPdf },
            new() { Id = 9, Clave = "evidencia_foto", Etiqueta = "Evidencia fotográfica (cámara)", Tipo = TipoCampo.FotoCamara }
        };
    }

    public string GenerarFolio(int anio)
    {
        int siguiente = Convocatorias.Count(c => c.Anio == anio) + 1;
        return $"BEC-{anio}-{siguiente:D2}";
    }

    public (bool Exito, string Mensaje) PublicarConvocatoria(Convocatoria conv)
    {
        if (conv.FormularioConfigurado == null || conv.FormularioConfigurado.Campos.Count == 0)
            return (false, "Configura al menos 1 campo en el formulario antes de publicar.");

        conv.Estado = EstadoConvocatoria.Publicada;
        GuardarConvocatoria(conv);
        return (true, "La convocatoria ahora es pública y visible para los aspirantes.");
    }

    public bool TieneSolicitudes(int convocatoriaId)
    {
        return _db.Table<SolicitudEntity>().Any(s => s.ConvocatoriaId == convocatoriaId);
    }

    public bool YaEstaInscrito(int convocatoriaId, string correo)
    {
        return _db.Table<SolicitudEntity>()
            .Any(s => s.ConvocatoriaId == convocatoriaId &&
                      s.CorreoParticipante.ToLower() == correo.Trim().ToLower());
    }

    public void CargarDesdeSqlite()
    {
        var convEntities = _db.Table<ConvocatoriaEntity>().ToList();
        if (convEntities.Count == 0)
        {
            SembrarConvocatoriasIniciales();
            convEntities = _db.Table<ConvocatoriaEntity>().ToList();
        }

        Convocatorias = convEntities
            .Select(e =>
            {
                var c = JsonSerializer.Deserialize<Convocatoria>(e.DataJson) ?? new Convocatoria();
                c.Id = e.Id;
                return c;
            })
            .ToList();

        Solicitudes = _db.Table<SolicitudEntity>()
            .ToList()
            .Select(e =>
            {
                var s = JsonSerializer.Deserialize<Solicitud>(e.DataJson) ?? new Solicitud();
                s.Id = e.Id;
                return s;
            })
            .ToList();
    }

    private void SembrarConvocatoriasIniciales()
    {
        var beca1 = new Convocatoria
        {
            Folio = "BEC-2026-01",
            Anio = 2026,
            Consecutivo = 1,
            Titulo = "Beca de Excelencia Académica",
            Area = "Académica",
            Monto = "$3,500 MXN / mes",
            TipoApoyo = "Beca económica",
            Descripcion = "Apoyo económico mensual para estudiantes con promedio mínimo de 9.0.",
            Objetivos = "Reconocer y respaldar el desempeño académico sobresaliente.",
            Requisitos = "Ser estudiante activo con promedio general mínimo de 9.0.",
            Documentacion = "Comprobante de estudios vigente en formato PDF.",
            Indicaciones = "Completa tus datos personales y adjunta tu comprobante.",
            FechaApertura = DateTime.Now,
            FechaCierre = DateTime.Now.AddDays(45),
            Estado = EstadoConvocatoria.Publicada,
            FormularioConfigurado = new Formulario
            {
                Id = 1,
                Campos = new List<CampoFormulario>
                {
                    new() { Id = 1, CampoBase = CatalogoCampos[0], Etapa = 1, Orden = 1, Obligatorio = true },
                    new() { Id = 2, CampoBase = CatalogoCampos[1], Etapa = 1, Orden = 2, Obligatorio = true },
                    new() { Id = 3, CampoBase = CatalogoCampos[2], Etapa = 1, Orden = 3, Obligatorio = true },
                    new() { Id = 4, CampoBase = CatalogoCampos[4], Etapa = 2, Orden = 1, Obligatorio = true },
                    new() { Id = 5, CampoBase = CatalogoCampos[5], Etapa = 2, Orden = 2, Obligatorio = true },
                    new() { Id = 6, CampoBase = CatalogoCampos[6], Etapa = 2, Orden = 3, Obligatorio = true }
                }
            }
        };

        GuardarConvocatoria(beca1);
    }

    private void SembrarBecasDeEjemplo()
    {
        var ejemplos = new List<Convocatoria>
        {
            CrearBecaEjemplo(2, "Beca Impulso Digital", "Tecnología", "$5,000 MXN (pago único)", "Beca económica",
                "Apoyo para estudiantes que quieran formarse en programación, datos y ciberseguridad.",
                "Estar inscrito en una carrera o curso del área tecnológica.", 200, TipoBeca.Externa),

            CrearBecaEjemplo(3, "Beca Deportiva Talento Joven", "Deporte", "$2,000 MXN / mes", "Beca económica",
                "Respaldo para estudiantes que representan a su escuela en competencias deportivas.",
                "Comprobar participación en equipos o torneos oficiales.", 150, TipoBeca.Interna),

            CrearBecaEjemplo(4, "Beca Cultura y Artes", "Arte y Cultura", "$1,800 MXN / mes", "Beca económica",
                "Impulsa a estudiantes de música, danza, teatro y artes visuales.",
                "Presentar trayectoria o portafolio artístico.", 180, TipoBeca.Interna),

            CrearBecaEjemplo(5, "Beca Transporte Estudiantil", "Apoyo social", "$1,200 MXN / mes", "Apoyo en especie y económico",
                "Ayuda para cubrir los gastos de traslado de estudiantes de bajos recursos.",
                "Vivir a más de 5 km de la escuela.", 120, TipoBeca.Interna),

            CrearBecaEjemplo(6, "Beca Mujeres en la Ciencia", "Ciencia", "$4,000 MXN / mes", "Beca económica",
                "Fomenta la participación de mujeres en carreras científicas y de ingeniería.",
                "Ser estudiante mujer en una carrera de ciencias o ingeniería con promedio mínimo de 8.5.", 240, TipoBeca.Externa),

            CrearBecaEjemplo(7, "Beca de Movilidad Internacional", "Académica", "$15,000 MXN (pago único)", "Beca económica",
                "Apoyo para realizar un intercambio académico en el extranjero.",
                "Promedio mínimo de 9.0 y nivel intermedio de inglés.", 300, TipoBeca.Externa),

            CrearBecaEjemplo(8, "Beca Alimentaria Universitaria", "Apoyo social", "$900 MXN / mes", "Apoyo económico",
                "Contribuye a la alimentación diaria de estudiantes en situación vulnerable.",
                "Estar inscrito y no contar con otra beca alimentaria.", 90, TipoBeca.Interna),

      
            CrearBecaEjemplo(9, "Beca Jóvenes Emprendedores", "Negocios", "$6,000 MXN (pago único)", "Beca económica",
                "Capital semilla para proyectos de emprendimiento estudiantil.",
                "Presentar una idea de negocio y estar inscrito.", 200, TipoBeca.Externa,
                estado: EstadoConvocatoria.Borrador)
        };

        foreach (var beca in ejemplos)
        {
            var existente = Convocatorias.FirstOrDefault(c => c.Folio == beca.Folio);

            if (existente is null)
            {
                GuardarConvocatoria(beca);
            }
            else if (existente.Tipo != beca.Tipo)
            {
                existente.Tipo = beca.Tipo; 
                GuardarConvocatoria(existente);
            }
        }
    }

    private Convocatoria CrearBecaEjemplo(int consecutivo, string titulo, string area, string monto,
        string tipoApoyo, string descripcion, string requisitos, int diasAbierta,
        TipoBeca tipo = TipoBeca.Interna,
        EstadoConvocatoria estado = EstadoConvocatoria.Publicada)
    {
        return new Convocatoria
        {
            Folio = $"BEC-2026-{consecutivo:D2}",
            Anio = 2026,
            Consecutivo = consecutivo,
            Titulo = titulo,
            Area = area,
            Monto = monto,
            TipoApoyo = tipoApoyo,
            Tipo = tipo,
            Descripcion = descripcion,
            Objetivos = "Apoyar la continuidad y el desarrollo académico de los estudiantes.",
            Requisitos = requisitos,
            Documentacion = "Comprobante de estudios vigente en formato PDF.",
            Indicaciones = "Completa tus datos personales y adjunta tu comprobante.",
            FechaApertura = DateTime.Now,
            FechaCierre = DateTime.Now.AddDays(diasAbierta),
            Estado = estado,
            FormularioConfigurado = new Formulario
            {
                Id = consecutivo,
                Campos = new List<CampoFormulario>
                {
                    new() { Id = 1, CampoBase = CatalogoCampos[0], Etapa = 1, Orden = 1, Obligatorio = true },
                    new() { Id = 2, CampoBase = CatalogoCampos[1], Etapa = 1, Orden = 2, Obligatorio = true },
                    new() { Id = 3, CampoBase = CatalogoCampos[2], Etapa = 1, Orden = 3, Obligatorio = true },
                    new() { Id = 4, CampoBase = CatalogoCampos[4], Etapa = 2, Orden = 1, Obligatorio = true },
                    new() { Id = 5, CampoBase = CatalogoCampos[5], Etapa = 2, Orden = 2, Obligatorio = true },
                    new() { Id = 6, CampoBase = CatalogoCampos[6], Etapa = 2, Orden = 3, Obligatorio = true }
                }
            }
        };
    }

    public void GuardarConvocatoria(Convocatoria convocatoria)
    {
        var entity = new ConvocatoriaEntity
        {
            Id = convocatoria.Id,
            Folio = convocatoria.Folio,
            Titulo = convocatoria.Titulo,
            DataJson = JsonSerializer.Serialize(convocatoria)
        };

        if (convocatoria.Id == 0)
        {
            _db.Insert(entity);
            convocatoria.Id = entity.Id;
            entity.DataJson = JsonSerializer.Serialize(convocatoria);
            _db.Update(entity);
        }
        else
        {
            _db.Update(entity);
        }

        CargarDesdeSqlite();
    }

    public void AgregarSolicitud(Solicitud solicitud)
    {
        var entity = new SolicitudEntity
        {
            ConvocatoriaId = solicitud.ConvocatoriaId,
            CorreoParticipante = solicitud.CorreoParticipante,
            DataJson = JsonSerializer.Serialize(solicitud)
        };

        _db.Insert(entity);
        solicitud.Id = entity.Id;
        entity.DataJson = JsonSerializer.Serialize(solicitud);
        _db.Update(entity);

        CargarDesdeSqlite();
    }
}