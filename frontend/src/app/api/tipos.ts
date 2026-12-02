// Tipos del contrato con la API. `schema.d.ts` se genera desde docs/openapi.json (npm run api):
// nunca se edita a mano. Aquí solo se re-exportan y se añaden etiquetas para la interfaz.
export type * from './schema';
import type { CondicionDto, MaterialDto, ModoDto, OrdenPublicacionesDto, PeriodoImpactoDto, TipoDocumentoFiscalDto, TipoPqrDto } from './schema';

/** Estado físico del objeto. `requiereDetalle`: el backend exige describir qué tiene, qué se reparó o qué sirve. */
export const CONDICIONES: readonly {
  valor: CondicionDto;
  etiqueta: string;
  descripcion: string;
  requiereDetalle: boolean;
  clase: string;
}[] = [
  { valor: 'Nuevo', etiqueta: 'Nuevo', descripcion: 'Sin usar, con etiquetas o en su empaque.', requiereDetalle: false, clase: 'insignia-trueke' },
  { valor: 'ComoNuevo', etiqueta: 'Como nuevo', descripcion: 'Usado muy poco, sin marcas visibles.', requiereDetalle: false, clase: 'insignia-agua' },
  { valor: 'Usado', etiqueta: 'Usado', descripcion: 'Uso normal, funciona perfectamente.', requiereDetalle: false, clase: 'insignia-neutra' },
  { valor: 'UsadoConDetalles', etiqueta: 'Usado con detalles', descripcion: 'Funciona, pero tiene rayones, golpes o piezas gastadas.', requiereDetalle: true, clase: 'insignia-sol' },
  { valor: 'Reparado', etiqueta: 'Reparado', descripcion: 'Tuvo un daño y fue reparado o reacondicionado.', requiereDetalle: true, clase: 'insignia-sol' },
  { valor: 'ParaRepuestos', etiqueta: 'Para repuestos', descripcion: 'No funciona completo; sirve por sus piezas.', requiereDetalle: true, clase: 'insignia-donacion' },
];
/** Material principal del objeto: define cuánto CO₂ se evita por kilo reutilizado. */
export const MATERIALES: readonly { valor: MaterialDto; etiqueta: string }[] = [
  { valor: 'Textil', etiqueta: 'Textil (ropa, cobijas, colchones)' },
  { valor: 'Electronica', etiqueta: 'Electrónica' },
  { valor: 'Electrodomestico', etiqueta: 'Electrodoméstico' },
  { valor: 'Madera', etiqueta: 'Madera' },
  { valor: 'Papel', etiqueta: 'Papel y cartón' },
  { valor: 'Plastico', etiqueta: 'Plástico' },
  { valor: 'Vidrio', etiqueta: 'Vidrio' },
  { valor: 'Metal', etiqueta: 'Metal' },
  { valor: 'Mixto', etiqueta: 'Varios materiales' },
];
/** Nombre corto del material para tablas y gráficas. */
export const nombreMaterial = (m: string | null | undefined): string =>
  ({ Textil: 'Textil', Electronica: 'Electrónica', Electrodomestico: 'Electrodomésticos', Madera: 'Madera', Papel: 'Papel y cartón',
     Plastico: 'Plástico', Vidrio: 'Vidrio', Metal: 'Metal', Mixto: 'Varios materiales' } as Record<string, string>)[m ?? ''] ?? (m ?? '');

export const PERIODOS_IMPACTO: readonly { valor: PeriodoImpactoDto; etiqueta: string }[] = [
  { valor: 'Todo', etiqueta: 'Siempre' },
  { valor: 'Anio', etiqueta: 'Este año' },
  { valor: 'Trimestre', etiqueta: 'Trimestre' },
  { valor: 'Mes', etiqueta: 'Este mes' },
];

/** Nombre visible de cada plan: el plan "Empresa" de la API se llama Negocio en la interfaz. */
export const nombrePlan = (tipoCuenta: string | null | undefined): string =>
  tipoCuenta === 'Empresa' ? 'Negocio' : tipoCuenta === 'Individual' ? 'Gratis' : (tipoCuenta ?? '');

export const infoCondicion = (c: string | null | undefined) => CONDICIONES.find((x) => x.valor === c) ?? CONDICIONES[2]!;

