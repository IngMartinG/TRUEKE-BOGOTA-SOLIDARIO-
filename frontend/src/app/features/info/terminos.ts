import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ConfigService } from '../../core/config.service';
import { DocumentoLegal, type SeccionLegal } from './documento-legal';
import { datosResponsable } from './responsable';

/** Términos de uso. Los datos del prestador llegan de la configuración de la API (el repositorio es público). */
@Component({
  imports: [DocumentoLegal],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <app-documento-legal
      titulo="Términos de uso"
      subtitulo="Reglas para usar Trueke Bogotá Solidario y convivir en la comunidad"
      [version]="legal()?.versionTerminos"
      [vigenteDesde]="legal()?.fechaVigenciaTerminos"
      [secciones]="secciones()"
    />
  `,
})
export default class Terminos {
  private readonly config = inject(ConfigService);
  protected readonly legal = this.config.legal;

  protected readonly secciones = computed<SeccionLegal[]>(() => {
    const r = datosResponsable(this.legal());
    return [
      {
        titulo: 'Quién presta el servicio',
        parrafos: [
          `Trueke Bogotá Solidario es un servicio prestado por ${r.identificacion}, con domicilio en ${r.domicilio}. Contacto: ${r.correo}${r.telefono ? ` · ${r.telefono}` : ''} y el formulario de PQRS de la plataforma.`,
          'Al crear tu cuenta aceptas estos términos. La autorización para tratar tus datos personales se da por separado, en la política de tratamiento de datos.',
        ],
      },
      {
        titulo: 'Qué es la plataforma',
        parrafos: [
          'Es un portal de contacto (Ley 1480 de 2011, art. 53) que conecta a personas en Colombia para intercambiar (trueke), vender de segunda mano o donar objetos. La plataforma no es vendedora, compradora ni intermediaria de los acuerdos entre usuarios: no es dueña de los objetos, no los revisa físicamente ni garantiza su estado.',
          'Cada persona declara el estado del objeto (nuevo, usado, reparado…) y responde por la veracidad de lo que publica y por cumplir lo que acuerda. Para vender se exige, una sola vez, el registro de vendedor: nombre, documento, dirección de notificaciones y teléfono (Ley 1480, art. 53). No se muestra a la comunidad; solo se entrega a quien te compró y reclama, o a la autoridad. Quien vende de forma habitual debe además identificarse: para tener más de 5 artículos a la venta al mismo tiempo, o más de 20 unidades en total, se exige la identidad verificada o el plan Empresa (con NIT).',
        ],
      },
      {
        titulo: 'Solo para mayores de 18 años',
        parrafos: [
          'Solo pueden usar la plataforma personas mayores de 18 años. Al crear la cuenta registras tu fecha de nacimiento y declaras que es verdadera. Las cuentas de menores de edad se suprimen.',
        ],
      },
      {
        titulo: 'Tu cuenta y su seguridad',
        parrafos: [
          'Debes dar información veraz (nombre y apellido reales) y mantenerla actualizada. Cada persona puede tener una sola cuenta. Cuida tu contraseña, activa la verificación en dos pasos y avísanos si sospechas que alguien entró a tu cuenta: eres responsable de lo que se haga desde ella.',
          'Para publicar, solicitar, chatear y pagar se exige el correo verificado y una foto de perfil donde se vea tu cara.',
        ],
      },
      {
        titulo: 'Fundaciones verificadas',
        parrafos: [
          'Una cuenta que representa a una entidad sin ánimo de lucro puede pedir, sin costo, la insignia «Fundación verificada». Para eso declara que es su representante legal o que este la autorizó, y envía la razón social, el NIT y el certificado de existencia y representación legal de la Cámara de Comercio. El equipo lo revisa y puede aprobar o rechazar la solicitud explicando el motivo.',
          'La insignia solo indica que revisamos esos documentos: no es un aval de la gestión de la entidad ni de cómo usa lo que recibe. La cuenta sigue las mismas reglas que las demás (también puede truekear y vender) y donarle a una fundación da los mismos Eco-Puntos que cualquier donación.',
          'Retiramos la insignia, con aviso del motivo, si la entidad deja de existir, si los datos no eran ciertos o si se usa para engañar a la comunidad; en los casos graves, además, se aplica la moderación de la cuenta.',
        ],
      },
      {
        titulo: 'Empresas, campañas e informes de impacto',
        parrafos: [
          'Una cuenta puede registrar a una empresa (persona jurídica) declarando que es su representante legal o que este la autorizó, con la razón social, el NIT y el certificado de existencia y representación legal de la Cámara de Comercio. El equipo lo revisa y puede aprobar o rechazar el registro explicando el motivo. El servicio para empresas se acuerda aparte, por cotización; la plataforma no cobra nada por registrarla.',
          'Una vez verificada, sus Admin invitan a otras cuentas con un enlace de un solo uso y crean campañas. Cada miembro sigue siendo responsable de sus publicaciones e intercambios y las reglas de la comunidad no cambian por pertenecer a una empresa.',
          'Los informes de impacto los emite el equipo de Trueke con la metodología publicada y solo cuentan las entregas que confirmaron las dos partes. Son estimaciones, no una certificación ni una verificación de tercera parte, y no identifican a las personas que recibieron los objetos.',
          'Retiramos la verificación, con aviso del motivo, si la empresa deja de existir, si los datos no eran ciertos o si usa la plataforma para engañar; los informes ya emitidos se conservan.',
        ],
      },
      {
        titulo: 'Publicaciones inactivas',
        parrafos: [
          'Para que el catálogo muestre solo lo que de verdad está disponible, si una publicación pasa 30 días sin actividad (sin editarla, impulsarla, confirmarla ni recibir solicitudes) te preguntamos si sigue disponible, con una notificación y, si tienes activos los avisos de intercambios, un correo.',
          'Si no respondes en los 7 días siguientes, la pausamos: sale del catálogo, pero no se borra y puedes reactivarla desde Mis publicaciones cuando quieras. Las publicaciones pausadas siguen contando para el límite de tu plan.',
        ],
      },
      {
        id: 'prohibidas',
        titulo: 'Publicaciones prohibidas',
        parrafos: ['Solo puedes publicar objetos propios, legales y en el estado que describes. Está prohibido publicar:'],
        lista: [
          'Armas, municiones, explosivos y sus partes.',
          'Medicamentos, sustancias controladas, drogas y productos de uso médico que requieran registro sanitario o fórmula.',
          'Animales vivos.',
          'Alimentos perecederos o preparados.',
          'Productos ilegales, robados, de contrabando, falsificados o que infrinjan derechos de autor o marcas.',
          'Datos personales de terceros (documentos, fotos o información de otras personas sin su autorización).',
          'Contenido sexual, violento, discriminatorio u ofensivo, y publicaciones engañosas o de estafa.',
          'Servicios, inmuebles o cualquier cosa que no sea un objeto que puedas entregar.',
          'Por higiene, ropa interior, medias y trajes de baño usados: solo se pueden publicar en estado «Nuevo». Una publicación de estos artículos que declare otro estado se rechaza o pasa a revisión hasta que se corrija o se retire.',
        ],
      },
      {
        titulo: 'Mercancía nueva',
        parrafos: [
          'La plataforma está pensada para objetos de segunda mano, pero también permite publicar mercancía nueva: productos que se venden como nuevos, de ordinario por negocios o personas que los comercializan. Se marcan con la insignia «Producto nuevo» y se distinguen de un objeto sin usar que una persona ya tenía; no cuentan como segunda mano ni suman kilos ni CO₂ en las cifras de impacto.',
          'Quien vende mercancía nueva es el único responsable de ofrecerla en las condiciones que informa: la garantía legal, el derecho de retracto en las ventas a distancia y demás obligaciones del Estatuto del Consumidor (Ley 1480 de 2011) están a cargo del vendedor, no de la plataforma, que solo pone en contacto a las partes. El vendedor debe informar con veracidad las características, el precio y las condiciones de entrega, y atender los reclamos del comprador.',
        ],
      },
      {
        id: 'varias-unidades',
        titulo: 'Varias unidades de un mismo producto',
        parrafos: [
          'Quien vende mercancía nueva con varias unidades iguales puede publicarlas juntas, indicando cuántas tiene; el precio publicado es entonces el de cada unidad. La publicación sigue en el catálogo mientras queden unidades. Cuando se agotan sale del catálogo sin borrarse, y vuelve si el vendedor repone o si una venta no se concreta. Una publicación agotada sigue contando para el límite de tu plan.',
          'El vendedor declara cuántas unidades tiene y responde por tenerlas y entregarlas: la plataforma no verifica inventarios ni existencias. Una publicación con varias unidades no se puede ofrecer a cambio en un trueke.',
          'Quien compra elige cuántas unidades quiere y paga el precio publicado por cada una. Si pide varias y quiere una rebaja, puede conversarlo por el chat; solo el vendedor puede cambiar el precio de esa venta, y el comprador debe aceptarlo. Cuando el vendedor acepta una solicitud se apartan las unidades pedidas; si la venta no se concreta, vuelven a estar disponibles.',
          'Una venta aceptada se puede ajustar antes de culminar: cualquiera de las dos partes puede proponer otras unidades (por ejemplo, las que de verdad se entregaron) y el vendedor puede proponer otro precio por unidad mientras nadie haya confirmado la entrega. Nada cambia hasta que la otra parte lo acepta; mientras tanto no se puede confirmar la entrega, y si se acepta, las dos partes deben confirmar la entrega de nuevo. Se pueden proponer hasta 3 ajustes por venta. Las unidades y el precio acordados quedan registrados en la plataforma como parte de lo acordado, pero el pago se hace directamente entre las partes, como en cualquier compra.',
          'El contador «unidades vendidas» de una publicación es informativo: suma solo las entregas que confirmaron las dos partes dentro de la plataforma. No incluye lo vendido por fuera, no es una certificación ni una garantía de la calidad del producto o del vendedor, y no reemplaza las calificaciones.',
          'Para evitar que se use para vender de forma habitual sin identificarse, quien no tenga la identidad verificada ni el plan Empresa puede tener hasta 20 unidades a la venta al mismo tiempo, sumando todas sus publicaciones (un objeto único cuenta como una unidad).',
        ],
      },
      {
        titulo: 'Trueke con dinero para completar el valor',
        parrafos: [
          'En un trueke, cualquiera de las dos partes puede proponer, además de uno o más objetos, un monto en pesos para completar la diferencia de valor, indicando quién le paga a quién. Si no se ofrece ningún objeto no es un trueke sino una compra, y en las donaciones no se admite.',
          'Ese dinero se acuerda y se paga directamente entre las partes, por el medio que elijan. La plataforma no lo recibe, no lo custodia, no lo verifica ni garantiza que se pague: solo lo anota como parte de la propuesta. Por eso te recomendamos pagarlo en persona al momento de la entrega y coordinar todo por el chat de la plataforma, que queda como constancia de lo acordado. El dinero no da Eco-Puntos adicionales: el intercambio cuenta como trueke.',
        ],
      },
      {
        titulo: 'Eco-Puntos',
        parrafos: [
          'Los Eco-Puntos son un crédito de servicios dentro de la plataforma, sin valor monetario: no se pueden retirar, transferir, vender ni convertir en dinero, y no se reembolsan en dinero. Si cierras tu cuenta o es suspendida por fraude, se pierden.',
          'Se ganan cuando ambas partes confirman la entrega de un intercambio (máximo 5 al día y una vez cada 30 días con la misma persona), al confirmar el correo de una cuenta nueva y al invitar a alguien que completa su primer intercambio (20 Eco-Puntos para cada persona; no cuenta si ese primer intercambio es con quien invitó, y quien invita recibe puntos por máximo 10 invitaciones cada 30 días). Las recargas compran Eco-Puntos con dinero (100 pesos = 1 Eco-Punto). Una venta de varias unidades en una misma solicitud cuenta como un solo intercambio: da los puntos de una venta, no los de cada unidad.',
          'Se usan para impulsar publicaciones y para obtener descuentos en los servicios pagos. Crear varias cuentas o simular intercambios para obtener puntos o reputación es causa de suspensión y de la pérdida de los puntos.',
        ],
      },
      {
        titulo: 'Pagos, facturación y planes',
        parrafos: [
          'Los servicios opcionales (destacar, verificar la identidad, planes Premium y Empresa y recargas de Eco-Puntos) se pagan con Wompi. Destacar y verificar también se pueden pagar, en parte o del todo, con Eco-Puntos (1 punto = 100 pesos), solo si la persona lo elige. Las recargas parten de 5.000 pesos, y los paquetes de 10.000, 20.000 y 50.000 pesos suman Eco-Puntos de bono. Lo pagado del todo con puntos no genera cobro ni factura.',
          'Los precios están en pesos colombianos e incluyen el IVA. Cada pago aprobado genera una factura electrónica: puedes registrar tus datos de facturación en tu cuenta; si no lo haces, se emite a "consumidor final".',
          'La plataforma nunca procesa pagos entre usuarios: los acuerdos de compra, y el dinero que se suma en un trueke, se pagan directamente entre las partes, que acuerdan el medio de pago y la entrega.',
          'Los planes Premium y Empresa se pagan por 30 días o, con el plan anual, por 365 días en un solo pago. No se renuevan automáticamente: te avisamos antes del vencimiento. Si renuevas antes, los días se suman al periodo actual.',
        ],
      },
      {
        id: 'retracto',
        titulo: 'Retracto y reversión del pago',
        parrafos: [
          'Derecho de retracto (Ley 1480, art. 47): puedes desistir de un servicio pagado dentro de los 5 días hábiles siguientes a la compra. No aplica a servicios cuya prestación ya comenzó con tu consentimiento (por ejemplo, un destacado ya activo o una verificación ya resuelta). Si procede, devolvemos el dinero y se retira el beneficio.',
          'Reversión del pago (Ley 1480, art. 51): si el pago fue por fraude, no lo autorizaste o el servicio no se prestó, puedes pedir la reversión dentro de los 5 días hábiles siguientes a la fecha en que conociste el problema. También puedes pedirla al emisor de tu medio de pago.',
          'El retracto y la reversión se piden en Cuenta → Soporte y PQR, indicando el pago. Cualquier petición, queja o reclamo también se puede radicar, sin cuenta, en la página de PQRS. Respondemos por escrito en máximo 15 días hábiles.',
        ],
      },
      {
        titulo: 'Tu contenido y nuestra marca',
        parrafos: [
          'Lo que publicas (fotos, textos, comentarios) sigue siendo tuyo. Al publicarlo nos das una licencia gratuita y no exclusiva para mostrarlo, adaptarlo al formato de la plataforma (por ejemplo, reducir el tamaño de las fotos) y compartir su vista previa en redes, mientras esté publicado. Declaras que tienes derecho a publicarlo.',
          'El nombre, el logo, el diseño y el código de Trueke Bogotá Solidario pertenecen a su titular y no pueden usarse sin autorización.',
        ],
      },
      {
        id: 'conducta',
        titulo: 'Conducta, moderación y debido proceso',
        parrafos: [
          'Trata a los demás con respeto, cumple lo que acuerdas y usa el chat interno para coordinar: no compartas datos personales ni pidas pagos por fuera de lo acordado. Te recomendamos hacer las entregas en lugares públicos y seguros.',
          'Para proteger a la comunidad, cada mensaje del chat pasa por una revisión automática, sin que nadie lo lea: no se envían los mensajes que ofrecen armas, explosivos, drogas o medicamentos controlados, y los que comparten teléfonos, correos, enlaces o invitan a seguir por fuera de la plataforma se envían con un aviso de seguridad y quedan marcados. El equipo de moderación solo puede leer un mensaje marcado o denunciado, junto con los mensajes de alrededor para entender el contexto, y cada lectura queda registrada.',
          'Cualquier persona puede denunciar una publicación, un comentario, un mensaje o una cuenta. El equipo de moderación revisa la denuncia y puede ocultar el contenido o suspender la cuenta. A la persona denunciada se le avisa la decisión sin revelar quién la denunció, y puede apelar dentro de los 15 días siguientes; la apelación la resuelve un moderador distinto.',
          'Las infracciones graves (estafa, suplantación, contenido ilegal) o repetidas pueden llevar a la suspensión definitiva de la cuenta.',
        ],
      },
      {
        titulo: 'Responsabilidad',
        parrafos: [
          'Respondemos por los servicios que prestamos y cobramos directamente (destacados, verificación, planes y recargas) y por el funcionamiento de la plataforma conforme a la ley.',
          'Como portal de contacto, no respondemos por el estado, la calidad, la legalidad o la entrega de los objetos acordados entre usuarios, ni por el incumplimiento de esos acuerdos. Sí colaboramos con las autoridades y con las personas afectadas, entregando la información que la ley permita, y retiramos el contenido que incumpla estos términos.',
          'Nada de lo anterior limita los derechos que la ley te reconoce como consumidor.',
        ],
      },
      {
        titulo: 'Comercio electrónico',
        parrafos: [
          'Los mensajes de datos, aceptaciones electrónicas (como marcar una casilla) y registros de la plataforma tienen validez y fuerza probatoria (Ley 527 de 1999). Guardamos la versión de estos términos y de la política que aceptaste y la fecha en que lo hiciste.',
        ],
      },
      {
        titulo: 'Cambios a estos términos',
        parrafos: [
          'Podemos actualizar estos términos para reflejar cambios en el servicio o en la ley. Publicaremos la nueva versión con su fecha de vigencia y te pediremos aceptarla antes de seguir usando la plataforma. Si no estás de acuerdo, puedes descargar tus datos y eliminar tu cuenta.',
        ],
      },
      {
        titulo: 'Ley aplicable y jurisdicción',
        parrafos: [
          'Estos términos se rigen por la ley colombiana. Las controversias se resolverán ante los jueces de Bogotá D.C., sin perjuicio de tu derecho como consumidor a acudir a la Superintendencia de Industria y Comercio o a los jueces de tu domicilio.',
          `Versión ${r.versionTerminos}, vigente desde el ${r.vigenciaTerminos}.`,
        ],
      },
    ];
  });
}
