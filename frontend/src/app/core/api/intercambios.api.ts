import { inject, Injectable } from '@angular/core';
import type {
  AjusteRequest,
  CalificacionDto,
  ContraofertaRequest,
  ConversacionDto,
  CrearSolicitudRequest,
  EvidenciaEntregaDto,
  MensajeChatDto,
  SolicitudDto,
} from '../../api/tipos';
import { HttpApi, seg } from './http-api';

@Injectable({ providedIn: 'root' })
export class IntercambiosApi {
  private readonly api = inject(HttpApi);

  solicitar = (r: CrearSolicitudRequest) => this.api.post<SolicitudDto>('/solicitudes', r, { silencioso: true });
  enviadas = () => this.api.get<SolicitudDto[]>('/solicitudes/enviadas');
  recibidas = () => this.api.get<SolicitudDto[]>('/solicitudes/recibidas');
  aceptar = (id: string) => this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/aceptar`);
  /** Otro precio (Compra) u otros objetos de quien solicita (Trueke): pasa el turno a la otra parte. */
  contraofertar = (id: string, r: ContraofertaRequest) =>
    this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/contraoferta`, r, { silencioso: true });
  /** Una parte propone cambiar las unidades (o, el vendedor, el precio por unidad) de una venta ya aceptada. La otra decide. */
  proponerAjuste = (id: string, r: AjusteRequest) =>
    this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/ajuste`, r, { silencioso: true });
  /** Quien NO propuso el ajuste lo acepta (se aplica y se borran las confirmaciones de entrega) o lo rechaza. */
  responderAjuste = (id: string, aceptar: boolean) =>
    this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/ajuste/responder`, { aceptar });
  retirarAjuste = (id: string) => this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/ajuste/retirar`, {});
  rechazar = (id: string, motivo: string | null) =>
    this.api.post<void>(`/solicitudes/${seg(id)}/rechazar`, { motivo });
  cancelar = (id: string) => this.api.post<void>(`/solicitudes/${seg(id)}/cancelar`);
  /** Con foto opcional de la entrega (subida como FotoChat): solo la ven las dos partes y la administración. */
  confirmarEntrega = (id: string, fotoEvidenciaUrl?: string | null) =>
    this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/confirmar-entrega`, fotoEvidenciaUrl ? { fotoEvidenciaUrl } : {});
  evidencias = (id: string) => this.api.get<EvidenciaEntregaDto[]>(`/solicitudes/${seg(id)}/evidencias`);
  noConcretada = (id: string, motivo: string) =>
    this.api.post<SolicitudDto>(`/solicitudes/${seg(id)}/no-concretada`, { motivo });
  calificar = (id: string, estrellas: number, comentario: string | null) =>
    this.api.post<CalificacionDto>(`/solicitudes/${seg(id)}/calificar`, { estrellas, comentario });

  conversaciones = () => this.api.get<ConversacionDto[]>('/conversaciones');
  mensajes = (id: string, antesDe?: string, tamano = 40) =>
    this.api.get<MensajeChatDto[]>(`/conversaciones/${seg(id)}/mensajes`, { params: { antesDe, tamano } });
  /** `fotoUrl`: urlArchivo de una subida tipo FotoChat (con foto, el texto es opcional). */
  enviarMensaje = (id: string, texto: string, respuestaAId: string | null = null, fotoUrl: string | null = null) =>
    this.api.post<MensajeChatDto>(`/conversaciones/${seg(id)}/mensajes`, { texto, respuestaAId, fotoUrl });
  marcarLeida = (id: string) => this.api.post<void>(`/conversaciones/${seg(id)}/leer`, {}, { silencioso: true });
}