/**
 * Origen de lo publicado: mercancía nueva para la venta, algo nuevo sin usar que la persona ya tenía, o segunda mano.
 * Solo la segunda mano y lo nuevo sin usar se reutilizan (y suman al impacto ambiental); la mercancía nueva no.
 */
export interface InfoOrigen {
  tipo: 'mercancia' | 'sinUsar' | 'segundaMano';
  /** Texto corto para tarjetas y filtros. */
  etiqueta: string;
  /** Frase para el detalle: dice con claridad qué es. */
  frase: string;
  clase: string;
}
/** Eco-Puntos de una venta de mercancía nueva (PoliticaEcoPuntos.PuntosVentaMercanciaNueva): no son los 5 de una compra de segunda mano. */
export const PUNTOS_VENTA_MERCANCIA_NUEVA = 1;

export const infoOrigen = (p: { condicion?: string | null; esMercanciaNueva?: boolean | null } | null | undefined): InfoOrigen => {
  const cond = infoCondicion(p?.condicion);
  if (p?.esMercanciaNueva && p.condicion === 'Nuevo')
    return { tipo: 'mercancia', etiqueta: 'Producto nuevo', frase: 'Producto nuevo, sin uso. No es de segunda mano y no suma al impacto ambiental.', clase: 'insignia-agua' };
  if (p?.condicion === 'Nuevo')
    return { tipo: 'sinUsar', etiqueta: 'Nuevo sin usar', frase: 'Nunca se ha usado: su dueño ya lo tenía y lo reutiliza.', clase: 'insignia-trueke' };
  return { tipo: 'segundaMano', etiqueta: cond.etiqueta, frase: `Segunda mano · ${cond.descripcion}`, clase: cond.clase };
};

export const ORIGENES: readonly { valor: 'SegundaMano' | 'MercanciaNueva'; etiqueta: string }[] = [
  { valor: 'SegundaMano', etiqueta: 'Segunda mano' },
  { valor: 'MercanciaNueva', etiqueta: 'Productos nuevos' },
];

export const TIPOS_DOCUMENTO: readonly { valor: TipoDocumentoFiscalDto; etiqueta: string }[] = [
  { valor: 'CC', etiqueta: 'Cédula de ciudadanía' },
  { valor: 'CE', etiqueta: 'Cédula de extranjería' },
  { valor: 'NIT', etiqueta: 'NIT (empresa)' },
  { valor: 'Pasaporte', etiqueta: 'Pasaporte' },
];

export const TIPOS_PQR: readonly { valor: TipoPqrDto; etiqueta: string; descripcion: string; conPago: boolean }[] = [
  { valor: 'Peticion', etiqueta: 'Petición', descripcion: 'Solicitar información o un trámite.', conPago: false },
  { valor: 'Consulta', etiqueta: 'Consulta de mis datos', descripcion: 'Saber qué datos personales tenemos y cómo los usamos (respuesta en 10 días hábiles).', conPago: false },
  { valor: 'Queja', etiqueta: 'Queja', descripcion: 'Inconformidad con la atención o el comportamiento de alguien.', conPago: false },
  { valor: 'Reclamo', etiqueta: 'Reclamo', descripcion: 'Un servicio pagado no funcionó como se ofreció, o quieres corregir o suprimir tus datos.', conPago: false },
  { valor: 'Sugerencia', etiqueta: 'Sugerencia', descripcion: 'Una idea para mejorar la plataforma.', conPago: false },
  { valor: 'Retracto', etiqueta: 'Retracto', descripcion: 'Desistir de una compra dentro de los 5 días hábiles siguientes (Ley 1480, art. 47).', conPago: true },
  { valor: 'ReversionPago', etiqueta: 'Reversión del pago', descripcion: 'Pago no autorizado, fraude o servicio no prestado (Ley 1480, art. 51).', conPago: true },
];
export const etiquetaPqr = (t: string | null | undefined) => TIPOS_PQR.find((x) => x.valor === t)?.etiqueta ?? t ?? '';
/** Estado de una PQRS para mostrar, con su insignia. */
export const estadoPqr = (e: string | null | undefined): { texto: string; clase: string } =>
  e === 'Respondida'
    ? { texto: 'Respondida', clase: 'insignia-trueke' }
    : e === 'EnTramite'
      ? { texto: 'En trámite', clase: 'insignia-agua' }
      : { texto: 'Recibida', clase: 'insignia-sol' };

