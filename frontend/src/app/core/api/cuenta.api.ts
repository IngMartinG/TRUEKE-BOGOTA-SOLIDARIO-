import { inject, Injectable } from '@angular/core';
import { shareReplay } from 'rxjs';
import type {
  ActualizarPerfilRequest,
  ActualizarPreferenciasAvisosRequest,
  BloqueadoDto,
  PreferenciasAvisosDto,
  SuscripcionPushRequest,
  CalificacionDtoPaginaDto,
  ConceptoPagoDto,
  ConfiguracionPublicaDto,
  CotizacionDto,
  CrearDenunciaRequest,
  CrearPqrRequest,
  DatosFacturacionDto,
  DatosFacturacionRequest,
  DatosPersonalesDto,
  FacturaDto,
  AceptarLegalRequest,
  ConsultarPqrRequest,
  CrearPqrPublicaRequest,
  FechaNacimientoRequest,
  PerfilEmpresaRequest,
  PqrDto,
  ApelacionDto,
  DenunciaCreadaDto,
  DenunciaRecibidaDto,
  EcoPuntosResumenDto,
  MovimientoEcoPuntosDtoPaginaDto,
  EliminarCuentaRequest,
  IniciarPagoRequest,
  InvitacionDto,
  LogroDto,
  NotificacionDtoPaginaDto,
  PagoEstadoDto,
  PagoIniciadoDto,
  PerfilUsuarioDto,
  PoliticaEcoPuntosDto,
  PublicacionDtoPaginaDto,
  SolicitarSubidaRequest,
  SubidaArchivoDto,
  UsuarioDto,
  DatosOferenteDto,
  DatosOferenteRequest,
} from '../../api/tipos';
import { HttpApi, seg } from './http-api';

@Injectable({ providedIn: 'root' })
export class CuentaApi {
  private readonly api = inject(HttpApi);

  configuracion = () => this.api.get<ConfiguracionPublicaDto>('/configuracion', { silencioso: true });

  yo = () => this.api.get<UsuarioDto>('/usuarios/yo');
  registrarFechaNacimiento = (r: FechaNacimientoRequest) => this.api.put<UsuarioDto>('/usuarios/yo/fecha-nacimiento', r, { silencioso: true });
  aceptarLegal = (r: AceptarLegalRequest) => this.api.put<UsuarioDto>('/usuarios/yo/aceptar-legal', r, { silencioso: true });
  actualizarPerfil = (r: ActualizarPerfilRequest) => this.api.put<UsuarioDto>('/usuarios/yo', r, { silencioso: true });
  bloquear = (id: string) => this.api.post<void>(`/usuarios/${seg(id)}/bloqueo`, {});
  desbloquear = (id: string) => this.api.delete<void>(`/usuarios/${seg(id)}/bloqueo`);
  bloqueados = () => this.api.get<BloqueadoDto[]>('/usuarios/yo/bloqueados');
  preferenciasAvisos = () => this.api.get<PreferenciasAvisosDto>('/usuarios/yo/preferencias-avisos');
  guardarPreferenciasAvisos = (p: ActualizarPreferenciasAvisosRequest) =>
    this.api.put<PreferenciasAvisosDto>('/usuarios/yo/preferencias-avisos', p);
  /** Respuesta al aviso «¿Quieres recibir novedades?»: aceptar guarda el consentimiento; «no, gracias» no se vuelve a preguntar. */
  responderNovedades = (acepta: boolean) => this.api.post<UsuarioDto>('/usuarios/yo/novedades', { acepta });
  cambiarFoto =(url: string) => this.api.put<UsuarioDto>('/usuarios/yo/foto', { url }, { silencioso: true });
  quitarFoto = () => this.api.delete<UsuarioDto>('/usuarios/yo/foto');
  registrarPush = (s: SuscripcionPushRequest) => this.api.put<void>('/push/suscripciones', s, { silencioso: true });
  bajaPush = (endpoint: string) => this.api.post<void>('/push/suscripciones/baja', { endpoint }, { silencioso: true });
  actualizarEmpresa =(r: PerfilEmpresaRequest) => this.api.put<UsuarioDto>('/usuarios/yo/empresa', r, { silencioso: true });

  /** Registro de vendedor (Ley 1480, art. 53); null si aún no lo tiene (204). */
  miRegistroVendedor = () => this.api.get<DatosOferenteDto | null>('/usuarios/yo/oferente');
  registrarVendedor = (r: DatosOferenteRequest) => this.api.put<UsuarioDto>('/usuarios/yo/oferente', r, { silencioso: true });

