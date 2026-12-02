namespace TruekeBogotaSolidario.Datos.Entidades;

/// <summary>
/// Invitado = visitante anónimo SIN cuenta. Nunca se persiste ni se asigna a un usuario real.
/// Jerarquía: SuperUsuario ⊃ Administrador ⊃ Cliente ⊃ Invitado.
/// </summary>
public enum RolUsuarioEnum { Invitado = 0, Cliente = 1, Administrador = 2, SuperUsuario = 3 }

public enum ModoTransaccion { Trueke = 1, Compra = 2, Donacion = 3 }

/// <summary>Pausada: nadie confirmó a tiempo que seguía disponible. Sale del catálogo y el dueño la puede reactivar.</summary>
/// <summary>
/// Agotada: una publicación con existencias a la que no le quedan unidades por vender. Sale del catálogo, pero no se cierra:
/// vuelve a Disponible si el dueño repone unidades o si una venta apartada no se concreta.
/// </summary>
public enum EstadoPublicacionEnum { Disponible = 1, EnNegociacion = 2, Intercambiada = 3, Cancelada = 4, Pausada = 5, Agotada = 6 }

public enum TipoCuenta { Individual = 1, Premium = 2, Empresa = 3 }

public enum EstadoVerificacion { NoVerificado = 0, Pendiente = 1, Aprobada = 2, Rechazada = 3 }

/// <summary>
/// Revisión de la foto de perfil (debe verse el rostro de la persona). SinRevisar = anterior a la regla o no se pudo leer
/// (la revisa el proceso en segundo plano); EnRevision = el detector dudó y decide un moderador; Rechazada = hay que
/// cambiarla antes del plazo.
/// </summary>
public enum EstadoFotoPerfil { SinRevisar = 0, Aprobada = 1, EnRevision = 2, Rechazada = 3 }

/// <summary>
/// Revisión previa de una publicación. Aprobada = está en el catálogo (lo normal); Pendiente = el evaluador de riesgo
/// (o 3 denuncias) la mandó a revisión y espera a un moderador; Rechazada = el dueño debe corregirla (al editarla vuelve a revisión).
/// </summary>
public enum EstadoModeracion { Aprobada = 0, Pendiente = 1, Rechazada = 2 }

/// <summary>Aceptada = acordado, en coordinación de la entrega. Completada = ambas partes confirmaron (o venció la gracia con una confirmación).</summary>
public enum EstadoSolicitud { Pendiente = 1, Aceptada = 2, Rechazada = 3, Cancelada = 4, Completada = 5, NoConcretada = 6 }

/// <summary>PremiumAnual y EmpresaAnual: el mismo plan por 365 días en un solo pago.</summary>
public enum ConceptoPago { Destacar = 1, Verificar = 2, Premium = 3, Empresa = 4, Recarga = 5, PremiumAnual = 6, EmpresaAnual = 7 }

/// <summary>Pendiente → Aprobado | Rechazado | Expirado. RequiereRevision = se cobró pero el beneficio no pudo aplicarse (reembolso manual).</summary>
public enum EstadoPago { Pendiente = 1, Aprobado = 2, Rechazado = 3, Expirado = 4, RequiereRevision = 5, Reembolsado = 6 }

/// <summary>Estado físico del objeto publicado (lo declara quien publica).</summary>
public enum CondicionProducto { Nuevo = 1, ComoNuevo = 2, Usado = 3, UsadoConDetalles = 4, Reparado = 5, ParaRepuestos = 6 }

/// <summary>Documento del comprador para la factura electrónica (DIAN).</summary>
public enum TipoDocumentoFiscal { CC = 1, CE = 2, NIT = 3, Pasaporte = 4 }

/// <summary>Pendiente = falta emitirla ante la DIAN. Emitida = tiene número y CUFE. Anulada = no se emitirá (pago revertido antes de emitir).</summary>
/// <summary>Reemplazada = se emitió con datos del comprador equivocados; queda para nota crédito y otra factura la reemplaza.</summary>
public enum EstadoFactura { Pendiente = 1, Emitida = 2, Anulada = 3, Reemplazada = 4 }

/// <summary>PQR (Ley 1480 de 2011 y Ley 1755 de 2015). Retracto y ReversionPago se asocian a un pago propio.</summary>
/// <summary>Consulta = acceso a los datos personales (Ley 1581, art. 14: 10 días hábiles); las demás, 15 días hábiles.</summary>
public enum TipoPqr { Peticion = 1, Queja = 2, Reclamo = 3, Sugerencia = 4, Retracto = 5, ReversionPago = 6, Consulta = 7 }

/// <summary>EnTramite: el equipo ya la está revisando (se le avisa a quien la radicó).</summary>
public enum EstadoPqr { Abierta = 1, Respondida = 2, EnTramite = 3 }

/// <summary>Por qué cambió el saldo de Eco-Puntos (historial de la persona).</summary>
public enum ConceptoEcoPuntos
{
    /// <summary>Saldo que ya tenía la persona cuando empezó a guardarse el historial.</summary>
    SaldoInicial = 0,
    Bienvenida = 1,
    Intercambio = 2,
    Recarga = 3,
    /// <summary>Puntos canjeados como descuento en un pago (se reservan al iniciarlo).</summary>
    CanjeDescuento = 4,
    /// <summary>Devolución de los puntos canjeados cuando el pago no se aprobó.</summary>
    DevolucionCanje = 5,
    Impulsar = 6,
    /// <summary>Puntos de una recarga retirados porque se reembolsó.</summary>
    ReembolsoRecarga = 7,
    /// <summary>Puntos de regalo por recargar un paquete (se retiran si la recarga se reembolsa).</summary>
    BonoRecarga = 8,
    /// <summary>Invita y ganan los dos: la persona invitada completó su primer intercambio.</summary>
    Invitacion = 9,
    /// <summary>Una sola vez: su primera publicación siguió activa 24 h o se intercambió (publicar y borrar no da puntos).</summary>
    PrimeraPublicacion = 10,
    /// <summary>Una sola vez: foto, correo verificado y localidad.</summary>
    PerfilCompleto = 11,
    /// <summary>Calificación de 4★ o 5★ recibida por un intercambio completado (una por pareja cada 30 días).</summary>
    CalificacionRecibida = 12,
    /// <summary>Una denuncia propia que un moderador consideró procedente (tope mensual).</summary>
    DenunciaConfirmada = 13,
    /// <summary>Una sola vez: volvió después de recibir el correo de reactivación que lo ofrece (no sube de nivel: no es participar).</summary>
    BonoRegreso = 14,
}

/// <summary>Nivel de la persona según los Eco-Puntos ganados participando (ver PoliticaEcoPuntos.Niveles).</summary>
public enum NivelEcoPuntos { Semilla = 1, Brote = 2, Arbol = 3, Bosque = 4, Guardian = 5 }