export const ETIQUETA_CONCEPTO: Record<string, string> = {
  Destacar: 'Destacar publicación',
  Verificar: 'Verificar cuenta',
  Premium: 'Plan Premium',
  Empresa: 'Plan Negocio',
  PremiumAnual: 'Plan Premium anual',
  EmpresaAnual: 'Plan Negocio anual',
  Recarga: 'Recarga de Eco-Puntos',
};

export const CODIGO_BOGOTA = '11001';

/** Nombre temporal de una cuenta de Google cuyo nombre no se pudo usar (mismo valor que Usuario.NombreProvisional). */
export const NOMBRE_PROVISIONAL = 'Usuario Trueke';

/** Cuerpo de error estándar de la API (RFC 7807). `title` es el mensaje mostrable. */
export interface Problema {
  type?: string;
  title?: string;
  status?: number;
  traceId?: string;
  codigo?: string;
  errors?: Record<string, string[]>;
}

export type EstadoPublicacion = 'Disponible' | 'EnNegociacion' | 'Intercambiada' | 'Cancelada';
export type EstadoSolicitud =
  | 'Pendiente'
  | 'Aceptada'
  | 'Rechazada'
  | 'Cancelada'
  | 'Completada'
  | 'NoConcretada';
export type Rol = 'Cliente' | 'Administrador' | 'SuperUsuario';

export const MODOS: readonly ModoDto[] = ['Trueke', 'Compra', 'Donacion'];

export const INFO_MODO: Record<
  ModoDto,
  { etiqueta: string; verbo: string; descripcion: string; clase: string; icono: string; puntos: number }
> = {
  Trueke: {
    etiqueta: 'Trueke',
    verbo: 'Proponer trueke',
    descripcion: 'Cambia lo que ya no usas por algo que necesitas, sin dinero de por medio.',
    clase: 'insignia-trueke',
    icono: 'repeat',
    puntos: 10,
  },
  Compra: {
    etiqueta: 'Compra y venta',
    verbo: 'Quiero comprarlo',
    descripcion: 'Vende lo que ya no usas o compra de segunda mano a un precio justo.',
    clase: 'insignia-compra',
    icono: 'bag',
    puntos: 5,
  },
  Donacion: {
    etiqueta: 'Donación',
    verbo: 'Solicitar donación',
    descripcion: 'Regala lo que ya no necesitas a quien sí lo necesita cerca de ti.',
    clase: 'insignia-donacion',
    icono: 'heart',
    puntos: 20,
  },
};

export const ETIQUETA_ESTADO_PUBLICACION: Record<string, string> = {
  Disponible: 'Disponible',
  EnNegociacion: 'Reservada',
  Intercambiada: 'Intercambiada',
  Cancelada: 'Cancelada',
  Pausada: 'Pausada',
  Agotada: 'Agotada',
};

export const ETIQUETA_ESTADO_SOLICITUD: Record<string, { texto: string; clase: string }> = {
  Pendiente: { texto: 'Esperando respuesta', clase: 'insignia-sol' },
  Aceptada: { texto: 'Aceptada · coordinando entrega', clase: 'insignia-agua' },
  Rechazada: { texto: 'Rechazada', clase: 'insignia-neutra' },
  Cancelada: { texto: 'Cancelada', clase: 'insignia-neutra' },
  Completada: { texto: 'Completada', clase: 'insignia-trueke' },
  NoConcretada: { texto: 'No se concretó', clase: 'insignia-donacion' },
};

export const ORDENES: { valor: OrdenPublicacionesDto; etiqueta: string }[] = [
  { valor: 'Recientes', etiqueta: 'Más recientes' },
  { valor: 'PrecioAsc', etiqueta: 'Precio: menor a mayor' },
  { valor: 'PrecioDesc', etiqueta: 'Precio: mayor a menor' },
];

/** Las 20 localidades de Bogotá D.C. (en otros municipios la localidad, barrio o sector es texto libre). */
export const LOCALIDADES: readonly string[] = [
  'Usaquén',
  'Chapinero',
  'Santa Fe',
  'San Cristóbal',
  'Usme',
  'Tunjuelito',
  'Bosa',
  'Kennedy',
  'Fontibón',
  'Engativá',
  'Suba',
  'Barrios Unidos',
  'Teusaquillo',
  'Los Mártires',
  'Antonio Nariño',
  'Puente Aranda',
  'La Candelaria',
  'Rafael Uribe Uribe',
  'Ciudad Bolívar',
  'Sumapaz',
];