  datosFacturacion = () => this.api.get<DatosFacturacionDto>('/cuenta/facturacion');
  guardarFacturacion = (r: DatosFacturacionRequest) =>
    this.api.put<DatosFacturacionDto>('/cuenta/facturacion', r, { silencioso: true });
  borrarFacturacion = () => this.api.delete<void>('/cuenta/facturacion');
  facturas = () => this.api.get<FacturaDto[]>('/cuenta/facturas');

  crearPqr = (r: CrearPqrRequest) => this.api.post<PqrDto>('/pqr', r, { silencioso: true });
  misPqr = () => this.api.get<PqrDto[]>('/pqr/mias');
  /** PQRS pública, sin cuenta (con captcha). */
  crearPqrPublica = (r: CrearPqrPublicaRequest) => this.api.post<PqrDto>('/pqr/publica', r, { silencioso: true });
  consultarPqr = (r: ConsultarPqrRequest) => this.api.post<PqrDto>('/pqr/consultar', r, { silencioso: true });
  misDatos = () => this.api.get<DatosPersonalesDto>('/usuarios/yo/datos');
  eliminarCuenta = (r: EliminarCuentaRequest) => this.api.post<void>('/usuarios/yo/eliminar', r, { silencioso: true });

  perfil = (id: string) => this.api.get<PerfilUsuarioDto>(`/usuarios/${seg(id)}/perfil`, { silencioso: true });
  publicacionesDe = (id: string, pagina = 1, tamano = 12) =>
    this.api.get<PublicacionDtoPaginaDto>(`/usuarios/${seg(id)}/publicaciones`, { params: { pagina, tamano } });
  calificacionesDe = (id: string, pagina = 1, tamano = 10) =>
    this.api.get<CalificacionDtoPaginaDto>(`/usuarios/${seg(id)}/calificaciones`, { params: { pagina, tamano } });

  readonly politica$ = this.api.get<PoliticaEcoPuntosDto>('/eco-puntos/politica').pipe(shareReplay(1));
  resumenPuntos = () => this.api.get<EcoPuntosResumenDto>('/eco-puntos/resumen');
  invitacion = () => this.api.get<InvitacionDto>('/eco-puntos/invitacion', { silencioso: true });
  logros = () => this.api.get<LogroDto[]>('/eco-puntos/logros', { silencioso: true });
  activarPruebaPremium = () => this.api.post<EcoPuntosResumenDto>('/planes/prueba-premium', {}, { silencioso: true });
  movimientosPuntos = (pagina = 1, tamano = 10) =>
    this.api.get<MovimientoEcoPuntosDtoPaginaDto>('/eco-puntos/movimientos', { params: { pagina, tamano } });
  cotizacion = (concepto: ConceptoPagoDto) =>
    this.api.get<CotizacionDto>('/eco-puntos/cotizacion', { params: { concepto } });

  iniciarPago = (r: IniciarPagoRequest) => this.api.post<PagoIniciadoDto>('/pagos/iniciar', r, { silencioso: true });
  estadoPago = (ref: string) => this.api.get<PagoEstadoDto>(`/pagos/${seg(ref)}`, { silencioso: true });
  simularPago = (ref: string, aprobado: boolean) =>
    this.api.post<PagoEstadoDto>(`/pagos/${seg(ref)}/simular`, {}, { params: { aprobado } });

  notificaciones = (soloNoLeidas = false, pagina = 1, tamano = 20, silencioso = false) =>
    this.api.get<NotificacionDtoPaginaDto>('/notificaciones', { params: { soloNoLeidas, pagina, tamano }, silencioso });
  totalNoLeidas = () => this.api.get<number>('/notificaciones/no-leidas/total', { silencioso: true });
  leerNotificacion = (id: string) => this.api.post<void>(`/notificaciones/${seg(id)}/leer`, {}, { silencioso: true });
  leerTodas = () => this.api.post<void>('/notificaciones/leer-todas');

  solicitarSubida = (r: SolicitarSubidaRequest) =>
    this.api.post<SubidaArchivoDto>('/archivos/subidas', r, { silencioso: true });
  denunciar = (r: CrearDenunciaRequest) => this.api.post<DenunciaCreadaDto>('/denuncias', r, { silencioso: true });
  denunciasRecibidas = () => this.api.get<DenunciaRecibidaDto[]>('/denuncias/recibidas');
  apelar = (resolucionId: string, texto: string) =>
    this.api.post<ApelacionDto>(`/denuncias/recibidas/${seg(resolucionId)}/apelacion`, { texto }, { silencioso: true });
}