/** Centro aproximado de cada localidad: sirve para sugerir la ubicación al publicar. */
export const CENTRO_LOCALIDAD: Record<string, [number, number]> = {
  Usaquén: [4.7031, -74.0306],
  Chapinero: [4.6486, -74.0628],
  'Santa Fe': [4.6097, -74.0697],
  'San Cristóbal': [4.5636, -74.0833],
  Usme: [4.4767, -74.1172],
  Tunjuelito: [4.5761, -74.1339],
  Bosa: [4.6181, -74.1903],
  Kennedy: [4.6286, -74.1525],
  Fontibón: [4.6783, -74.1428],
  Engativá: [4.7072, -74.1103],
  Suba: [4.7411, -74.0836],
  'Barrios Unidos': [4.6672, -74.0753],
  Teusaquillo: [4.6403, -74.0889],
  'Los Mártires': [4.6036, -74.0889],
  'Antonio Nariño': [4.5867, -74.1006],
  'Puente Aranda': [4.6192, -74.1153],
  'La Candelaria': [4.5964, -74.0733],
  'Rafael Uribe Uribe': [4.5711, -74.1147],
  'Ciudad Bolívar': [4.5089, -74.1528],
  Sumapaz: [4.0317, -74.2678],
};

export const CENTRO_BOGOTA: [number, number] = [4.6533, -74.0836];

/** Ícono por categoría (ids sembrados por el backend en TruekeDbContext). */
export const ICONO_CATEGORIA: Record<number, string> = {
  1: 'bag',
  2: 'paquete',
  3: 'rayo',
  4: 'inicio',
  5: 'cuadricula',
  6: 'regalo',
  7: 'hoja',
};
export const iconoCategoria = (id: number | null | undefined): string => ICONO_CATEGORIA[id ?? 7] ?? 'hoja';

export const MOTIVOS_DENUNCIA = [
  { valor: 'Spam', etiqueta: 'Spam o publicidad' },
  { valor: 'Fraude', etiqueta: 'Posible fraude o estafa' },
  { valor: 'ContenidoInapropiado', etiqueta: 'Contenido inapropiado' },
  { valor: 'ArticuloProhibido', etiqueta: 'Artículo prohibido' },
  { valor: 'Acoso', etiqueta: 'Acoso o lenguaje ofensivo' },
  { valor: 'FotoPerfilNoValida', etiqueta: 'Su foto de perfil no muestra a la persona', soloUsuario: true },
  { valor: 'Otro', etiqueta: 'Otro motivo' },
] as const;

/** Niveles por Eco-Puntos ganados participando (los puntos mínimos vienen de la política del backend). */
export type NivelEcoPuntos = 'Semilla' | 'Brote' | 'Arbol' | 'Bosque' | 'Guardian';
export const INFO_NIVEL: Record<NivelEcoPuntos, { etiqueta: string; emoji: string; clase: string }> = {
  Semilla: { etiqueta: 'Semilla', emoji: '🌱', clase: 'insignia-donacion' },
  Brote: { etiqueta: 'Brote', emoji: '🌿', clase: 'insignia-trueke' },
  Arbol: { etiqueta: 'Árbol', emoji: '🌳', clase: 'insignia-trueke' },
  Bosque: { etiqueta: 'Bosque', emoji: '🌲', clase: 'insignia-agua' },
  Guardian: { etiqueta: 'Guardián', emoji: '🛡️', clase: 'insignia-sol' },
};
/** Ícono de cada logro (las claves vienen del backend; uno desconocido usa la estrella). */
export const ICONO_LOGRO: Record<string, string> = {
  'primer-intercambio': 'apreton',
  truekero: 'repeat',
  'corazon-solidario': 'heart',
  'segunda-mano': 'bag',
  'bien-calificado': 'estrella',
  cumplidor: 'checkCirculo',
  'responde-rapido': 'rayo',
  'aliado-fundaciones': 'regalo',
  'cien-kg': 'balanza',
  'primera-campana': 'edificio',
  'un-anio': 'calendario',
  pionero: 'brote',
};
export const iconoLogro = (clave: string | null | undefined) => ICONO_LOGRO[clave ?? ''] ?? 'estrella';
export const infoNivel = (n: string | null | undefined) => INFO_NIVEL[(n as NivelEcoPuntos) ?? 'Semilla'] ?? INFO_NIVEL.Semilla;
