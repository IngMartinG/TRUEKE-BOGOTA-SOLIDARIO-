# Estado del proyecto — Trueke Bogotá Solidario (actualizado el 2026-11-06)

## Hecho — backend completo para conectar el front
**Base:**
- arquitectura por capas;
- catálogo con geolocalización y comentarios;
- SignalR + Redis;
- migraciones;
- Docker;
- CI;
- contrato OpenAPI y ProblemDetails.

**Seguridad y cuentas:**
- refresh token rotativo en cookie HttpOnly;
- verificación de correo y recuperación de clave;
- login con Google;
- **2FA TOTP** obligatoria para administración;
- **captcha con Cloudflare Turnstile** (sin cookies de seguimiento);
- Habeas Data (Ley 1581).

**Funcionalidad:**
- perfil público;
- editar publicaciones y hasta 5 fotos (subida directa con URL firmada);
- chat interno;
- **confirmación de entrega por ambas partes** con cierre automático (7 y 30 días);
- **calificaciones**;
- **favoritos**;
- orden y filtros;
- notificaciones persistentes;
- denuncias.

**Administración:**
- suspender o reactivar cuentas con jerarquía de roles;
- búsqueda de usuarios;
- pagos en revisión y registro de reembolsos;
- verificaciones y roles.

**Operación:**
- correo por la API HTTPS de Brevo (o SMTP con TLS);
- correos HTML;
- tarea horaria de cierre y purga;
- pruebas contra la base real (Testcontainers; hoy PostgreSQL) obligatorias en el CI.

## Hecho el 2026-10-03 — escala nacional, monetización y seguridad
- **Colombia completa:** 33 departamentos y 1.122 municipios (DANE-DIVIPOLA), filtros por departamento/municipio, registro y perfil con municipio.
- **Estado del producto** obligatorio al publicar (nuevo, como nuevo, usado, usado con detalles, reparado, para repuestos) y filtro en el catálogo.
- **Privacidad de fotos:** se eliminan EXIF/GPS y metadatos al publicar.
- **Anti-farmeo:** correo canónico, correos desechables, bono al verificar, límite por pareja y calificaciones que no inflan el promedio.
- **Monetización:** impulsar con Eco-Puntos, plan Empresa con beneficios reales, estadísticas por publicación, vitrina de destacadas, recordatorio de vencimiento, límite de ventas sin identidad (Ley 1480 art. 53).
- **Facturación electrónica** (registro de cada venta, IVA, cola de emisión y CSV), **PQR** (retracto y reversión), **tablero de ingresos** y CSV contable.
- **Reembolsos que revierten el beneficio.**
- **Infra:** límite de peticiones distribuido (Redis), proxies confiables, CodeQL, Dependabot y ZAP.

**Estado de verificación:** 216 pruebas aprobadas y 6 de SQL Server que corren en el CI (incluye aplicar la migración nueva sobre datos existentes); `-warnaserror` limpio; sin paquetes vulnerables. Front: lint, 13 pruebas y build de producción en verde.

## Hecho el 2026-10-04 — respuestas en el chat y denuncias con debido proceso
- **Responder un mensaje en particular** (como en WhatsApp): deslizar a la derecha en el celular o botón "Responder" con el mouse; la respuesta muestra la cita y al tocarla lleva al original.
- **Denuncias escuchando a ambas partes:** si el moderador la considera procedente, la persona denunciada recibe el aviso (sin saber quién la denunció) y tiene 15 días para contar su versión una vez. Otro moderador (o un SuperUsuario) revisa la apelación; si la acepta, el contenido vuelve a mostrarse y también se avisa a quienes denunciaron. Pantallas: Cuenta → "Reportes sobre ti" y Moderación → "Apelaciones".
- Migración `ChatRespuestasYApelaciones` (solo columnas que admiten nulos y una tabla nueva). 227 pruebas en verde (incluye SQL Server real).

## Hecho el 2026-10-04 (segunda tanda)
- **Sesión estable:** ya no se cierra por un corte de red, un servidor reiniciándose o varias pestañas renovando a la vez; se renueva al volver a la pestaña o despertar el equipo.
- **Chat estilo WhatsApp:** ✓ enviado, ✓✓ entregado, ✓✓ celeste leído, "escribiendo…" y "en línea" (presencia en memoria o en Redis).
- **Foto de perfil** (sin GPS ni metadatos).
- **Diseño adaptable** a celular, tablet y PC (sin desbordes de 360 a 1440 px) y botón **Volver** en las pantallas secundarias.
- **Pagos y facturas:** explica para qué sirve; los datos fiscales son opcionales.
- **Bloquear usuarios**, **preferencias de avisos por correo** y **Centro de ayuda**.
- Migraciones `ChatEstadosYPresencia`, `FotoPerfil`, `BloqueosYPreferenciasAvisos`. 234 pruebas en verde (incluye SQL Server real); front: 15 pruebas y build de producción.

## Hecho el 2026-10-04 (tercera tanda)
- **Logo oficial** en la app, favicon e íconos.
- **Repositorio ordenado:** C4 reescrito con la arquitectura real, lo académico archivado en `docs/historico/`, script de migraciones al día, READMEs actualizados.

## Hecho el 2026-10-09 — front en GitHub Pages
- Workflow `.github/workflows/frontend-pages.yml`: compila el front con la subcarpeta del repo y lo publica en https://ingmarting.github.io/TRUEKE-BOGOTA-SOLIDARIO-/ (con `404.html` para que las rutas profundas carguen).
- El front ya no asume la raíz del dominio (`config.json`, manifiesto e imagen para redes son relativos).
- **Falta:** publicar el backend. Ya está todo preparado (`render.yaml` + `API_URL` en el workflow de Pages); solo faltan las cuentas y llaves: ver [`docs/DESPLIEGUE.md`](DESPLIEGUE.md).

- **ImageSharp 3.1.12 tuvo 5 avisos nuevos (2026-10-07)**, corregidos solo en la v4 (exige licencia). Primero se mitigó y se suprimieron con justificación; ese mismo día se resolvió del todo (ver la sección siguiente).

## Hecho el 2026-10-09 — fotos con SkiaSharp
- `ProcesadorImagenes` pasa de ImageSharp a **SkiaSharp 4.153** (MIT, sin llave) con binarios nativos de Linux sin dependencias del sistema. Mismo comportamiento: orientación del EXIF, máximo 1.600 px, sin metadatos, protección contra bombas de descompresión. Ahora además decodifica las fotos grandes ya reducidas (menos memoria) y rechaza explícitamente GIF/BMP/ICO aunque vengan con extensión de foto.
- Sin avisos suprimidos: `backend/Directory.Build.props` queda vacío (el mecanismo sigue disponible) y la auditoría de paquetes está limpia.
- 238 pruebas en verde (incluye SQL Server real); las del procesador también se corrieron en Linux (contenedor del SDK).

## Hecho el 2026-10-10 — varias personas interesadas por publicación
- Antes, la primera solicitud sacaba la publicación del catálogo y bloqueaba a los demás aunque no se concretara. Ahora varias personas pueden solicitarla y conversar; la publicación sigue visible con *"N personas interesadas"* hasta que el dueño **acepta** a una. Ahí queda **reservada** y las demás pasan a **lista de espera**. Si no se concreta, vuelve al catálogo y se avisa a la lista; si se completa, se otorgan los Eco-Puntos y la lista se cierra con aviso.
- Con interesados no se puede editar la publicación (nadie recibe algo distinto de lo que pidió). Cancelarla avisa a todas las personas interesadas.
- Migración de datos `LiberarPublicacionesSinAceptada`: las publicaciones que el sistema viejo dejó "en negociación" sin nadie aceptado vuelven a estar disponibles. 252 pruebas en verde, 6 nuevas en `ListaDeEsperaTests`.

## Hecho el 2026-10-10 — confianza: fotos y perfil
- **Foto de perfil obligatoria** (con el correo verificado) para publicar, editar, impulsar, solicitar, aceptar, chatear y pagar; la API responde 403 con `codigo: "foto_requerida"` y el front lleva a subirla. Comentar y denunciar no la exigen.
- **Localidad obligatoria** para lo mismo (2026-10-23): las cuentas creadas con Google quedan en "Sin especificar" hasta escribirla; la API responde 403 con `codigo: "localidad_requerida"` y el front lleva al perfil.
- **Foto de Google automática:** al entrar con Google sin foto propia se copia la de Google a 512 px (solo `*.googleusercontent.com`, sin redirecciones, con límite de tamaño y tiempo; si falla, el login sigue).
- **Visor de fotos** a pantalla completa (flechas, teclado, deslizar, zoom) en las publicaciones y en la foto de perfil.
- **Perfil público con señales de confianza:** correo e identidad verificados, 2FA, Google, en línea, intercambios completados, % concretados y tiempo típico de respuesta (último año), y distribución de estrellas. Sin datos privados.
- 259 pruebas del backend y 25 del front.

## Hecho el 2026-10-10 — miniaturas de fotos y CDN opcional
- Cada foto limpia se publica con una **miniatura WEBP de 640 px** (`.min.webp`, decodificada una sola vez con SkiaSharp). Tarjetas del catálogo, mis publicaciones, tiras de fotos y avatares usan la miniatura; el detalle y el visor, la foto grande. Si una miniatura no carga, el front usa la original.
- `MiniaturasHostedService`: al arrancar crea las miniaturas faltantes (fotos anteriores). Al borrar la foto de perfil se borra también su miniatura.
- **CDN opcional** (`Almacenamiento:CdnUrl`, apagada): `GET /configuracion` publica `imagenesOrigenUrl`/`imagenesCdnUrl` y el front reescribe solo para mostrar. Opciones y costos en `docs/DESPLIEGUE.md` §3.1.
- 267 pruebas del backend y 28 del front.

## Hecho el 2026-10-10 — búsqueda mejorada
- Cada publicación guarda su texto normalizado (`TituloBusqueda`, `TextoBusqueda`: minúsculas, sin tildes, con título, descripción, estado y categoría). Migración `BusquedaNormalizada`; las publicaciones existentes se rellenan al arrancar.
- La consulta se parte en palabras (sin "de", "la", "para"…, plurales simples al singular, máximo 6) y TODAS deben estar como inicio de palabra: "camara" encuentra "Cámara", "bicicletas rojas" encuentra "Bicicleta roja de montaña" y "sol" no encuentra "consola".
- Con texto, primero salen las publicaciones con más palabras en el título; después, destacadas y recientes.
- `GET /publicaciones/sugerencias` (anónimo): autocompletar con títulos de publicaciones visibles, sin repetidos. Buscador accesible (flechas, Enter, Escape) en el catálogo y el encabezado.
- Costo $0 (misma Azure SQL). Si el catálogo llega a decenas de miles de publicaciones, evaluar Full-Text Search de Azure SQL (incluido) o Azure AI Search (~US$75/mes en el plan básico).
- 280 pruebas del backend y 30 del front.

## Hecho el 2026-10-10 — vista previa al compartir
- `index.html`: `og:url`, `og:site_name`, `og:image:alt` y `twitter:card`; el workflow de Pages los deja con URL absoluta (variable opcional `FRONT_URL`).
- `GET /compartir/publicaciones/{id}` (anónimo, fuera de `/api/v1` y del OpenAPI): HTML con Open Graph (título, "Compra · $50.000 · Kennedy, Bogotá", descripción en una línea de máx. 200 caracteres) que redirige a la publicación. `…/imagen.jpg`: JPEG de 1200×630 recortado al centro desde la foto ya limpia (solo se leen fotos del contenedor propio: sin SSRF). Lo no público muestra la vista general.
- El botón *Compartir* del detalle usa ese enlace. `Urls__Api` en `render.yaml`. Costo $0.
- 286 pruebas del backend y 30 del front.

## Hecho el 2026-10-10 — monitoreo (quitado el 2026-10-18 al salir de Azure)
- `Presentacion/Monitoreo/Telemetria.cs`: Application Insights (OpenTelemetry, `Azure.Monitor.OpenTelemetry.AspNetCore` 1.6.0) con rol `trueke-api`, sin `/health`, logs del framework desde Warning, muestreo configurable (`Monitoreo:Muestreo`) y un procesador que quita la query string de todas las URLs (token del hub, llaves de terceros).
- `APPLICATIONINSIGHTS_CONNECTION_STRING` como secreto en `render.yaml`. Guía del portal con tope diario de 0,15 GB (nunca pasa los 5 GB gratis) y alertas en `docs/DESPLIEGUE.md` §7.1.
- Decisión: **sin chequeo de disponibilidad en la fase gratis** (mantendría despierta la API y agotaría la cuota de Azure SQL en 1-2 días). Listo para el plan pago en §7.2.
- 288 pruebas del backend.

## Hecho el 2026-10-10 — pruebas de punta a punta (Playwright)
- `frontend/e2e/`: 6 pruebas en PC y celular (12 corridas) contra las imágenes Docker de producción (API, front con nginx, SQL Server con migraciones, Redis). Correo por SMTP con STARTTLS real a Mailpit (CA de un solo uso con CRL), fotos en Azurite y pagos simulados. **La app no tiene ningún modo especial para pruebas.**
- Flujos: visitante (búsqueda con sugerencias, detalle, compartir), cuenta nueva (registro, verificación por correo, foto obligatoria, publicar con foto) y trueke completo entre dos personas (chat en tiempo real, confirmación y Eco-Puntos).
- Workflow `e2e.yml` en cada PR que toque `frontend/` o `backend/`; el CI del front revisa los tipos de las pruebas.
- **Errores reales que encontraron (corregidos):**
  - nginx reenviaba `Host` sin el puerto. La protección CSRF rechazaba el refresco de sesión y cerraba la sesión al recargar si el front corría en un puerto no estándar (p. ej. el `docker-compose` local en :8081).
  - El front no resincronizaba después de la PRIMERA conexión de tiempo real. Lo que llegaba entre la carga de la pantalla y la conexión (un mensaje del chat, una solicitud) no aparecía hasta recargar.

## Hecho el 2026-10-10 — PWA instalable y notificaciones push
- Service worker de Angular (`ngsw-config.json`): app instalable, abre sin conexión una vez cargada, nunca guarda respuestas de la API ni `config.json`. nginx sirve el service worker sin caché. Botón "Instalar la app" e instrucciones para iPhone en *Cuenta → Avisos*.
- Push con Web Push + VAPID (`Lib.Net.Http.WebPush` 3.3.1): tabla `SuscripcionesPush` (migración `SuscripcionesPush`, endpoint único `varchar(1000)`), `PUT /api/v1/push/suscripciones` y `POST …/baja`, cola + worker como el correo. Solo servicios de push reconocidos (sin SSRF). Mismo criterio que los correos (solo si no está en línea, nunca el texto del mensaje). Baja al salir, al cerrar todas las sesiones y al eliminar la cuenta; si otra cuenta usa el navegador, la suscripción pasa a ella.
- Llaves en Render (`Push__ClavePublica`/`Push__ClavePrivada`, §6.2 de DESPLIEGUE). Costo $0.
- **Encontrado por las E2E y corregido:** el service worker de Angular hace esperar TODAS las peticiones mientras se instala. Una petición a la API en ese momento (p. ej. crear la cuenta) quedaba colgada. Ahora:
  - Toda llamada a la API y al hub lleva `?ngsw-bypass` (en la query para no tocar CORS) y nunca pasa por el service worker.
  - De entrada solo se guarda lo básico (grupo `base`); el resto se guarda a medida que se usa.
- 306 pruebas del backend y 31 del front; E2E con Chromium completo (el "headless shell" reporta mal el permiso de notificaciones) y pruebas de PWA (service worker, sin conexión, sección de avisos).

## Hecho el 2026-10-11 — ofrecer un objeto propio en un trueke
- `Solicitud.PublicacionOfrecidaId` (migración `TruekeConObjeto`): al proponer un trueke se puede ofrecer una publicación propia, disponible y visible (opcional; el mismo objeto puede ofrecerse en varios truekes).
- **Aceptar** reserva los dos objetos. Quienes pidieron el objeto ofrecido quedan en lista de espera, y las otras propuestas donde se ofrecía cualquiera de los dos se cancelan con aviso.
- **Completar** intercambia los dos y cierra las dos listas de espera (un solo intercambio: +10 Eco-Puntos a cada uno). **No concretado** (manual o automático) devuelve los dos al catálogo y avisa a sus listas de espera.
- Si quien ofrece **retira** su objeto, se cierran sus propuestas (y un trueke ya aceptado no se concreta: lo pedido vuelve al catálogo). Si **moderación lo oculta**, se cierran las propuestas pendientes. Mientras esté ofrecido en un trueke en curso **no se puede editar**.
- Quien recibe la oferta puede ver el objeto aunque ya esté reservado (nadie más).
- Front: elección del objeto en "Proponer trueke" y tarjeta "Te ofrece / Ofreces a cambio" en *Mis intercambios*.
- 310 pruebas del backend (nuevas: `TruekeConObjetoTests`) y una E2E del trueke con objeto en pantalla.

## Hecho el 2026-10-11 — búsquedas guardadas con alertas
- Tabla `BusquedasGuardadas` (migración `BusquedasGuardadas`): los mismos filtros del catálogo, máximo 10 por persona, sin duplicados (texto normalizado), con nombre legible ("bicicleta · Trueke · Bogotá, D.C. · hasta $200.000").
- `GET/POST /api/v1/busquedas-guardadas`, `PUT …/{id}/alertas`, `DELETE …/{id}` (solo su dueño; exige correo verificado).
- **Alertas** en la tarea de mantenimiento de cada hora (no despierta la base más de lo que ya lo hace). Cuenta las publicaciones NUEVAS desde la última revisión (sin contar las propias) y envía como mucho un aviso por búsqueda por hora, en la app y por push. Al reactivar una alerta no avisa de lo publicado mientras estuvo apagada.
- Front: botón "Guardar búsqueda" en el catálogo, pantalla *Cuenta → Búsquedas guardadas* (ver resultados, alerta on/off, borrar), y la notificación abre los resultados.
- Se incluyen en "Exportar mis datos" y se borran con la cuenta.
- **Encontrado por las E2E y corregido:** la subida directa de fotos al almacenamiento (PUT con SAS) también pasaba por el service worker. Al reenviarla, podía fallar (504) y la foto no subía. Ahora:
  - Lleva `ngsw-bypass` como parámetro.
  - Si el almacenamiento rechazara ese parámetro (400/403), reintenta una vez sin él. **Verificar en producción** subiendo una foto después del despliegue.
- Las E2E locales usan 1 navegador a la vez: con Docker en el mismo equipo, 2 navegadores agotaban la memoria (`ERR_BLOB_OUT_OF_MEMORY`). En GitHub siguen siendo 2.

## Hecho el 2026-10-11 — documentación de staging y analítica (sin código)
- `docs/STAGING.md`:
  - Para qué sirve y cuándo vale la pena.
  - Arquitectura: front en Render Static Site, API en otro workspace de Render, base `TruekeDbStaging` (otra base gratis de Azure SQL), Storage propio y Wompi siempre en sandbox.
  - Costos: $0 si va en otro workspace, porque las 750 h gratis de Render son por workspace y al agotarse suspenden todo.
  - Reglas: nunca datos reales, secretos propios, `noindex`. Pasos para crearlo y retirarlo.
- `docs/ANALITICA.md`:
  - Medir sin rastrear personas: los indicadores del negocio salen de la base. Las consultas SQL se validaron contra SQL Server con el esquema real.
  - Comparación de herramientas para visitas: Cloudflare Web Analytics recomendada; GA4 y grabación de sesiones descartadas.
  - Pasos para activarla (CSP y política de datos) y qué no hacer.
- **Con esto se completan las 9 mejoras de la hoja de ruta del 2026-10-10.**

## Hecho el 2026-10-11 — auditoría de seguridad (PR 60 a 69)
Cada hallazgo de la auditoría se corrigió en su propio PR, con pruebas.
- **Archivos (#60, alto):** las subidas van a un contenedor privado con SAS de solo crear. Al usarlas, el servidor descarga el archivo una vez (condicionado al ETag) y publica **su propia copia**: las fotos siempre se re-codifican. Ya no sirve el metadato que el cliente podía poner para saltarse la limpieza, y nadie puede reemplazar un archivo aceptado.
- **Google + 2FA (#61):** el login con Google aplica el mismo bloqueo de 5 intentos y exige el segundo factor **antes** de vincular. Al vincular una cuenta con el correo sin verificar se quitan la clave y el 2FA que hubiera puesto un impostor.
- **Reautenticación (#62):** activar 2FA, crear o cambiar la clave exige confirmar la identidad (`ConfirmadorIdentidad`): la clave actual, que cuenta para el bloqueo, o un ID token de Google de la misma cuenta emitido hace menos de 10 minutos.
- **Moderación propia (#63):** nadie resuelve denuncias ni apelaciones sobre su propio contenido ni restaura lo suyo, ni siquiera un SuperUsuario.
- **Disputas (#64):** quien no confirmó la entrega puede marcar "no se concretó" aunque la otra parte ya confirmara. Así una sola persona no puede forzar el intercambio ni los puntos.
- **Moderar exige 2FA también en las rutas públicas (#65):** lo oculto, los motivos y las coordenadas exactas solo se ven con 2FA. Las validaciones de arranque se aplican en todo entorno publicado, no solo en `Production`: sin pagos ni correo simulados, y `Wompi:LlavePrivada` obligatoria.
- **Pagos (#66):** una aprobación de Wompi que llega después de un rechazo queda en `RequiereRevision`, con aviso a la persona y a moderación para reembolsarla.
- **Endurecimientos menores (#67):**
  - la tarjeta para compartir queda en caché y se generan como máximo 2 a la vez;
  - `Urls:Api` es obligatoria en producción;
  - "en línea" solo se muestra a quien tiene sesión;
  - cerrar sesión en otra pestaña limpia los datos de la página abierta.
- **CI (#68):**
  - acciones fijadas por SHA;
  - ZAP rechaza los hosts de producción;
  - CSP por `<meta>` en GitHub Pages;
  - la app no arranca dentro de un iframe ajeno (`core/sin-marcos.ts`).
- **Docker local (#69):**
  - puertos solo en `127.0.0.1`;
  - la API entra a la base con el usuario `trueke_app`, dueño solo de su base (hoy PostgreSQL, variable `DB_APP_PASSWORD`);
  - la clave de Redis ya no aparece en los argumentos del proceso;
  - imágenes fijadas por digest.

## Hecho el 2026-10-11 — .NET 10 y dependencias (PR 82 a 84)
- **.NET 10 LTS (#82):** los 4 proyectos en `net10.0`, con EF Core y ASP.NET Core 10. Las imágenes del SDK y del runtime van por digest y la app sigue con usuario sin privilegios. El contrato OpenAPI no cambió. .NET 8 dejaba de recibir parches el 10 de noviembre de 2026.
- **Dependabot revisado en bloque (#83):**
  - GitHub Actions, Redis 8 sin root, imágenes de las E2E y paquetes NuGet probados juntos;
  - Azure.Storage.Blobs exigía subir también Azure.Identity;
  - 337 pruebas del backend y 20 E2E correctas.
  - Los PR sueltos de Dependabot (70 a 81) se cerraron.
- **Docs (#84):** se quitaron referencias a archivos de herramientas locales.

## Hecho el 2026-10-11 — revisión del frontend (PR 85 a 95)
- **Contraste y foco (#85):** los tonos de Eco-Puntos, error y peligro pasan AA. Hay un token nuevo `borde-campo` para que se vean los campos, y el foco es visible en todo.
- **Aviso de comentarios (#86):** el dueño recibe la notificación `ComentarioNuevo` en la bandeja, en tiempo real y por push. No se avisa cuando comenta en su propia publicación, y el aviso no lleva datos de quien comentó.
- **Chat en celular (#87):**
  - la caja para escribir siempre se ve;
  - el nombre aparece en la tablet;
  - en pantallas táctiles, tocar un mensaje muestra sus acciones;
  - los avisos ya no tapan la caja.
- **Intercambios (#88):**
  - "Confirmar entrega" y "Aceptar y reservar" piden confirmación;
  - la foto de perfil se pide a tiempo, con `?volver=`;
  - los errores de red son claros.
- **Lectores de pantalla (#89):**
  - la directiva `CampoAccesible` marca `aria-invalid` y asocia el campo con su error;
  - el error aparece al salir del campo;
  - al cambiar de página, el foco va a `#contenido` y se anuncia el título nuevo.
- **Detalle (#90):** en celular el orden es foto → título, precio y botón → descripción. La foto principal carga con prioridad.
- **Inicio (#91):** solo cifras reales y la marca "Nacida en Bogotá, abierta a toda Colombia". La pantalla de carga pasa de 251 KB a 30 KB con `logo-carga.webp`: el mismo logo, solo reescalado.
- **Táctil y tipografía (#92):** botones de 44 px al tacto, nada legible por debajo de 12 px y mejor navegación en celular.
- **Modo oscuro y movimiento (#93):** no hay destello claro al cargar (el script en línea va con hash en la CSP), las pastillas tienen variante oscura y toda animación respeta "reducir movimiento".
- **Logro (#94):** `app-logro-intercambio` celebra el intercambio completado con los Eco-Puntos ganados y es accesible.
- **Borrador al publicar (#95):** lo escrito se guarda en el navegador, con una clave por cuenta, y se ofrece "Retomar" o "Empezar de cero". El foco va a cada paso.

## Hecho el 2026-10-12 — páginas nuevas (PR 96 a 101)
- **Historial de Eco-Puntos (#96):**
  - entidad inmutable `MovimientoEcoPuntos` (migración `HistorialEcoPuntos`), con el motivo, la referencia y el saldo resultante;
  - pantalla con el historial;
  - el bloque nuevo también está en `docs/migraciones/script-idempotente.sql`.
- **Cerca de ti (#97):** una sección en el inicio pide la ubicación solo al tocar el botón y no la guarda. Muestra hasta 8 publicaciones a menos de 5 km, con la distancia, y un enlace directo al mapa del catálogo.
- **Bienvenida guiada (#98):** `/bienvenida`, al confirmar el correo, muestra el regalo de Eco-Puntos y el progreso (foto de perfil, barrio) y propone qué hacer primero.
- **Rendimiento (#99):** `@angular/forms` sale del paquete inicial, que vuelve a quedar dentro del presupuesto.
- **Accesibilidad (#100):** declaración pública `/accesibilidad` (WCAG 2.2 AA), enlazada en el pie.
- **Impacto (#101):** `GET /api/v1/impacto` anónimo, autorizado por el dueño, y la página pública con totales de la comunidad.
  - Datos: objetos con nuevo hogar por modo, personas que han intercambiado, intercambios del mes y las localidades más activas.
  - Privacidad: una localidad aparece solo desde 3 intercambios y nunca hay ids, nombres ni correos.
  - Caché de 10 minutos.
  - 341 pruebas del backend.

## Hecho el 2026-10-16 — puntos seguros de encuentro (PR 109)
- Se recomiendan **tipos de lugar, sin nombres de sedes**: estación de TransMilenio (o de transporte público), centro comercial, biblioteca pública y CAI de la Policía.
- **Detalle de la publicación:** cada lugar aparece con su consejo.
- **Chat:** botones para proponer el lugar, en la conversación vacía y con el botón del escudo. Solo escriben la propuesta: la persona la edita y la envía.
- La ayuda usa los mismos lugares. Hay una prueba del componente y un paso E2E en el chat.

## Hecho el 2026-10-17 — lista de deseos ("Lo que busco")
- **Lista:** hasta 10 deseos por persona (texto corto y categoría opcional), con dos interruptores: "En mi perfil" y "Avisarme". Pantalla `/lo-que-busco`.
- **Coincidencias** (`GET /api/v1/deseos/coincidencias`):
  - publicaciones de otras personas que coinciden, con la misma búsqueda del catálogo;
  - primero los **truekes mutuos**: la otra persona busca, en público, algo que tú tienes disponible;
  - "Proponer trueke" abre la propuesta con tu objeto ya elegido (`/publicacion/{id}?ofrecer=…`).
- **Perfil público:** sección "Lo que busca" con la marca "Lo tienes" para quien mira con sesión. Solo se muestran los deseos públicos.
- **Avisos:** la tarea horaria avisa de publicaciones nuevas que coinciden, sin repetir (notificación `DeseoCoincidencia`).
- **Moderación y datos:** los deseos se denuncian y se ocultan con apelación, se exportan con los datos personales y se borran al eliminar la cuenta. Se omiten las personas bloqueadas.
- Migración `ListaDeDeseos` (solo una tabla nueva), también en `docs/migraciones/script-idempotente.sql`. Pruebas de integración, del componente y un E2E.

## Hecho el 2026-10-17 — base de datos en PostgreSQL (Supabase)
Azure SQL gratis agotó su cupo del mes y se pausó (error 42119): la API de Render no arrancaba porque migra al iniciar. Además, la cuenta gratuita de Azure vence a los 30 días. Por eso se sale de Azure en tres pasos; este es el primero:
- **Motor:** SQL Server se reemplazó del todo por PostgreSQL con el proveedor Npgsql de EF Core. Producción usa Supabase Free por el Session pooler (IPv4). `Database:Provider` admite `InMemory` (desarrollo) o `PostgreSQL`.
- **Concurrencia:** el token de concurrencia es la columna de sistema `xmin` de PostgreSQL. Dos cambios simultáneos siguen dando 409.
- **Fechas:** todas las fechas son `timestamptz` (UTC); las estadísticas diarias van en `date`.
- **Migraciones:**
  - Se empezó con la base vacía: una sola migración `Inicial`, más `CerrarDataApiSupabase`. Esta última les quita a `anon` y `authenticated` los permisos de la Data API de Supabase y activa RLS en todas las tablas.
  - Las 17 migraciones de SQL Server y su script quedaron archivados en `docs/historico/migraciones-sqlserver/`.
- **Pruebas:**
  - Las de `TruekeBogotaSolidario.Pruebas/PostgreSql` corren contra PostgreSQL 17 real (Testcontainers): migraciones, flujo completo de la API, monetización, 409, fechas UTC, índices únicos y la Data API cerrada.
  - El CI las exige (no pueden quedar omitidas).
- **Docker local y E2E:** `postgres:17-alpine` con el usuario `trueke_app`, dueño solo de la base `trueke`. Variables `POSTGRES_PASSWORD` y `DB_APP_PASSWORD`, que reemplazan a `SQL_SA_PASSWORD` y `SQL_APP_PASSWORD`.
- **Guía:** `docs/DESPLIEGUE.md` §2 explica cómo crear el proyecto en Supabase y configurar Render.

## Hecho el 2026-10-17 — fotos y documentos en Supabase Storage
Segundo paso para salir de Azure: Azure Blob se reemplazó por **Supabase Storage**, en el mismo proyecto de la base.
- **Almacén:** `AlmacenSupabase` usa la API REST de Storage con la llave secreta del proyecto (solo en el servidor). Se quitaron los paquetes `Azure.Storage.Blobs` y `Azure.Identity`.
- **Subida directa:** la API pide una URL firmada (`createSignedUploadUrl`) para **un** archivo nuevo en el bucket privado `subidas`. El navegador sube con un `PUT` y no puede sobrescribir. Ya no hacen falta las cabeceras `x-ms-blob-type` ni una regla CORS.
- **Igual que antes:** al usarla, el servidor descarga el archivo una vez (≤ 5 MB), revisa los *magic bytes*, re-codifica la foto (sin EXIF/GPS), publica la copia limpia y su miniatura `.min.webp` con un nombre nuevo y `Cache-Control` inmutable, y borra la subida. Las subidas sin usar se borran a la hora.
- **Buckets:** la API los crea y les fija la configuración al arrancar. `imagenes` es público y de solo lectura; `documentos` y `subidas` son privados, y los documentos se ven con un enlace firmado de 5 minutos. Además, cada bucket rechaza por sí mismo más de 5 MB y los tipos no permitidos.
- **Diferencia con Azure:** la URL firmada de subida vence a las 2 horas (Supabase no permite acortarla; la SAS duraba 5 minutos). Sirve para un solo archivo privado que nunca se publica tal cual.
- **Pruebas:** Azurite se reemplazó por `supabase/storage-api`, el mismo servidor que corre Supabase:
  - en .NET, con Testcontainers: subida firmada real, no sobrescribe, rechazo de tipos y tamaño, la llave pública no escribe, limpieza y miniaturas;
  - en las E2E, detrás de una puerta nginx con CORS y el prefijo `/storage/v1`, como el gateway de Supabase.

  Se descartó MinIO: por la API S3 no existe la URL firmada de subida de Supabase, así que no se probaría el camino real. Para desarrollo: `backend/docker-compose.storage.yml` (puerto 8082).
- **CSP:** GitHub Pages permite `https://*.supabase.co` o, con la variable del repo `STORAGE_ORIGEN`, solo el proyecto. En nginx se usa `CSP_IMG_EXTRA`/`CSP_CONNECT_EXTRA` con el origen del proyecto.
- **Guía:** `docs/DESPLIEGUE.md` §3.

## Hecho el 2026-10-18 — correo con Brevo y fin de Azure
Tercer y último paso para salir de Azure: ya no queda nada en Azure.
- **Correo:** Azure Communication Services se reemplazó por **Brevo** (`TransporteCorreoBrevo`): `POST https://api.brevo.com/v3/smtp/email` con la cabecera `api-key`. El plan gratis da 300 correos al día y no exige dominio propio; Render gratis bloquea el SMTP, por eso va por HTTPS. Se quitó el paquete `Azure.Communication.Email`.
  - Configuración: `Correo__Proveedor=Brevo`, `Correo__Brevo__ClaveApi` (secreto) y `Correo__Remitente` (remitente verificado en Brevo). Sin la clave, la API no arranca.
  - Cliente HTTP con nombre, timeout de 15 s y sin seguir redirecciones (la clave solo viaja a Brevo). Si Brevo responde un error, se lanza solo con el código HTTP (la respuesta puede traer el destinatario) y el worker reintenta 3 veces, como con SMTP.
  - Se conservan `Smtp` (E2E con Mailpit, plan pago) y `Simulado` (desarrollo).
  - Pruebas: `CorreoBrevoTests` con un `HttpMessageHandler` falso (URL, cabecera, JSON, errores 4xx/5xx y arranque sin clave).
- **Monitoreo:** se quitaron Application Insights y OpenTelemetry (`Azure.Monitor.OpenTelemetry.AspNetCore`, `Telemetria.cs` y `APPLICATIONINSIGHTS_CONNECTION_STRING`). Los errores quedan en los logs de Render.
- **Guía:** `docs/DESPLIEGUE.md` §5.1 (cuenta, remitente verificado, clave API e IPs autorizadas de Brevo).

## Hecho el 2026-10-18 — solo para mayores de 18 años
- El registro (correo y Google) pide la fecha de nacimiento y rechaza a menores sin crear la cuenta ni guardar la fecha.
- Las cuentas anteriores a la regla quedan bloqueadas hasta registrarla en `/completar-perfil`: el token lleva el claim
  `edad`, la política de autorización por defecto lo exige y la API responde 403 `fecha_nacimiento_requerida`. Siguen
  abiertos la sesión, la seguridad de la cuenta, los avisos, la PQR y exportar o eliminar los datos.
- La fecha se registra una sola vez, sale en la exportación de datos y nunca en el perfil público.

## Hecho el 2026-10-18 — cada campo acepta solo lo que le corresponde
- Catálogo único de formatos en `Datos/Common/FormatosTexto.cs`, usado por los DTO (`[RegularExpression]`, error por campo)
  y por las entidades (nada entra por otra vía). El front repite las reglas en `shared/validadores.ts`:
  - nombre de persona: solo letras (con tildes, ñ y diéresis), espacio, apóstrofo, guion y punto; en registro y perfil, nombre y apellido;
  - nombre comercial o razón social: letras, dígitos, espacio y `& . , - ' ( )` ("3M");
  - localidad o barrio: letras, dígitos, espacio y `# - . °`, con al menos una letra ("20 de Julio");
  - NIT: dígitos y puntos con el DV opcional tras un guion (el DV se comprueba con el módulo 11 en el front y en la API);
  - documento de facturación según el tipo (CC solo dígitos; CE y Pasaporte letras y dígitos) y nombre de la factura
    como persona o, si es NIT, como razón social;
  - dirección: letras, dígitos, espacio y `# - . , ° /`.
- Se toleran espacios al inicio, al final y repetidos: se guardan recortados y con un solo espacio.
- Los datos ya guardados no se rompen: la regla se aplica al guardar. Los datos de facturación guardados se leen con las
  reglas de antes (`DatosComprador.Restaurar`), y el perfil muestra el error cuando la persona lo edita.
- Google: la cuenta se crea con el nombre real, bien escrito: se quitan dígitos y emojis, y cada palabra empieza con
  mayúscula, salvo las partículas ("MARÍA DE LA TORRE" → "María de la Torre"). Solo si no queda nada usable se usa
  "Usuario Trueke".
- **Sin nombre y apellido reales solo se explora:** si falta (nombre provisional, una sola palabra o un nombre guardado
  antes de la regla), publicar, solicitar, comentar, chatear, denunciar, subir archivos y pagar responden 403
  `nombre_requerido`. El front lleva a Mi cuenta → Perfil con un aviso y, al guardar, vuelve a donde estaba
  (`UsuarioDto.nombreRealPendiente`).
- `TextoSeguro` común para todos los textos libres (títulos, descripciones, comentarios, chat, denuncias, PQRS, deseos…):
  rechaza los caracteres de control (salvo saltos de línea donde se admiten) y los invisibles de engaño (inversión de
  sentido U+202A–202E y U+2066–2069, ancho cero U+200B, U+FEFF, U+2060 y U+180E). Los emojis siguen funcionando.
- En el front: teclado numérico y filtro al escribir o pegar en la CC y el NIT, y mensajes claros por campo.

## Hecho el 2026-10-18 — legal a fondo y aplicado en la app
- **Responsable del tratamiento configurable** (el repositorio es público): `Legal__ResponsableNombre`, `Legal__Domicilio`
  (dirección de notificación y ciudad), `Legal__CorreoContacto` y `Legal__Telefono` son obligatorios en producción (la API
  no arranca sin ellos); `Legal__ResponsableDocumento` es opcional. Decisión de los dueños (2026-10-18): por ahora figura una
  persona natural; cuando constituyan la SAS se cambian las variables por la razón social, el NIT y su dirección. Se publican en `GET /configuracion` (`legal`) junto con las versiones vigentes.
- **Política de tratamiento de datos** reescrita (Ley 1581 y Decreto 1377, compilado en el 1074 de 2015): responsable,
  datos por categoría, finalidades necesarias y opcionales, datos sensibles, menores, encargados y transferencias
  internacionales (Supabase, Render, GitHub Pages, Brevo, Wompi y Google), derechos, consultas (10 días hábiles + 5) y
  reclamos (15 + 8), conservación, cookies, seguridad, vigencia y nota del RNBD.
- **Términos de uso** reescritos: prestador, portal de contacto (Ley 1480, art. 53), mayoría de edad, lista de
  publicaciones prohibidas, Eco-Puntos sin valor monetario, pagos, retracto y reversión, licencia sobre el contenido,
  moderación con debido proceso, responsabilidad, Ley 527, cambios con aviso y ley colombiana.
- **Declaración de accesibilidad** con estado (cumplimiento parcial de WCAG 2.2 AA), método y fecha de evaluación,
  limitaciones reales y canal con plazo. Plantilla legal con versión, vigencia, índice con anclas e impresión.
- **Dos casillas separadas** al registrarse y al crear la cuenta con Google: autorización de datos y aceptación de los
  términos con la declaración de mayoría de edad. Se guardan `TerminosVersion` y `FechaAceptacionTerminos`
  (migración `AceptacionTerminos`).
- **Cambio de versión:** si cambia `Legal__VersionPoliticaDatos` o `Legal__VersionTerminos`, el token lleva el claim
  `legal=pendiente` y la API responde 403 `terminos_desactualizados` (salvo lo exento: sesión, perfil, habeas data y PQRS).
  El front lleva a `/completar-perfil`, que muestra las dos casillas (`PUT /usuarios/yo/aceptar-legal`).
- **Avisos contextuales** con enlace: dato sensible al subir la foto y el documento, prohibidos al publicar, retracto al
  pagar y no compartir datos en el chat. El pie muestra el responsable y el enlace a PQRS.
- **PQRS pública** (autorizada por el dueño el 2026-10-18): `/pqrs` sin cuenta, con captcha, límite por IP y por correo
  (`POST /pqr/publica`) y consulta con radicado + correo (`POST /pqr/consultar`, 404 genérico si no coinciden). Tipo
  nuevo `Consulta` (10 días hábiles) y estado `EnTramite` (el equipo lo marca y se le avisa a quien la radicó). Los plazos
  se cuentan en **días hábiles colombianos**, sin festivos (fijos, ley Emiliani y los de Pascua). Migración `PqrsPublica`.

## Hecho el 2026-10-18 — asistente de ayuda sin IA (preparado para IA)
- **Base de conocimiento única** en `frontend/src/app/features/ayuda/conocimiento.ts`: cada entrada tiene id, pregunta,
  variantes, palabras clave, respuesta, acción y tema. La usan el Centro de ayuda, las preguntas de Planes y de Cómo
  funciona, y el asistente; ya no hay preguntas repetidas en tres archivos. Las cifras (puntos, precios, recargas,
  invitaciones, prueba Premium…) salen en vivo de `/eco-puntos/politica`; si no cargó, la respuesta va sin números.
- **Motor de búsqueda** (`motor.ts`, sin red): sin tildes ni mayúsculas, plurales, sinónimos ("clave" = "contraseña",
  "cobro" = "pago"…) y un error de tecleo en palabras largas. El buscador del Centro de ayuda también lo usa.
- **Asistente** (`asistente-soporte.ts`): botón "Ayuda" flotante en todas las páginas (salvo el chat abierto y el
  formulario de publicar, donde taparía la barra), cargado con `@defer (on idle)` fuera del paquete inicial. Es un
  `<dialog>` modal (foco atrapado, Esc lo cierra y el foco vuelve al botón), hoja inferior en el celular, modo oscuro y
  movimiento reducido. Ofrece temas según la sección, responde con un botón de acción ("Ir a mis pagos", "Subir foto";
  sin sesión pasa por ingresar) y pregunta "¿Te sirvió?".
- **Escalado a PQRS:** si no sirvió o no encontró nada, "Crear PQRS" con el tipo sugerido. Con sesión y correo
  confirmado va a `/cuenta/soporte?tipo=…`; si no, a `/pqrs?tipo=…` (sin sesión, retracto y reversión pasan a reclamo).
  El asunto y la conversación se precargan **en memoria** (`BorradorPqrs`), no en la URL, para no dejar datos personales
  en el historial ni en registros.
- **`ProveedorRespuestas`:** interfaz con la implementación local. Una futura `ProveedorIA` llamaría a un endpoint propio
  del backend con límite de uso (la llave nunca en el front); esta fase no llama a ninguna IA ni cambia la API.
- La medición de "preguntas sin respuesta" **no se hizo**: hoy no hay analítica en el front (`docs/ANALITICA.md` solo la
  documenta) y exigiría un endpoint nuevo. Queda como mejora cuando se active la analítica.
- Pruebas: motor (coincidencias, sin coincidencia, cifras en vivo y escalado) en vitest, y E2E `e2e/asistente.spec.ts`
  (visitante hasta la PQRS pública; con sesión hasta radicar en Soporte).

## Hecho el 2026-10-18 — auditoría integral
Informe completo, con los hallazgos por severidad, en `docs/AUDITORIA_2026-10-18.md`.
- **#155:** un fragmento JS que no carga ya no hace fallar el ingreso. Era el "Ocurrió un error inesperado" intermitente del E2E en celular. Ahora se carga la página destino completa una vez.
- **#156:** el acuse de la PQRS pública no repite el texto de quien radica, y cambiar un rol no devuelve la fecha de nacimiento.
- **#157:** el foco va al primer error al enviar (`EnfocarError`), con ajustes de accesibilidad en los formularios.
- Se actualizaron las menciones viejas a Application Insights y Azure en la documentación.

## Hecho el 2026-10-18 — pendientes de la auditoría integral
- **#159, PQRS pública con límite propio:** `POST /pqr/publica` y `/pqr/consultar` usan la política `pqr-publica`, solo por IP,
  con 3 por minuto y 10 por hora (`RateLimiting__PqrPublicaPorMinuto` y `RateLimiting__PqrPublicaPorHora`), también en el
  limitador de Redis. Ya no comparten el límite del ingreso. Las PQRS públicas avisan a la moderación en un resumen cada
  10 minutos ("N PQRS públicas nuevas"); las de usuarios con cuenta siguen avisando una por una.
- **#160, cuenta existente que declara ser menor** (decisión del dueño del 2026-10-18: marcar y revisar): el primer intento con
  una fecha de menor en `PUT /usuarios/yo/fecha-nacimiento` marca `Usuario.MenorDetectadoUtc` (migración `MenorDetectado`),
  no guarda la fecha, oculta sus publicaciones activas y avisa a la moderación. Los reintentos responden 403
  `menor_de_edad_detectado` y el token lleva `edad=menor`. Conserva la sesión, exportar y eliminar sus datos y la PQRS; el
  saldo de Eco-Puntos queda congelado porque no puede operar. La moderación la encuentra con el filtro "En revisión por
  edad" y, si comprueba que fue un error de digitación, la descarta (`POST /admin/usuarios/{id}/descartar-menor`, con
  motivo en la auditoría); si es menor, la suspende. En el front, la fecha de menor se envía solo después de confirmarla.
- **#161, registro de oferentes** (Ley 1480, art. 53; decisión del dueño del 2026-10-18: solo para vender en modo Compra):
  publicar o editar en Compra sin el registro responde 403 `datos_oferente_requeridos` y el front lleva a
  `/cuenta/vendedor` (el borrador de la publicación se conserva). `PUT /usuarios/yo/oferente` guarda nombre, documento
  (validado con `DocumentosFiscales`), dirección de notificaciones, municipio y teléfono de Colombia; documento, dirección y
  teléfono van cifrados con `Seguridad:ClaveCifrado` (migración `RegistroOferentes`). Nunca se devuelve a terceros: el
  titular lo ve en `/cuenta/vendedor` y en la exportación; la moderación (con 2FA) lo consulta solo desde una PQRS de
  alguien que completó una compra con esa persona (`GET /admin/pqr/{id}/vendedores` y `.../{usuarioId}/oferente`), y cada
  consulta queda en la auditoría (`OFERENTE_CONSULTADO`). Se borra al eliminar la cuenta. Política de datos, términos y
  asistente actualizados; **versión legal `2026-10-19`**, que pide reaceptar a todos.

## Hecho el 2026-10-19 — auditoría externa (sin credenciales)
- **SEO:** el build de Pages genera `robots.txt`, `sitemap.xml` y una copia de `index.html` por ruta pública y por
  publicación (`scripts/generar-seo.mjs`). Antes, Pages servía todas las rutas desde `404.html` con HTTP 404 y Google no
  las indexaba. Se regenera cada 6 h. El sitemap está registrado en Google Search Console (Google no lee un `robots.txt`
  dentro de la subcarpeta del repositorio; con dominio propio sí).
- **Arranque en frío:** workflow *Mantener la API despierta* (`/health/ready` cada 10 min) y aviso en la pantalla de carga.
- **404 real:** una ruta inexistente responde 404/405 también sin sesión (antes, 401 "sesión expirada").
- **Ya estaban bien:** cabeceras de seguridad, CORS con lista de orígenes, límites de peticiones, Swagger cerrado, Storage
  sin listado y Data API cerrada. Lo público por diseño quedó documentado en `backend/README.md` §11.1.

## Hecho el 2026-10-19 — mejoras de publicar, cercanía y administración
- **Cerca de mí:** las publicaciones sin punto de entrega (opcional) se ubican en el centro de su localidad (Bogotá) o de
  su municipio (`CentrosZona`). Antes la lista quedaba vacía. La respuesta no inventa coordenadas: siguen en null.
- **Publicar:** la revisión del último paso muestra las fotos ya subidas (antes caía en la ilustración y parecía que no había).
- **Eliminar cuentas desde el panel (solo SuperUsuario):** `POST /admin/usuarios/{id}/eliminar` con motivo. Mismo efecto
  que la supresión del titular (anonimiza, retira publicaciones, cierra sesiones, borra fotos); no aplica a uno mismo ni a
  otro SuperUsuario y queda en la auditoría (`CUENTA_ELIMINADA_ADMIN`).
- **Aviso de pagos de prueba:** dice "AVISO" y explica que se está verificando Wompi, en lugar de "Sitio de demostración".

## Hecho el 2026-10-20 — niveles de Eco-Puntos
- **Cinco niveles:** 🌱 Semilla (0), 🌿 Brote (200), 🌳 Árbol (500), 🌲 Bosque (1.000) y 🛡️ Guardián (2.500). La tabla vive en
  `PoliticaEcoPuntos.Niveles` y se publica en `GET /eco-puntos/politica` (`niveles`).
- **Solo cuenta lo ganado participando** (`Usuario.PuntosParticipacion`): bienvenida, intercambios, invitaciones y el saldo
  inicial. Recargar (y su bono) no sube de nivel, para que no se pueda comprar, y gastar puntos no lo baja. Migración
  `NivelesEcoPuntos`: agrega la columna y la llena con el historial de movimientos de cada cuenta.
- **Es solo un reconocimiento:** no da permisos, límites ni descuentos. A los demás solo se les muestra el nombre del nivel
  (`nivel` en el perfil público), nunca los puntos. Una cuenta suspendida o eliminada se muestra en Semilla y eliminar la
  cuenta borra el contador.
- **Aviso al subir de nivel:** notificación `NivelAlcanzado` cuando un intercambio (o una invitación) sube a alguien de nivel.
- **Front:** insignia en el perfil público, en "Publicado por" del detalle y en el encabezado del chat (en Semilla solo se ve
  en el perfil). Barra de progreso en `/eco-puntos` con lo que falta para el siguiente nivel, y tabla de niveles.

## Hecho el 2026-10-20 — más formas de ganar Eco-Puntos
Cuatro conceptos nuevos en `ConceptoEcoPuntos`, con sus puntos en `PoliticaEcoPuntos` (publicados en `GET /eco-puntos/politica`).
Todos cuentan para el nivel. Las rachas de días seguidos quedan para después (decisión del dueño).
- **Primera publicación (+20, una sola vez):** cuando una publicación propia lleva 24 h activa (visible, disponible o en
  negociación; la revisa el mantenimiento cada hora) o cuando una publicación propia se intercambia con puntos, lo que pase
  primero. Publicar y borrar, una publicación ocultada por moderación o un intercambio sin puntos por anti-farmeo no dan el bono.
- **Perfil completo (+30, una sola vez):** foto, correo verificado y localidad (las cuentas de Google empiezan con
  "Sin especificar"). Se evalúa en la entidad al completar el último requisito; quitar y volver a poner la foto no lo repite.
  El mantenimiento también lo entrega, una vez, a las cuentas que ya estaban completas antes de este cambio.
- **Calificación recibida (+15 por 5★, +8 por 4★):** solo por intercambios completados, solo si la calificación cuenta (una
  por pareja cada 30 días), con tope de 5 al día y una sola vez por intercambio.
- **Denuncia confirmada (+20 para quien denunció):** cuando un moderador la considera procedente; máximo 3 cada 30 días por
  persona, nunca por una denuncia propia de quien la resuelve. El movimiento solo referencia la denuncia propia y el aviso
  `DenunciaRevisada` dice que ganó puntos sin revelar nada a la persona denunciada. Si una apelación revierte la medida, los
  puntos se conservan (quien denunció actuó de buena fe y lo decidió un moderador).
- **Antiabuso e idempotencia:** marcas `BonoPerfilCompletoOtorgado` y `BonoPrimeraPublicacionOtorgado` en la cuenta (migración
  `MasFormasDeGanarEcoPuntos`), `SumarAsync` por concepto y referencia, topes con `ContarGanadosDesdeAsync` y `RowVersion` de
  la cuenta: un doble clic o un reintento no da puntos dos veces.
- **Avisos:** `AvisosEcoPuntos` (en `Negocio/Comun`) reúne el aviso de nivel alcanzado que antes vivía en `SolicitudService` y
  el aviso nuevo `EcoPuntosGanados` de los bonos de una sola vez. Lo usan intercambios, calificaciones, denuncias, perfil y
  el mantenimiento.
- **Front:** "Más formas de ganar" en `/eco-puntos` (leída en vivo de la política), etiquetas de los conceptos nuevos en el
  historial y el aviso `EcoPuntosGanados` en notificaciones y en tiempo real.
- Pruebas: `MasFormasDeGanarTests` (25 casos, cada regla con su antiabuso) y una del front para la sección.

## Hecho el 2026-10-20 — cifra de impacto en el inicio
- El inicio muestra el impacto de la comunidad (resumen y "Objetos con nuevo hogar" en el héroe) solo desde
  `UMBRAL_IMPACTO` = 25 objetos (`shared/ui/resumen-impacto.ts`). Por debajo, una cifra pequeña hace ver vacía la
  comunidad; `/impacto` sigue mostrando siempre los datos reales. Una sola petición: `impacto$` se comparte.
- La tarjeta "Este mes" se oculta cuando el mes va en cero (a comienzo de mes restaba más de lo que sumaba).

## Hecho el 2026-10-20 — logros en el perfil
- **Solo reconocimiento** (decisión del dueño): no dan Eco-Puntos, permisos ni descuentos. Se calculan al vuelo en
  `Negocio/Comun/Logros.cs` con hechos que el perfil ya mostraba; no hay tabla ni migración.
- **Catálogo:** Primer intercambio; Truekero, Corazón solidario y Segunda mano con grados bronce, plata y oro (3, 10 y 30);
  Bien calificado (4,5★ o más con 5 calificaciones); Cumplidor (90 % o más concretado, con 5 intercambios); Responde rápido
  (mediana de 12 h o menos, con 3 intercambios); Un año en la comunidad; Vecino pionero (registro antes del 2027-01-01, que
  no se puede ganar después y por eso nunca sale como pendiente).
- **Antifarmeo:** los intercambios por modo cuentan solo los que dieron Eco-Puntos a esa persona
  (`ContarConPuntosPorModoAsync`), así que el tope diario y el de la misma pareja también protegen las medallas.
- **API:** `logros` en `GET /usuarios/{id}/perfil` (solo los obtenidos) y `GET /eco-puntos/logros` (todos con su progreso,
  con sesión).
- **Front:** `app-medallas-logros` en el perfil público y "Tus logros" en `/eco-puntos#logros`; el grado se dice en texto
  ("de plata"), no solo con color, y la barra de avance es un `progressbar` accesible.
- De paso, en el perfil público: "Miembro desde" muestra mes y año en UTC (antes salía el mes anterior por la zona
  horaria) y la ubicación ya no deja una coma suelta.
- Pruebas: `LogrosTests` (catálogo y grados), `LogrosPerfilTests` (perfil público, progreso propio y antifarmeo) y
  `medallas-logros.spec.ts`.

## Hecho el 2026-10-20 — fotos en el chat
- **Privadas:** subida tipo `FotoChat` con la misma URL firmada de siempre; al enviar, el servidor la valida, la re-codifica
  (sin GPS ni EXIF, como las de las publicaciones) y la copia al bucket **privado** `chat` (`Almacenamiento:BucketChat`,
  se crea solo). Nunca pasa por el bucket público.
- **Lectura:** la API entrega a las dos partes una URL firmada de 1 hora, en una sola llamada por página de mensajes
  (`UrlsLecturaChatAsync`). Un mensaje oculto por moderación no trae foto (`tieneFoto` = false). Si la foto ya no existe
  (su autor eliminó la cuenta), el front muestra "Foto no disponible".
- **Mensaje:** columna `Mensajes.FotoUrl` (migración `FotosEnChat`). Con foto, el texto es opcional (pie de foto). La bandeja
  y las citas la resumen como "📷 Foto".
- **Antiabuso:** máximo 20 fotos al día por persona (`ChatService.MaxFotosPorDia`), además del tope de mensajes por hora;
  solo se aceptan fotos propias recién subidas.
- **Denunciables:** se denuncian como cualquier mensaje; el moderador ve la foto en el panel (URL firmada) y "Ocultar
  contenido" la quita del chat. Eliminar la cuenta borra también sus fotos del chat.
- **Front:** botón de cámara en el chat (solo si el almacenamiento está activo), vista previa antes de enviar con el aviso
  de privacidad, foto en la burbuja y visor a pantalla completa.
- Pruebas: `FotosChatTests` (privacidad, fotos ajenas, moderación y tope) y una contra Supabase Storage real (bucket
  privado, limpieza y firma por lotes).

## Hecho el 2026-10-23 — asistente de ayuda con IA (Groq, nivel gratis)
- **Quién la usa** (decisiones del dueño del 2026-10-23): solo cuentas con sesión y correo verificado; los visitantes siguen
  con la guía local. Puede leer **solo los datos de quien pregunta** y **solo orienta**: responde, busca y da botones a rutas
  de la app; nunca publica, acepta ni paga por la persona.
- **Backend:** `POST /api/v1/asistente/preguntar` (`AsistenteController` → `AsistenteService`). El historial lo envía el front
  (máximo 10 turnos, se usan los últimos `Asistente:MaxTurnos`) y no se guarda en el servidor. Herramientas de solo lectura
  con el actor del JWT: `buscar_publicaciones` (catálogo público, máximo 5), `mi_resumen_eco_puntos`, `mis_solicitudes` y
  `mis_publicaciones`, reducidas a lo mínimo (sin correos, coordenadas ni nombres de la otra parte). Máximo 3 rondas de
  herramientas por pregunta. Los botones llegan como `[[ruta|Texto]]` y solo pasan las rutas de una lista blanca y
  `/publicacion/{id}` (máximo 3).
- **Instrucciones** (`InstruccionesAsistente`): reglas, resumen de la guía y cifras vivas de `PoliticaEcoPuntos` (y el aviso de
  pagos pausados si `VentasHabilitadas=false`), cortas por el límite de tokens por minuto del nivel gratis.
- **Groq** (`ModeloGroq`): API compatible con OpenAI, modelo `openai/gpt-oss-120b` con `reasoning_effort=low`
  (configurables), timeout de 15 s y sin redirecciones. Cualquier falla (429 por cupo, error, demora) responde 503
  `asistente_no_disponible`. Cupo por persona: `Asistente:MensajesPorDia` (20) en memoria, 429 `limite_asistente`; además
  la política de límite `asistente` (6 por minuto, `RateLimiting__AsistentePorMinuto`).
- **Configuración:** `Asistente__Proveedor=Groq` + `Asistente__Groq__ClaveApi`. Por defecto `Desactivado`: el front no llama a
  la IA (`asistenteIa` en `GET /configuracion`). Con `Groq` y sin clave, la API no arranca.
- **Front:** `ProveedorIA` pregunta a la IA solo si está activa y el correo verificado; ante 429, 503, demora o sin red,
  contesta la guía local con un aviso. Los temas frecuentes siguen saliendo de la guía local. Texto plano (nunca HTML),
  botones de la respuesta, "¿Te sirvió?" y escalado a PQRS con el comienzo de la respuesta de la IA. Aviso "no escribas datos
  personales" en el encabezado.
- **Privacidad:** Groq agregado a los encargados de la política de datos.
- Pruebas: `AsistenteTests` (integración con un modelo de mentiras: enlaces, actor del JWT, rondas, correo verificado, cupo,
  503 y validación), `AsistenteGroqTests` (petición, llamadas a herramientas, errores y lista blanca) y
  `proveedor-respuestas.spec.ts` en el front.
- **En producción desde el 2026-10-23:** clave de Groq configurada en Render y probada.

## Hecho el 2026-10-23 — monitoreo de errores (Sentry, plan gratis)
- **Por qué:** solo había logs de Render (pocos días) y nadie se enteraba de un error. Con Sentry, cada falla llega agrupada,
  con la ruta y la versión, y avisa por correo. Es opcional: sin DSN queda apagado (desarrollo, pruebas, Docker local).
- **API:** `MonitoreoErrores` (Sentry.AspNetCore) se activa con `Sentry__Dsn`. Reporta lo mismo que ya iba al log como error
  (los 500 de `ManejoErroresMiddleware` y los procesos en segundo plano), nunca los 4xx de dominio. Versión = commit de Render.
- **Front:** `core/monitoreo.ts` (`@sentry/browser`) se activa con `monitoreoDsn` en `config.json`: variable del repositorio
  `SENTRY_DSN_FRONT` (Pages) o la misma variable en la imagen Docker. El SDK se descarga aparte y después de arrancar: sin
  DSN no pesa nada. `ManejadorErrores` reemplaza el `ErrorHandler` de Angular (errores de la app, de la ventana y de las
  promesas, y de navegación). No reporta errores de la API (ni los de `resource()` que los envuelven) ni fragmentos que no
  cargaron. La CSP solo abre el host de ingesta del DSN.
- **Sin datos personales (Ley 1581):** sin usuario, IP, cabeceras, cookies, cuerpo ni consola; sin query ni fragmento en las
  URL (de la página, de las migas y de las URL citadas en los mensajes); los correos se reemplazan por `[correo]`. Sin
  trazas de rendimiento. Sentry agregado a los encargados de la política de datos (región de la Unión Europea).
- **Configuración:** `docs/DESPLIEGUE.md` §7.1 (cuenta en la región UE, dos proyectos, no guardar IP, DSN en Render y en
  GitHub).
- Pruebas: `MonitoreoErroresTests` (un 500 llega sin token, cookie, JWT ni correo; un 404 no se reporta; sin DSN no se
  activa; migas) y `monitoreo.spec.ts`. Verificado en el navegador con un receptor local: llega un evento por error y limpio.
- **En producción desde el 2026-10-24:** cuenta en la región de la UE, proyectos `trueke-api` y `trueke-web`, sin guardar IP
  y con los filtros de datos activos en la organización, DSN en Render y en GitHub. Probado desde la página publicada: el
  error de prueba llegó a Sentry.

## Hecho el 2026-10-24 — impacto ambiental (kilos y CO₂)
- **Estimación por categoría** (`Negocio/Comun/ImpactoAmbiental.cs`): cada intercambio completado suma un objeto (lo
  publicado, igual que "Objetos con nuevo hogar") con el peso y el CO₂ de fabricación de uno típico de su categoría. Son
  factores a la baja, del orden de los estudios de ciclo de vida (WRAP, EPA). Una categoría nueva sin factor usa la de "Otros".
- **API:** `GET /impacto` agrega `kgReutilizados`, `kgCo2Evitado` y `factores` (la tabla, para que el cálculo sea
  verificable). El perfil (`GET /usuarios/{id}/perfil`) agrega `impacto` (objetos, kilos y CO₂ de los intercambios en los que
  la persona entregó o recibió). Solo totales; sin migración.
- **Front:** el resumen del inicio muestra el peso y el CO₂ (siempre con "≈" y el enlace "Cómo lo calculamos"); "Este mes"
  pasa a ir junto a la cifra principal. `/impacto` tiene las dos cifras y la sección `#calculo` con la tabla. El perfil
  muestra "Tu impacto" / "Su impacto" desde el primer intercambio; en el propio, sin intercambios, una invitación a
  explorar. Pipe `kilos` ("8,5 kg", "350 kg", "1,2 t").
- **Arreglado de paso:** `/impacto` mostraba siempre "No pudimos cargar las cifras": el recurso llamaba a `inject()` dentro
  de `stream`, fuera del contexto de inyección (`NG0203`). Ahora tiene prueba (`impacto.spec.ts`).
- Pruebas: `ImpactoAmbientalTests`, `ImpactoTests` (totales, factores y perfil de quien entrega y de quien recibe) y las del
  front (`resumen-impacto.spec.ts`, `impacto.spec.ts`).

## Hecho el 2026-10-24 — recordatorio para confirmar la entrega
- **Dos avisos, solo a quien no ha confirmado** (decisión del dueño): a los 3 días de aceptado ("¿Ya se hizo la entrega?") y
  un día antes del cierre automático (7 días con una confirmación, 30 sin ninguna), diciendo qué pasará mañana. Cada uno sale
  una sola vez (`Solicitud.RecordatorioEntregaUtc` y `RecordatorioCierreUtc`, migración `RecordatorioEntrega`); si el de la
  víspera llega primero, reemplaza al otro.
- Lo envía la tarea de mantenimiento de cada hora (`RecordarEntregasAsync`), con el tipo `EntregaPendiente`: en la app, push
  y correo si la persona no está en línea y tiene activos los avisos de intercambios.
- El asistente explica los plazos. Pruebas en `EntregaTests` (tiempos, sin repetir, solo a quien falta y nada tras completar).

## Hecho el 2026-10-24 — contraofertas y trueke de varios objetos
Decisiones del dueño: negocian las dos partes por turnos, hasta 3 objetos por trueke, sin mezclar objetos y dinero (reemplazado el 2026-11-14 por D-021), máximo
5 contraofertas por solicitud.
- **Al pedir:** en un Trueke se ofrecen de 0 a 3 objetos propios disponibles (`PublicacionesOfrecidasIds`; el campo viejo
  `PublicacionOfrecidaId` se sigue aceptando); en una Compra se puede proponer otro precio (`PrecioPropuestoCop`, sin él vale
  el publicado). En una Donación no hay ni lo uno ni lo otro.
- **Por turnos** (`Solicitud.TurnoDuenio`): quien debe responder la propuesta vigente la acepta (`POST …/aceptar`, ahora
  también para quien solicitó), contraoferta (`POST …/contraoferta`) o se retira (el dueño rechaza, quien solicitó cancela).
  En un trueke la contraoferta siempre son objetos de quien solicitó: el dueño elige cuáles prefiere. Cada contraoferta
  reemplaza la anterior y avisa a la otra parte (`SolicitudContraoferta`, también por push y correo). No se negocia mientras
  la publicación está reservada para otra persona.
- **Varios objetos:** tabla `SolicitudObjetos` (migración `Contraofertas`, que copia el objeto de cada solicitud existente y
  activa RLS como las demás tablas). Al aceptar se reservan todos; al completarse se intercambian todos; si no se concreta,
  o si se retira uno de ellos, vuelven al catálogo.
- **Front:** selector de hasta 3 objetos al proponer y al contraofertar (`SelectorObjetos`), precio propuesto en las compras,
  la tarjeta muestra todos los objetos, el precio, a quién le toca y cuántas contraofertas van, y el diálogo "Hacer una
  contraoferta". El aviso de contraoferta abre la pestaña correcta (`/intercambios?ver=<id>`). El asistente lo explica.
- Pruebas: `ContraofertasTests` (precio por turnos, objetos y reservas, retiro de uno de los objetos, máximo 5, donación),
  `TruekeConObjetoTests`, la migración probada en PostgreSQL (subir con datos, bajar y volver a subir), `tarjeta-solicitud.spec.ts`,
  `selector-objetos.spec.ts` y la E2E de contraoferta en `trueke.spec.ts`.

## Hecho el 2026-10-24 — fundaciones verificadas
Decisiones del dueño: verificación con razón social, NIT y certificado de existencia de la Cámara de Comercio, revisada por
un SuperUsuario; la cuenta sigue siendo normal (puede truekear, vender y donar); "Lo que necesitamos" es una lista propia;
páginas públicas sin sesión; donarle a una fundación no da puntos extra (anti-farmeo igual).
- **Modelo:** tablas `Fundaciones` (una por cuenta: razón social, NIT, descripción, mostrar NIT, estado Pendiente →
  Aprobada | Rechazada, Retirada por moderación, motivo y fechas) y `NecesidadesFundacion` (hasta 10: texto, categoría y
  cantidad opcionales, urgente), con RLS en la misma migración `FundacionesVerificadas`. `Usuarios.NombreFundacion` copia la
  razón social mientras está verificada, para mostrar la insignia sin consultar otra tabla.
- **Solicitud** (`/api/v1/fundaciones/mia`): exige cuenta completa, la declaración de representación y un NIT de persona
  jurídica (empieza por 8 o 9; se calcula el dígito de verificación); el NIT no puede estar pendiente o aprobado en otra
  cuenta. El certificado se sube como Documento (bucket privado) y se borra al aprobar o rechazar. Se puede editar la
  descripción y si se muestra el NIT; razón social y NIT exigen otra solicitud. "Dejar de ser fundación" borra todo.
- **Revisión** (`/api/v1/admin/fundaciones`, solo SuperUsuario con 2FA): listado por estado con enlace al certificado que vence
  en 5 minutos; aprobar, rechazar o retirar la insignia con motivo. Todo queda en la auditoría (`FUNDACION_*`) y se avisa a la
  cuenta (`FundacionAprobada`, `FundacionRechazada`, `FundacionRetirada`); a los SuperUsuarios, `FundacionPorRevisar`.
- **Público:** `GET /fundaciones` (en caché 2 minutos) y `GET /fundaciones/{id}` anónimos, autorizados por el dueño: solo
  datos de la organización (nunca correo, certificado ni datos del representante; el NIT solo si la fundación lo elige).
  `PerfilPublicoDto.NombreFundacion` lleva la insignia a las publicaciones, el perfil, las solicitudes y los comentarios. Una
  cuenta suspendida o eliminada no aparece ni muestra la insignia; suprimir la cuenta borra la fundación y la exportación de
  datos la incluye.
- **Front:** `/fundaciones` (buscador sin tildes), `/fundaciones/:id` con "Lo que necesitamos" (urgentes primero; "Tengo esto"
  abre Publicar como donación con el título y la categoría), Cuenta → Fundación (solicitud con el certificado, estado, perfil y
  necesidades), Administración → Fundaciones (solo SuperUsuario) y la insignia `app-insignia-fundacion` en tarjetas, detalle y
  perfil. Enlaces en el encabezado, el menú y el pie; el asistente lo explica.
- **Legal:** política (datos, finalidad, certificado y conservación) y términos (sección "Fundaciones verificadas"); la versión
  sube a **`2026-10-24`** y pide reaceptarlos.
- Pruebas: `FundacionesTests` (NIT y declaración, foto obligatoria, solo SuperUsuario y certificado temporal que se borra,
  rechazo y nueva solicitud, insignia y retiro, páginas públicas sin datos privados, máximo 10 necesidades sin repetir,
  supresión y exportación), `ArquitecturaTests` con los dos GET anónimos, `fundaciones.spec.ts` (listado, filtro y "Tengo
  esto") y la E2E `fundaciones.spec.ts` (solicitud con el certificado subido a Storage). La aprobación no tiene E2E: el
  ambiente E2E no tiene SuperUsuario con 2FA.

## Hecho el 2026-10-24 — aviso a la fundación al donarle desde "Tengo esto"
- "Tengo esto" agrega `fundacion` y `necesidad` a la URL de Publicar; al crear una **Donación**, Publicar envía
  `CrearPublicacionRequest.ParaNecesidadId` (se ignora al editar y en los otros modos). En la revisión se avisa que la
  fundación se enterará.
- Si la necesidad existe, su fundación está aprobada, la cuenta no está suspendida ni eliminada, no es la misma persona y no
  hay bloqueo en ninguna dirección, la fundación recibe `DonacionParaFundacion` (RecursoId = PublicacionId) con el nombre
  público de quien dona (nunca su correo), el título y la necesidad; también por push (abre `/publicacion/<id>`) y por correo
  si tiene activos los avisos de intercambios. Límite: un aviso por donante y fundación cada 24 h (se cuenta sobre las
  notificaciones guardadas, sin tabla nueva). El aviso nunca hace fallar la publicación.
- La publicación no se reserva ni se muestra distinto: la fundación la pide como cualquier persona. Sin Eco-Puntos extra.
- Pruebas: `DonacionesParaFundacionTests` (aviso con enlace y correo sin el correo del donante, límite de 24 h, fundación
  retirada, bloqueo en las dos direcciones, otro modo y necesidad inexistente), `publicar.spec.ts` y `fundaciones.spec.ts`.

## Hecho el 2026-10-25 — venta que también acepta trueke
Decisiones del dueño: la casilla solo existe en Compra y venta, sin mezclar objetos y dinero en una misma propuesta (reemplazado el 2026-11-14 por D-021), y el
intercambio cuenta en el modo en que se cerró.
- **Al publicar:** casilla "También acepto trueke" (`Publicacion.AceptaTrueke`, se ignora en Trueke y Donación). La
  publicación muestra la insignia "Acepta trueke" y también sale en el filtro Trueke del catálogo, en "Cerca de mí" y en
  las coincidencias de "Lo que busco".
- **Al pedir:** el interesado elige "Quiero comprarlo" (precio, como siempre) o "Te propongo un trueke" (de 1 a 3 objetos
  suyos). Cada solicitud guarda su modo (`Solicitud.Modo`; la migración `VentaAceptaTrueke` copia el de la publicación en
  las existentes). En las contraofertas de estas ventas se puede pasar de precio a objetos o al revés.
- **Al completarse:** suma como trueke (10 Eco-Puntos y contador de truekes) si se cerró con objetos, o como compra (5) si se
  pagó; la `Transaccion` y el registro de compras del oferente usan ese modo.
- Pruebas: `VentaAceptaTruekeTests` (solo en Compra, filtro, venta sin casilla, cambio de modo en las contraofertas, puntos de
  cada caso), `tarjeta-solicitud.spec.ts` y la E2E de la venta que acepta trueke en `trueke.spec.ts`.
- **Aviso a quien ya vendía (2026-10-26):** la migración `AvisoVentaAceptaTrueke` deja una notificación
  `NovedadVentaTrueke` (una por persona) a quien tenía ventas visibles sin la casilla. Al abrir la cuenta sale una franja
  (`AvisoNovedad`) con "Ver mis ventas" y "Entendido"; las dos la marcan leída, así que no vuelve en ningún dispositivo.
  Pruebas: `aviso-novedad.spec.ts` y la de la migración en `PostgreSqlTests`.

**Revisión de dos propuestas externas (2026-10-26), no adoptadas:** el health con consulta a la BD (`/health/ready`), las
páginas estáticas para buscadores (`generar-seo.mjs`) y la pantalla de carga ya existían. El filtro anti-XSS con
HtmlSanitizer no aplica: la API solo devuelve JSON, Angular escapa todo y el texto ya se valida con `TextoSeguro`; además
rechazaría textos normales como "3 < 5" y guardaría el contenido en los registros.

**Texto plano sin marcado (2026-11-14):** `TextoSeguro` ahora también rechaza lo que tiene forma de etiqueta HTML (un `<`
seguido de una letra, `/`, `!` o `?`), en todos los textos libres; "3 < 5", "<3" y las comillas siguen siendo válidos y no
se registra el contenido rechazado. La descripción de una publicación exige al menos 10 caracteres (antes 1). Las mismas
reglas están en el front (`textoSeguro` en `validadores.ts`). Lo ya guardado no se toca: se sigue mostrando escapado.
Paquetes `Microsoft.*` a 10.0.15 por el aviso GHSA-wr8v-9x5q-ggcm del backplane Redis de SignalR.

## Hecho el 2026-11-01 — la foto de perfil en revisión o rechazada no la ven los demás
- **Foto pública aparte (migración `FotoPublica`):** `Usuario.FotoPublicaUrl` es la foto que ven los demás (perfil,
  publicaciones, comentarios, chat, calificaciones, fundaciones, negocios y empresas, todo por `Mapeos.FotoVisible`). Una foto
  nueva en revisión no la reemplaza: los demás siguen viendo la última aprobada (que se conserva en el almacenamiento hasta
  entonces) o las iniciales; al aprobarla pasa a ser la pública y la anterior se borra. Una foto rechazada deja de verse (si
  era una nueva en revisión, queda la anterior aprobada; una denuncia "la foto no es de una persona" quita también la pública).
  La persona sigue viendo su foto actual en *Mi cuenta* con el aviso de revisión o de rechazo. La migración copia como pública
  la foto aprobada o aún sin revisar (anterior a la regla); las que esperan a un moderador o fueron rechazadas dejan de verse.
- **Cuenta completa:** una foto en revisión sí cuenta para `Guardas.ExigirCuentaCompleta` (la persona no espera al moderador);
  una rechazada cuenta solo hasta su plazo (`TieneFotoValida`). Sin cambios.
- **Foto rechazada = cambiarla para continuar:** en el front, la guarda global `exigirFotoReal` lleva a *Mi cuenta* (con
  `?volver=`) a quien tenga la foto rechazada; solo deja abrir lo legal, la ayuda, la privacidad de la cuenta y el propio perfil.
- **Rechazar una foto ya aprobada:** en *Administración → Usuarios* se ve la foto actual y su estado, con el botón
  **Rechazar foto** (motivo editable; la persona recibe el aviso y el correo de siempre). Sirve para fotos que el detector dio
  por buenas pero no muestran a la persona (imágenes de internet, dibujos con cara).

## Hecho el 2026-11-01 — captcha con Cloudflare Turnstile, foto de perfil y fecha de registro
- **Captcha (PR #216):** reCAPTCHA v3 se cambió por **Cloudflare Turnstile**: gratis sin tope de evaluaciones, sin cookies de
  seguimiento y sin umbral de puntaje. `VerificadorTurnstile` consulta el siteverify de Cloudflare, exige la misma acción y falla
  cerrado; en el front, widget explícito `interaction-only` (si Cloudflare duda, aparece una casilla en un recuadro flotante).
  CSP con `challenges.cloudflare.com`. Producción no arranca con las claves de prueba de Turnstile, y solo con ellas se acepta
  la respuesta sin acción (Cloudflare no la devuelve en modo prueba). Widget "Managed" con el hostname `ingmarting.github.io`;
  las claves están en Render. Política de privacidad y declaración de accesibilidad: Cloudflare como encargado (sin subir la
  versión; ver Pendiente).
- **Foto de perfil (PR #217):** si el detector está activo pero no pudo revisar una foto (el modelo no cargó o no leyó la
  imagen), ya no se acepta en silencio como "sin revisar": queda en revisión para un moderador. El panel de fotos avisa si el
  detector no funciona en el servidor (`detectorDisponible`); en producción no aparece el aviso (el detector funciona). En
  *Mi cuenta*, la foto propia se abre en grande con el mismo visor del perfil público.
- **Fecha de registro (PR #218):** el perfil público dice "Miembro desde el 15 de octubre de 2026". La API envía el día de
  registro (fecha de Colombia) a las 12:00 UTC, sin la hora exacta.

## Hecho el 2026-10-30 — administración más rápida y vertical, Negocios en el menú, precio de destacar
- **Por qué la administración "no cargaba":** en Angular 22, leer `value()` de un recurso que falló lanza un error. Si una
  petición del panel fallaba (típico en el arranque en frío de Render), la vista se rompía en silencio: tabla vacía, sin
  "Cargando…" ni mensaje. Ahora cada sección lee `datos()` (solo con `hasValue()`) y muestra `<app-error-carga>` con
  **Reintentar**. El contador del panel tampoco se rompe si la cola falla.
- **Medición:** en local, cada petición del panel tarda 17-36 ms y las consultas (`GET /admin/usuarios` pagina y cuenta sobre
  `Usuarios`, sin `Include`) no son el cuello de botella. En producción, con la API despierta, 150-200 ms; la primera vez que
  se usa cada consulta, 0,5-1,5 s (compilación de EF y JIT).
- **Arranque en frío:** la imagen Docker se publica con **ReadyToRun** (`linux-x64`). Medido con 0,1 CPU y 512 MB (lo de
  Render gratis): de 45-77 s a 19-34 s hasta `/health/live`.
- **Navegación vertical:** la administración pasa de 15 pestañas horizontales a una barra lateral fija agrupada (Moderación,
  Personas, Organizaciones, Dinero y Plataforma) con `aria-current`; en celular y tablet, un selector nativo con los mismos
  grupos.
- **Negocios** en el menú principal de escritorio, junto a Fundaciones (en celular ya estaba en el menú de la cuenta).
- **Monitor de cron-job.org:** pasa a cada 5 min (`docs/DESPLIEGUE.md` §7.2, con los pasos y el aviso de que cron-job.org
  desactiva solo un trabajo tras varios fallos). Lo configura el dueño.
- **Destacar:** de $6.000 a **$5.000** por 7 días (con 25 % / 40 % de descuento: $3.750 / $3.000). Referencia: OLX ya no opera
  en Colombia (2023); impulsar en Facebook Marketplace pide ~US$1 al día (~$4.000 diarios); Mercado Libre cobra destacados
  solo en vehículos e inmuebles ($90.000+). Los términos no citan el precio: no cambia la versión legal.
- **Aportes ("Apoya"):** con Wompi una donación de $1.500 deja ~$620 (2,65 % + $700 + IVA). Las alternativas quedan para
  decisión del dueño (ver Pendiente).

## Hecho el 2026-10-30 — retención: "¿Sigue disponible?", resumen semanal, logros y metas
Paso 7 del plan de producto (Bloque 5, D-018). Migración `Retencion`. **Cambiado el 2026-12-27 (D-023): la pausa automática
se quitó; la pregunta queda como recordatorio y las publicaciones no salen del catálogo.**
- **"¿Sigue disponible?"** (`IRetencionService`, desde `MantenimientoHostedService` cada hora): a una publicación disponible sin
  actividad en 30 días (no se publicó, impulsó, editó ni confirmó, y no recibió solicitudes) se le pregunta al dueño con una
  notificación (`PublicacionSigueDisponible`) y, si tiene activos los avisos de intercambios, un correo con todas sus
  publicaciones en esa situación. Si nadie responde en 7 días, pasa al estado nuevo **`Pausada`** (`PublicacionPausada`): sale del
  catálogo y del detalle para los demás, pero no se borra. El dueño responde o reactiva con
  `POST /publicaciones/{id}/sigue-disponible` (reactivar exige cuenta completa, como publicar); editar o impulsar también cuenta
  como respuesta. Las pausadas siguen contando para el límite del plan. Columnas `DisponibilidadPedidaUtc` y
  `DisponibilidadConfirmadaUtc` en `Publicaciones`.
- **Resumen semanal por correo** (`Usuario.ResumenSemanal`, apagado por defecto; Cuenta → Avisos): una vez cada 7 días, las
  publicaciones nuevas en su localidad y las coincidencias con "Lo que busco", sin las de personas bloqueadas. Si no hay
  novedades no se escribe. Se marca antes de enviar, así que nunca llega dos veces.
- **Logros nuevos:** "Aliado de fundaciones" (entregó una donación publicada para una necesidad), "100 kg reutilizados" (suma de lo
  que entregó y recibió en `RegistrosImpacto`) y "Primera campaña" (entregó un objeto ligado a una campaña de empresa). Salen de los
  registros de impacto, así que solo cuentan las entregas con doble confirmación.
- **Metas comunitarias** (tabla `MetasComunitarias` con RLS; Administración → Factores de impacto, solo SuperUsuario con
  `PUT/DELETE /admin/impacto/metas`, con auditoría): kilos al mes por localidad, una por localidad y como mucho 12. Solo en
  localidades con al menos 3 intercambios, y el avance del mes se oculta mientras tenga menos de 3. `/impacto` las muestra con
  una barra de progreso.
- **Arreglo:** el panel de administración llamaba a `inject` dentro de `rxResource` (error NG0203 y contador de pendientes vacío).
- **Textos legales:** los términos (sección "Publicaciones inactivas") y la política (resumen semanal) cambian; versión
  `2026-10-31`. **Revisar con abogado.**
- Pruebas: `RetencionTests` (pregunta, pausa, reactivación, editar como respuesta, resumen una vez por semana, metas con el mínimo
  y el logro de 100 kg), `LogrosTests` y `PostgreSqlTests` (columnas nuevas y RLS).

## Hecho el 2026-10-30 — empresas, campañas e informes
Decisiones de diseño en `docs/DECISIONES.md` (D-017).
- **Empresa** (`Empresa`, `MiembroEmpresa`, `Campana`; migración `EmpresasCampanasInformes`, con RLS en las tablas nuevas):
  persona jurídica con razón social, NIT (empieza por 8 o 9) y certificado de la Cámara de Comercio. La registra una cuenta
  completa (Mi cuenta → Empresa, `POST /empresas/mia`), que queda como su primer Admin, y la verifica el SuperUsuario con el
  mismo flujo de documentos que las fundaciones (Administración → Empresas e informes, `POST /admin/empresas/{id}/aprobar|rechazar|retirar`;
  el certificado se borra al decidir). No es un rol de seguridad ni tiene cobro en la plataforma: se acuerda por cotización.
- **Miembros por invitación:** el Admin crea un enlace de un solo uso que vence en 7 días (`POST /empresas/mia/invitaciones`;
  en la base solo queda el SHA-256 del código) y lo comparte por su cuenta: nunca se busca a nadie por correo. Quien lo abre
  entra con `POST /empresas/unirse`. Roles Admin (equipo y campañas) y Miembro; una cuenta, una empresa; hasta 50 miembros; la
  empresa no se queda sin Admin. Al suprimir la cuenta se quita su membresía.
- **Campañas** (nombre y fechas en días de Colombia, hasta 366 días): los miembros ligan una publicación a una campaña activa
  de su empresa al publicar (`CrearPublicacionRequest.CampanaId`; solo el dueño ve la campaña en la publicación) y
  `RegistroImpacto.CampanaId` la guarda al completarse el intercambio. Cada campaña muestra publicaciones, objetos entregados,
  kilos y CO₂e.
- **Informe de impacto** (`InformeImpacto`): lo emite un Administrador (`POST /admin/empresas/{id}/informes`, con auditoría y
  aviso a los miembros) por campaña o de todas, con un periodo que ya pasó. Guarda una foto inmutable en JSON de los registros
  (cada uno con su factor y versión) y su huella SHA-256. El PDF (QuestPDF, licencia Community, probado en linux-x64 dentro de la
  imagen `aspnet:10.0`) tiene portada, resumen, metodología con su versión y la cita de `docs/METODOLOGIA-IMPACTO.md`,
  resultados por material, localidad y modo, trazabilidad anonimizada (un código por intercambio, sin personas ni títulos) y
  anexos (factores usados con su fuente, definiciones, qué no se afirma y la huella). El CSV (`ArchivoCsv`, ";") trae las mismas
  filas. Los descargan sus miembros (`GET /empresas/mia/informes/{id}/pdf|csv`) y la administración.
- **Foto de evidencia** (`EvidenciaEntrega`): al confirmar la entrega cada parte puede adjuntar una foto (subida como FotoChat:
  pasa por `ProcesadorImagenes` y queda en el bucket privado del chat). Solo la ven las dos partes
  (`GET /solicitudes/{id}/evidencias`) y la administración (`GET /admin/solicitudes/{id}/evidencias`, con auditoría); el informe
  solo dice si la entrega tiene foto.
- **Textos legales:** la política (datos de empresa y fotos de la entrega) y los términos (sección "Empresas, campañas e
  informes de impacto") cambian; versión `2026-10-30`. **Revisar con abogado.**
- Pruebas: `EmpresasTests` (verificación, invitación de un solo uso, roles, campañas, informe con el PDF y el CSV dando las
  mismas cifras, informe igual tras cambiar un factor, fotos solo para las partes) y `PostgreSqlTests` (columna nueva y RLS).

## Hecho el 2026-10-29 — plan Negocio con vitrina
Decisiones del dueño: el directorio y la vitrina son públicos (como las fundaciones) y el sello lo da un moderador revisando el
NIT contra el RUES.
- **Nombre:** el plan Empresa se llama **Negocio** en toda la interfaz, en los mensajes de la API y en la descripción de las
  facturas nuevas. Internamente sigue siendo `TipoCuenta.Empresa` y los conceptos de pago `Empresa`/`EmpresaAnual`, para no
  romper los pagos. Los **términos** todavía dicen "plan Empresa": cambiarlo exige una versión legal nueva (pendiente abajo).
- **Perfil de negocio** (`PUT /usuarios/yo/empresa`): además del nombre comercial y el NIT, descripción (600) y horario (120).
- **Sello "Negocio verificado"** (`Usuario.NitVerificadoUtc`, `NitRechazadoUtc`; migración `PlanNegocioVitrina`): Administración
  → Negocios (`GET /admin/negocios`, `POST /admin/negocios/{id}/verificar|rechazar`, moderadores con 2FA, auditoría). Cambiar el
  NIT o el nombre comercial quita el sello y lo devuelve a la fila; uno rechazado sale de la fila hasta que lo corrijan. La
  tarjeta y el detalle de una publicación ya no muestran el ícono de verificado por solo tener el NIT escrito.
- **Directorio `/negocios` y vitrina `/negocios/:id`** (públicos, `GET /negocios` en caché de 2 minutos; autorizados por el dueño el
  2026-10-29): nombre comercial, foto, zona, descripción, horario, sello, calificaciones y el catálogo de la cuenta con búsqueda
  (`GET /publicaciones?propietarioId=…`). Enlaces en el pie, el menú de cuenta y el perfil público.
- **Estadísticas de toda la cuenta** (`GET /negocios/mio/estadisticas`, planes Premium y Negocio; página Mi cuenta →
  Estadísticas): vistas de 30 días con su serie diaria, solicitudes recibidas, intercambios, cuántas personas guardaron sus
  publicaciones y las 5 más vistas.
- **Medios de pago visibles** en Planes y en la recarga: tarjeta, PSE, Nequi o Bancolombia, según los que tenga activos Wompi.
- Pruebas: `NegociosTests` (directorio y vitrina, sello y su pérdida al cambiar el NIT, rechazo, estadísticas solo con plan),
  `ArquitecturaTests` (los dos endpoints anónimos nuevos) y `negocios.spec.ts`.

## Hecho el 2026-10-29 — fundaciones 2.0 (régimen tributario, progreso y lo que piden)
- **Régimen Tributario Especial:** `Fundacion.RegimenTributarioEspecial` con `NotaRegimen` (la evidencia que revisó el equipo,
  nunca pública) y `RegimenRevisadoUtc`. El SuperUsuario lo marca o lo quita en Administración → Fundaciones
  (`POST /admin/fundaciones/{id}/regimen`, con auditoría); retirar la verificación lo quita. En público solo dice
  "Régimen Tributario Especial", sin prometer que la donación sea deducible.
- **Progreso de las necesidades:** `NecesidadFundacion.Recibidos` y `CubiertaUtc`. Una donación publicada desde "Tengo esto" (o
  eligiendo una sugerencia) queda ligada a la necesidad (`Publicacion.NecesidadFundacionId`, sin llave foránea: la fundación
  puede borrar la necesidad). Al completarse con doble confirmación y recibirla la propia fundación, suma 1; al llegar a la
  cantidad se cubre sola. La fundación corrige lo recibido, la marca cubierta o la vuelve a abrir; las cubiertas no cuentan
  para el máximo de 10 y se ven con "¡Cubierta, gracias a la comunidad!".
- **"Lo que piden las fundaciones"** (`/fundaciones/necesidades`): todas las necesidades abiertas, urgentes primero, con
  filtros por texto, categoría, zona y urgencia. Sale del listado público de fundaciones (que ahora trae las abiertas de cada
  una), así que no hay un endpoint anónimo nuevo.
- **Sugerencias al donar:** en el último paso de publicar una donación se muestran hasta 3 necesidades abiertas parecidas
  (misma categoría o palabras del título en común; las urgentes pesan un poco más).
- Migración `FundacionesProgresoYRegimen`. Pruebas en `FundacionesTests` (régimen con evidencia, progreso hasta cubrirse,
  máximo sin contar las cubiertas).

## Hecho el 2026-10-29 — impacto 2.0 (peso, material y registro inmutable)
Metodología 2.0.0 (`docs/METODOLOGIA-IMPACTO.md`).
- **Publicación:** `PesoEstimadoKg` (0,05 a 500) y `Material` opcionales. Al publicar, "Se parece a…" llena ambos con un
  objeto típico (`GET /impacto/objetos-tipicos`, con sesión); sin ellos se usan el peso y el material típicos de la categoría.
- **Factores** en la tabla `FactoresImpacto` (9 materiales, versión 2.0.0, con fuente). El SuperUsuario los cambia en
  Administración → Impacto (`PUT /admin/impacto/factores/{material}`), con una fuente y una versión nueva; queda en la auditoría.
- **Registro inmutable** `RegistrosImpacto`: uno por objeto entregado al completarse un intercambio que ambas partes
  confirmaron (también los objetos ofrecidos en un trueke, en el sentido contrario), con kg, origen del peso, material,
  factor, versión, modo, localidad y fecha. Cambiar un factor no reescribe lo contado. La migración `ImpactoPorPesoYMaterial`
  registró los intercambios anteriores confirmados por las dos partes (con los típicos de su categoría) y activó RLS.
- **Corrección:** el cierre automático con una sola confirmación ya no da Eco-Puntos, reputación, bono ni impacto (antes los
  daba, contra la regla de "solo lo que confirman los dos"). Avisa con `IntercambioCerradoSinConfirmar`, y los recordatorios
  dicen que sin la confirmación de los dos no se suman puntos.
- **`/impacto`:** filtros por periodo (mes, trimestre o año en curso, hora de Colombia), modo y localidad (solo las que tienen
  al menos 3 intercambios; si un filtro deja menos de 3, se reservan las cifras), desglose por material, qué parte de los
  kilos fue declarada, la versión de la metodología y las tablas de factores y pesos típicos. Cada combinación queda 10
  minutos en caché; cambiar un factor la invalida.
- **Perfil:** el impacto personal sale de los registros (lo que entregó y lo que recibió).
- No se hizo la foto de evidencia al confirmar la entrega: pasa al paso de empresas e informes, donde sirve para la
  trazabilidad.
- Pruebas: `ImpactoAmbientalTests` (peso declarado o típico, sentido de cada objeto, factor inmutable, versión, periodos),
  `ImpactoTests` (totales públicos, perfil, cambio de factor sin reescribir, filtros y reserva, objetos típicos),
  `EntregaTests` (cierre con una confirmación sin puntos ni impacto), una prueba de PostgreSQL del relleno al migrar e
  `impacto.spec.ts`.

## Hecho el 2026-10-29 — moderación de publicaciones por riesgo
Decisión del dueño: solo las publicaciones de riesgo esperan a un moderador; las demás salen al instante.
- **Estado** en `Publicacion`: `EstadoModeracion` (Aprobada, Pendiente, Rechazada), `PuntajeRiesgo`, `MotivosRiesgo`,
  `MotivoRechazo` y `EnRevisionDesdeUtc` (migración `ModeracionPorRiesgo`; lo ya publicado queda "Aprobada"). `EsVisible`
  exige no estar oculta y estar aprobada: lo usan el catálogo, el perfil, las cercanas, las destacadas, las sugerencias, los
  favoritos, los comentarios, las solicitudes, los objetos ofrecidos en un trueke y las denuncias. No se puede impulsar ni
  destacar mientras espera.
- **Evaluador** (`Negocio/Moderacion/EvaluadorRiesgo.cs`, puro y explicable: cada señal deja su motivo). Pesos: primeras 3
  publicaciones de la cuenta 100, posible artículo prohibido 100 (lista tomada de los términos, ampliable por configuración,
  sin palabras de uso común como "pistola de silicona" o "pilas AAA"), teléfono, correo o enlace en el texto 60, contenido
  ocultado por denuncias en los últimos 6 meses 60, invitar a WhatsApp/Telegram/Instagram 30, cuenta de menos de 7 días 30,
  foto de perfil en revisión 30, identidad sin verificar 10. Desde 50 espera revisión. Nequi y similares no cuentan (las
  ventas se pagan por fuera). Lo que publica un moderador no espera.
- **Cuándo:** al crear y al editar (una edición no "limpia" lo que la mandó a revisión y conserva su lugar en la fila; una
  rechazada vuelve a la fila al corregirla, marcada "Corregida tras un rechazo"). Con 3 personas distintas denunciándola
  (`Moderacion:DenunciantesParaRevisar`) sale del catálogo hasta revisarla; las denuncias siguen su curso aparte.
- **Cola:** `GET /admin/moderacion/publicaciones` (primero las de más riesgo, luego las más antiguas; hasta 100),
  `GET /admin/moderacion/cola` (contador), `POST /admin/moderacion/publicaciones/aprobar` (en lote, hasta 50; las ya
  resueltas se ignoran) y `POST /admin/moderacion/publicaciones/{id}/rechazar` (con motivo). Moderador con 2FA, auditoría y
  nadie revisa lo propio. Al aprobarla entra como recién publicada.
- **Avisos:** al dueño, `PublicacionEnRevision`, `PublicacionAprobada` y `PublicacionRechazada` (con el motivo y cómo
  corregirla). A los moderadores, el evento SignalR `colaModeracion` con el total, que mueve el contador de la pestaña.
- **Front:** Administración → Publicaciones (pestaña por defecto, con contador en vivo): la publicación en grande con sus
  fotos, los motivos y quién publica (antigüedad e identidad); **A** aprueba, **R** rechaza con motivos de un clic, flechas
  para moverse, **X** marca para "Aprobar marcadas". El dueño ve "En revisión" o "Por corregir" con el motivo en Mis
  publicaciones y en el detalle. Verificaciones de identidad: la foto de perfil junto al documento y tres comprobaciones
  (cara, nombre, documento legible) que se marcan antes de aprobar.
- **Configuración** (`Moderacion`): `PreAprobacion` (true), `UmbralRiesgo` (50), `PrimerasRevisadas` (3), `DiasCuentaNueva`
  (7), `DenunciantesParaRevisar` (3), `ArticulosRestringidos` (lista adicional). En las E2E está apagada porque todas sus
  cuentas son nuevas; se prueba en `ModeracionPublicacionesTests`.
- No se hizo el clasificador de texto con IA (opcional en el plan): las reglas cubren lo pedido y no envían texto a terceros.
- Pruebas: `EvaluadorRiesgoTests` (señales, falsos positivos comunes, lista configurable), `ModeracionPublicacionTests`
  (entidad), `ModeracionPublicacionesTests` (primera publicación en revisión y aprobada, rechazo y corrección, 3 denunciantes,
  permisos) y `publicaciones-pendientes.spec.ts` (atajos y aprobación en lote).

## Hecho el 2026-10-29 — foto de perfil real (debe verse la cara)
Decisiones del dueño: es requisito indispensable; detector automático con revisión humana solo en los casos dudosos; quien ya
tenía una foto sin rostro recibe un aviso y 7 días para cambiarla.
- **Detector local** (`Negocio/Archivos/DetectorRostros.cs`): modelo YuNet de OpenCV Zoo (MIT, 230 KB, incrustado en el
  ensamblado) con ONNX Runtime. Corre en el propio servidor: ninguna foto sale a terceros. Solo detecta que hay una cara; no
  reconoce a nadie ni guarda rasgos. Además del recuadro usa los 5 puntos (ojos, nariz, boca) para descartar formas que solo
  se parecen a una cara: el logo circular de la plataforma engañaba a un modelo sin esos puntos (UltraFace, descartado).
- **Regla** (`ReglaFotoPerfil`): sin rostro → 400 al subirla y no se conserva; una cara clara (confianza ≥ 0,9, rasgos en
  orden y al menos 1,5 % de la foto) → aprobada; lo demás (cara pequeña, varias caras parecidas, dudosa) → "en revisión",
  sin bloquear mientras tanto. La foto de Google solo se importa si muestra un rostro (el avatar con la inicial no sirve).
- **Estados** en `Usuario` (`EstadoFoto`, `MotivoRechazoFoto`, `PlazoCambioFotoUtc`, `FotoRevisadaUtc`; migración
  `FotoPerfilReal`, las cuentas existentes quedan "SinRevisar"). `Guardas.ExigirCuentaCompleta` trata como "sin foto" una
  rechazada con el plazo vencido (403 `foto_requerida` con su propio mensaje).
- **Fotos anteriores a la regla:** `RevisionFotosPerfilHostedService` las revisa por lotes (`FotosPerfil:TamanoLote`, con
  pausas) a los 3 minutos del arranque y cada 6 horas. Si no muestran un rostro: rechazada con 7 días de plazo, notificación
  y correo obligatorio ("Cambia tu foto de perfil"). Las que no se pueden leer se reintentan al día siguiente.
- **Moderación:** `GET /admin/fotos` y `POST /admin/fotos/{id}/aprobar|rechazar` (Moderador con 2FA, auditoría). Página
  Administración → Fotos de perfil: una foto grande a la vez, **A** aprueba, **R** rechaza con motivos de un clic, flechas
  para moverse. Nuevo motivo de denuncia "Su foto de perfil no muestra a la persona" (solo contra una persona): al resolverla
  con "Ocultar" se rechaza la foto con el mismo plazo.
- **Front:** en Mi cuenta → Perfil, el estado de la foto (en revisión o rechazada con motivo y fecha límite) y las reglas
  (cara de frente, sin logos, dibujos, mascotas ni paisajes). Franja global con la fecha límite o con el plazo vencido. La
  guarda de cuenta completa usa `fotoValida`.
- **Configuración** (`FotosPerfil`): `DetectorHabilitado`, `RevisarExistentes`, `DiasPlazoCambio` (7), `TamanoLote` (25).
- Pruebas: `FotoPerfilRealTests` (regla, rasgos, el modelo real con un retrato de dominio público de la NASA y con el logo, y
  los estados de la entidad), `FotosPerfilTests` (subida sin rostro, dudosa y aprobada por un moderador, rechazo con plazo y
  bloqueo al vencer, revisión de las fotos anteriores, denuncia por foto) y `fotos.spec.ts` (atajos de la cola).

## Hecho el 2026-11-06 — todo lo pendiente le llega a la moderación
- **Avisos:** `IAvisosModeracion` (Negocio/Comun) centraliza los avisos a moderadores (campana, tiempo real y push). Ahora avisan
  también la primera denuncia de cada contenido (las siguientes del mismo contenido no repiten), la publicación que queda
  por aprobar, la foto de perfil que el detector dejó en duda (un aviso por lote en la revisión de fotos anteriores), la
  verificación de identidad pagada y el NIT de un negocio por verificar. Fundaciones y empresas siguen yendo solo al SuperUsuario.
  Quien origina el pendiente nunca se avisa a sí mismo. El aviso no lleva el contenido denunciado ni quién denunció.
- **Insignias del panel:** `GET /admin/pendientes` cuenta cada pestaña con los mismos filtros de sus filas (denuncias agrupadas
  por contenido). El evento `colaModeracion` del hub envía ese objeto completo y un filtro de MVC lo reemite tras cualquier
  POST/PUT/PATCH/DELETE correcto en `/api/v1/admin/...`, así lo que un colega resuelve baja en vivo para todos. El
  encabezado muestra un punto en el avatar y el número junto a "Moderación" (fuera del panel solo con 2FA activo).
- **Correo resumen:** `ResumenModeracionHostedService` cada `Moderacion:ResumenCorreoHoras` (4 por defecto; 0 lo apaga)
  escribe a cada moderador que no está en línea, solo si hay pendientes y cambiaron desde el último correo. Solo números y
  un enlace a `/admin`.

## Hecho el 2026-11-06 — moderación del chat sin leer conversaciones
- **Filtro automático** (`FiltroChat`, reutiliza las expresiones de `EvaluadorRiesgo`): no se envían los mensajes con
  artículos claramente ilícitos (armas de fuego, municiones, explosivos, drogas, medicamentos controlados); los que comparten
  teléfono, correo, enlace o invitan a WhatsApp/Telegram, o mencionan algo dudoso ("cachorros", "réplica"), se envían
  **marcados** (`Mensaje.MarcadoUtc`, migración `MensajesMarcados`) y ambas partes ven un aviso de seguridad.
  Lista adicional en `Moderacion:ArticulosRestringidos`. El mensaje de la solicitud inicial no pasa por el filtro.
- **Revisión con contexto:** pestaña Chat del panel. `GET /admin/chat/marcados`, `GET /admin/chat/mensajes/{id}/contexto`
  (10 antes y 10 después; 404 si el mensaje no está marcado ni denunciado; cada lectura queda en la auditoría como
  `CHAT_CONTEXTO_VISTO`) y `POST .../resolver` (Descartar u Ocultar; al ocultar se avisa al autor con `MensajeOcultado`).
  Las denuncias de mensajes enlazan a esa vista. Aviso `MensajeMarcado` a moderación: uno por conversación al día.
- Términos y política de datos explican el filtro. **Pendiente del dueño:** decidir si este cambio sube la versión de los
  términos (obligaría a todos a aceptarlos de nuevo).

## Hecho el 2026-11-14 — mercancía nueva distinta de la segunda mano (PR 1 de 4)
Decisiones del dueño: quien publica algo "Nuevo" dice si es mercancía para vender o algo sin usar que ya tenía; un negocio con
el plan vigente que publica algo nuevo siempre vende mercancía; la mercancía nueva no es segunda mano y más adelante no sumará
kilos ni dará los Eco-Puntos de una compra (PR 2). Plan completo: mercancía nueva, impacto 2.1.0 con 1 Eco-Punto por venta de
mercancía, ropa interior/medias/trajes de baño solo nuevos, y trueke con complemento en dinero.
- **Modelo:** `Publicacion.EsMercanciaNueva` (solo vale con condición Nuevo; migración `MercanciaNueva`, que marca como mercancía
  lo "Nuevo" que ya tenían publicado los negocios con plan vigente). `CrearPublicacionRequest.EsMercanciaNueva`; el servidor
  fuerza true a un negocio con plan vigente y false si la condición no es Nuevo.
- **API:** `PublicacionDto.EsMercanciaNueva` (también en los objetos ofrecidos y en la cola de moderación) y filtro `origen`
  (`SegundaMano` o `MercanciaNueva`) en `GET /publicaciones` y `/publicaciones/cercanas`. Las búsquedas guardadas todavía no
  guardan el origen.
- **Front:** al elegir Nuevo en Publicar se pregunta el origen (a un negocio se le explica que sale como «Producto nuevo»); la
  tarjeta y el detalle muestran «Producto nuevo» o «Nuevo sin usar» con una frase clara (`infoOrigen` en `api/tipos.ts`); el
  catálogo tiene el filtro «Segunda mano o nuevo».
- Pruebas: `MercanciaNuevaTests`, `publicar.spec.ts` y las columnas nuevas en `PostgreSqlTests`. Sin verificar en pantalla: la
  vista previa del navegador no pudo abrir el front.

## Hecho el 2026-11-14 — impacto 2.1.0 y Eco-Puntos de la mercancía nueva (PR 2 de 4)
Decisión del dueño: una venta de mercancía nueva da 1 Eco-Punto (no 5), no cuenta para "Segunda mano" y no suma kilos (D-019).
- **Impacto:** `ImpactoAmbiental.Registros` omite los objetos con `EsMercanciaNueva` (por objeto: en un trueke el otro sí suma).
  Metodología 2.1.0 en `docs/METODOLOGIA-IMPACTO.md`. La migración `ImpactoSinMercanciaNueva` sube a 2.1.0 solo los factores que
  siguen en 2.0.0 (uno que el SuperUsuario ya cambió no se toca); los registros viejos conservan su versión.
- **Puntos y logros:** `PoliticaEcoPuntos.PuntosVentaMercanciaNueva` (1, publicado en `GET /eco-puntos/politica`),
  `Transaccion.VentaMercanciaNueva` (la compra de mercancía; `ContarConPuntosPorModoAsync` no la cuenta, así que no avanza
  "Segunda mano"). La reputación y el contador de compras suben igual.
- **Front:** la página de Eco-Puntos, el detalle de una venta de mercancía, "Cómo calculamos" en `/impacto` y el asistente lo
  explican.
- Pruebas: `MercanciaNuevaTests` (1 punto en la venta de mercancía, 5 en una usada, lo nuevo sin usar sí suma, logros),
  `ImpactoAmbientalTests`, y las que cambian un factor ahora usan 2.2.0.

## Hecho el 2026-11-14 — higiene solo nueva (PR 3 de 4)
Decisión del dueño: ropa interior, medias y trajes de baño solo se publican como «Nuevo» (D-020).
- **Regla** (`Publicacion.Aplicar`, al crear y al editar): si el título nombra uno de esos artículos (`ArticulosDeHigiene`, por palabra
  o frase completa, sin tildes) y el estado no es Nuevo → 400 con el motivo. En la descripción no bloquea: `EvaluadorRiesgo` suma la
  señal «Artículo de higiene que debe ser nuevo» y la publicación espera a un moderador.
- **Lo ya publicado:** la migración `HigieneSoloNueva` manda a revisión (no borra) las disponibles que no son nuevas y cuyo título
  coincide, y avisa a cada dueño en la bandeja (`PublicacionEnRevision`).
- **Front:** Publicar avisa en el paso del estado y no deja avanzar (`shared/higiene.ts`, copia de la lista del servidor).
- La regla ya está en "Publicaciones prohibidas" de los términos (PR 4).
- Pruebas: `HigieneSoloNuevaTests` (términos, crear, editar, descripción, señal de moderación), la migración en `PostgreSqlTests` y
  `higiene.spec.ts` / `publicar.spec.ts`.

## Hecho el 2026-11-14 — trueke con dinero para completar y textos legales (PR 4 de 4)
Decisión del dueño (D-021): una propuesta de trueke puede llevar objetos + un monto en pesos; se paga entre las partes.
- **Datos:** `Solicitud.ComplementoCop` (decimal?) y `ComplementoLoPagaSolicitante` (bool?: true = lo paga quien solicita al dueño),
  migración `TruekeConComplemento` (dos columnas nulas en `Solicitudes`, sin RLS: no hay tabla nueva). `PonerPropuesta` exige modo
  Trueke, al menos 1 objeto, monto entero > 0 y hasta $1.000.000.000, y el sentido; sin monto no puede haber sentido. Al pasar a
  precio (o a una compra) el complemento se borra. Donación y compra sin trueke no lo admiten.
- **Servicio y API:** `CrearSolicitudRequest`/`ContraofertaRequest` con `ComplementoCop` y `ComplementoLoPagaSolicitante`; `SolicitudDto`
  los devuelve. Lo propone cualquiera de las dos partes, también al contraofertar (una misma propuesta = mismos objetos Y mismo dinero).
  Los avisos dicen "+ $50.000 de tu parte / de su parte". Cuenta como trueke: 10 Eco-Puntos, contador de truekes e impacto de los
  objetos, sin puntos extra. El dinero NO pasa por la plataforma ni por Wompi.
- **Front:** `shared/ui/complemento-dinero.ts` (monto + quién paga + aviso fijo «Se paga entre ustedes; Trueke no recibe ni guarda
  este dinero»), visible solo con objetos elegidos, en el diálogo de proponer (`detalle.ts`) y en el de contraoferta
  (`intercambios.ts`); la tarjeta de solicitud muestra el monto y quién le paga a quién.
- **Legal:** una sola versión nueva de los **términos** (`Legal:VersionTerminos` = 2026-11-14, con `FechaVigenciaTerminos` propia
  para no cambiar la fecha de la política de datos). Quien ya tenía cuenta debe aceptarlos de nuevo al fusionar. Se agregaron las
  secciones «Mercancía nueva» y «Trueke con dinero para completar el valor», la regla de higiene en "Publicaciones prohibidas" y
  una frase en "Pagos". El asistente de ayuda explica los tres temas.
- **Pendiente:** que un abogado revise los textos (también la venta de mercancía nueva por negocios).
- **Después (2026-11-15):** las búsquedas guardadas ya conservan el origen (`BusquedaGuardada.EsMercanciaNueva`, migración
  `BusquedaGuardadaOrigen`, columna nula = ambos) y la tarjeta del catálogo ya no repite «Producto nuevo» (queda la insignia sobre la foto).
- Pruebas: `TruekeConComplementoTests`, `LegalTests` (versión nueva), la migración en `PostgreSqlTests`, `complemento-dinero.spec.ts`
  y `tarjeta-solicitud.spec.ts`.

## Hecho el 2026-12-01 — publicaciones con existencias (PR 1 a 4)
Decisiones del dueño (D-022): lo puede usar toda mercancía nueva en venta; una venta puede ser de varias unidades; manda el precio
publicado por unidad y solo el vendedor lo cambia en una venta concreta, con la aceptación del comprador; la opción «Solo una» /
«Tengo varias» va destacada junto al precio y «Solo una» viene marcada; tope de 20 unidades sin identidad verificada ni plan Empresa.
- **Modelo (PR 1, #284):** `Publicacion.UnidadesDisponibles` (null = objeto único), `UnidadesApartadas`, `UnidadesVendidas` y el estado
  `Agotada`; `Solicitud.Cantidad` y `Transaccion.Cantidad`. Aceptar aparta unidades; confirmar las dos partes las pasa a vendidas;
  no concretar las devuelve; con una sola confirmación se descartan sin contarse. `PUT /publicaciones/{id}/existencias` activa,
  repone y cambia el precio por unidad. Migración `PublicacionesConExistencias`.
- **Pantallas (PR 2, #286):** bloque «¿Cuántas unidades vas a vender?» al publicar (`unidades` también en `CrearPublicacionRequest`),
  precio por unidad, «Quedan N» y «N unidades vendidas», cantidad y total al solicitar, «Aceptar por $X» / «Cambiar precio para esta
  venta», «Unidades y precio» (`ExistenciasModal`) y las ayudas de `shared/existencias.ts`.
- **Ajuste de la venta aceptada (PR 3, #287):** `POST /solicitudes/{id}/ajuste`, `/ajuste/responder` y `/ajuste/retirar`; columnas
  `AjusteCantidad`, `AjustePrecioCop`, `AjustePropuestoPorDuenio` y `Ajustes` (migración `AjusteDeVentaAceptada`); avisos
  `SolicitudAjuste` y `SolicitudAjusteRespondido`.
- **Textos (PR 4):** términos versión 2026-12-01, asistente y Centro de ayuda («¿Puedo vender varias unidades del mismo producto?»).
- Pruebas: `ExistenciasTests` (unidades, precio, tope, ajuste), `existencias.spec.ts`, `existencias-modal.spec.ts`, `terminos.spec.ts`
  y `frontend/e2e/existencias.spec.ts` (dos personas: publicar con varias unidades, comprar, aceptar, ajustar, entregar, contador).
- **Verificación sin cobro (2026-12-02):** con `VentasHabilitadas=false` verificar la cuenta cuesta 0 (ni pesos ni Eco-Puntos): se sube el
  documento, queda «Pendiente» y el equipo lo aprueba o rechaza desde administración (referencia `GRATIS-…`). Con los cobros activos
  vuelve a costar $20.000 (o 200 puntos). Así un vendedor puede superar el tope de 20 unidades sin cobros.
- **Pendiente del dueño:** que el abogado revise el tope de 20 unidades y los términos de 2026-12-01.

## Hecho el 2026-12-02 — correos «te extrañamos» para quien dejó de entrar
Decisiones del dueño: secuencia corta y con tope (no un aviso semanal eterno) que arranca a los 7 días; solo cuentas con el correo
verificado; baja de un clic; 10 Eco-Puntos de regreso en el correo de los 60 días.
- **Secuencia** (`PoliticaReactivacion`): correos a los 7, 30, 60 y 90 días sin entrar, con al menos 6 días entre uno y otro. Cada uno
  es distinto y trae datos reales (lo nuevo en su localidad y coincidencias con «Lo que busco», el impacto de la comunidad, sus
  Eco-Puntos). Después del cuarto no se escribe más hasta que la persona vuelva; al volver la cuenta se reinicia.
- **Bono de regreso:** 10 Eco-Puntos (`PoliticaEcoPuntos.PuntosBonoRegreso`, concepto `BonoRegreso`, no sube de nivel), una sola vez
  por cuenta y solo a quien recibió el correo de los 60 días (el único que lo promete) y vuelve a iniciar sesión.
- **Datos:** `Usuario.UltimaActividadUtc` (login, Google y refresco de sesión, como mucho cada 6 h), `ReactivacionEnviados`,
  `ReactivacionEnviadoUtc`, `AvisosReactivacion` (por defecto sí) y `BonoRegresoOtorgado`. Migración `ReactivacionDeInactivos`: rellena
  el último ingreso con la sesión más reciente que quede y, si no hay, con la fecha de la migración (nadie recibe un «hace 100 días»
  que no se pueda comprobar). También en `docs/migraciones/script-idempotente.sql`.
- **Envío:** `ReactivacionService` lo llama el mantenimiento horario; marca antes de enviar (nunca se repite) y envía como mucho
  `Reactivacion__MaximoPorEjecucion` (10) por hora para cuidar el límite diario de Brevo.
- **Baja de un clic:** `POST /auth/baja-recordatorios?u=&t=` (anónimo, autorizado por el dueño el 2026-12-02; la firma HMAC del enlace
  es la prueba, derivada de `Jwt:Key`, sin tabla y sin caducidad). Lo usan la página `/baja-correos` (pide un clic de confirmación para
  que un previsualizador de enlaces no apague los avisos) y las cabeceras `List-Unsubscribe` / `List-Unsubscribe-Post` (si `Urls:Api`
  es https). También se apaga y se enciende en Cuenta → Avisos («Recordatorios si dejas de entrar»).
- **Apagado por defecto en producción:** se enciende con `Reactivacion__Habilitada=true`. Con `Reactivacion__SoloConNovedades=true`
  (por defecto) solo llega a quien dio su consentimiento expreso en «Novedades y consejos» (Ley 1581). Ponerlo en `false` amplía el envío a
  todas las cuentas verificadas: hacerlo solo cuando la política de datos ya informe este uso y las cuentas actuales hayan sido avisadas.
- **Pendiente del dueño:** que el abogado revise cómo cubrir legalmente a las cuentas actuales (texto de la política de datos y aviso
  previo con plazo para oponerse) antes de poner `SoloConNovedades=false`.
- Pruebas: `ReactivacionTests` (secuencia, tope, bono, consentimiento, baja), `ReactivacionUnitariasTests`, la consulta y las
  migraciones en `PostgreSqlTests`.

## Hecho el 2026-12-02 — aviso «¿Quieres recibir novedades?» dentro de la app
Para que más gente dé su consentimiento (Ley 1581) sin forzarlo: una franja bajo el encabezado, para cuentas viejas y nuevas.
- **Cuándo sale:** a quien tiene el correo verificado, la mayoría de edad y lo legal al día, no tiene `AceptaNovedades` y no ha
  respondido (`Usuario.NovedadesPendiente`, que viaja en `UsuarioDto.novedadesPendiente`). Es una pregunta libre: nada depende de
  la respuesta. El texto menciona los recordatorios por inactividad, porque el consentimiento debe cubrir ese uso.
- **Respuestas:** «Sí, quiero recibirlas» (guarda `AceptaNovedades` y `AceptaNovedadesUtc`, la prueba con su fecha), «No, gracias»
  (no se vuelve a preguntar) y «Más tarde» (se aplaza 7 días en ese dispositivo, sin tocar la cuenta). Elegir la opción en
  Cuenta → Avisos también cuenta como respuesta. `POST /usuarios/yo/novedades`.
- **Datos:** columnas `AceptaNovedadesUtc` y `NovedadesRespondidaUtc` (migración `AvisoDeNovedades`). Quien ya había aceptado antes
  queda con `AceptaNovedades` verdadero y sin fecha de prueba (no se inventa una).
- **Límite:** solo la ve quien entra; quien ya dejó de usar la plataforma no la verá, así que no cubre a los inactivos.
- Pruebas: `AvisoNovedadesTests` y `pedir-novedades.spec.ts`; la franja se carga con `@defer` para no engordar el paquete inicial.

## Revisión de un plan externo de producto (2026-10-29)
Se revisó un paquete de documentos con bloques de producto (impacto, fundaciones, empresas, monetización, retención) y roles.
- **Adoptado como documentación:** `docs/METODOLOGIA-IMPACTO.md` (versión 1.0.0, la vigente, y lo previsto para la 2.0.0),
  `docs/GLOSARIO.md`, `docs/DECISIONES.md` y `docs/ACCESIBILIDAD.md`.
- **No adoptado:** el esquema SQL a mano con tablas `entregas`, `impacto` y políticas RLS desde el cliente. El proyecto usa una
  API .NET con migraciones EF Core, y la doble confirmación ya vive en `Solicitud`. Tampoco el cambio de stack ni las
  variables de Supabase para el front.
- **Lo que sí aporta se construye por bloques** (ver "Plan de producto" abajo).

## Pendiente
**Plan de producto (2026-10-29), un PR por paso y en este orden:**
1. ~~**Foto de perfil real**~~: hecho (ver arriba). Queda que el abogado diga si la política debe mencionar la revisión
   automática de la foto (detección local, sin reconocimiento ni biometría) y, si es así, subir su versión.
2. ~~**Moderación por riesgo**~~: hecho (ver arriba). Los términos ya dicen qué está prohibido; queda que el abogado diga
   si deben mencionar la revisión previa de algunas publicaciones y, si es así, subir su versión.
3. ~~**Impacto 2.0 (Bloque 1)**~~: hecho (ver arriba), salvo la foto de evidencia, que pasa al paso 6. Queda que el
   abogado y un tercero (universidad o verificadora) revisen la metodología antes de usarla en informes para empresas.
   Lo que estaba previsto: **Impacto 2.0 (Bloque 1):** peso y material en la publicación, factores en la base de datos, registro de impacto
   inmutable por intercambio, revisar que el cierre automático con una sola confirmación no sume, foto de evidencia opcional y
   `/impacto` con filtros por localidad, periodo y modo.
4. ~~**Fundaciones 2.0 (Bloque 2)**~~: hecho (ver arriba). Queda que el contador o el abogado validen el texto de la marca
   del Régimen Tributario Especial. Lo previsto: marca de Régimen Tributario Especial, página "Lo que piden las fundaciones", sugerir
   fundaciones al publicar una donación y progreso de cada necesidad.
5. ~~**Plan Negocio (Bloque 4)**~~: hecho (ver arriba). Queda cambiar "plan Empresa" por "plan Negocio" en los términos en la
   próxima versión legal (el precio de destacar ya se decidió el 2026-10-30: $5.000). Lo previsto: el plan Empresa pasa a llamarse Negocio, con vitrina pública, directorio, sello de negocio
   verificado, panel de estadísticas de la cuenta y medios de pago visibles. Precio de destacar por decidir.
6. ~~**Empresas (Bloque 3)**~~: hecho (ver arriba). Queda que el abogado revise los textos legales de la versión
   `2026-10-30` y, como en el paso 3, que un tercero revise la metodología antes de vender informes. Lo previsto: organización
   con NIT y varios miembros, campañas, informe de impacto en PDF y exportación CSV.
7. ~~**Retención (Bloque 5)**~~: hecho (ver arriba). Queda que el abogado revise los textos legales de la versión `2026-10-31`
   (publicaciones inactivas y resumen semanal). Lo previsto: "¿Sigue disponible?" para publicaciones inactivas, resumen semanal
   opcional por correo, logros nuevos y meta comunitaria en `/impacto`.

Los pasos 3 a 7 cambian textos legales: cada uno sube la versión y queda para revisión del abogado.

**De la auditoría del 2026-10-18 (ver `docs/AUDITORIA_2026-10-18.md`):**
- **Registro de oferentes:** que el abogado revise el texto de la política y los términos (versión `2026-10-19`), si el
  registro debe conservarse un tiempo tras eliminar la cuenta, y si las ventas publicadas antes del registro deben pedirlo
  (hoy se pide al crear o editar una venta).

**Fundaciones verificadas:**
- **Abogado:** revisar los textos nuevos de la política y los términos (versión `2026-10-24`) y si el certificado o la
  decisión deben conservarse más tiempo.
- **Ideas para después:** moderar por denuncia el texto de las necesidades (hoy solo se puede retirar la insignia).

**Despliegue y operación:**
- **Responsable en Render (del dueño):** `Legal__ResponsableNombre` todavía dice "Equipo de Trueke Bogota Solidario". Como
  opera una persona natural, debe ir su nombre, y en `Legal__ResponsableDocumento` su cédula. El dueño decidió dejarlo así por
  ahora (2026-10-24); cambiarlo al crecer, ante una queja ante la SIC o al crear la SAS.
- **Cuando exista la SAS** (Cámara de Comercio y RUT): cambiar las variables `Legal__*` a la razón social, el NIT y la dirección
  de la sociedad; subir la versión de la política y los términos si el abogado lo indica; y replantear la Fase 4 (aportes),
  que hoy supone que el dinero lo recibe una persona natural.
- **Brevo con un Gmail como remitente:** algunos correos pueden caer en spam. Con dominio propio, autenticarlo en Brevo (DKIM y DMARC) y usar `no-responder@tudominio`.
- **API despierta y Supabase activo:** monitor de cron-job.org a `/health/ready`; el 2026-10-30 se pidió pasarlo de 10 a 5 min
  y revisar que no se haya desactivado solo (un usuario nuevo esperó cerca de 1 minuto). El 2026-11-01 la API respondió
  despierta (0,3 s); queda revisar de vez en cuando que cron-job.org no lo haya desactivado tras varios fallos.
  El workflow de GitHub queda de respaldo: en la práctica corre cada 3 a 5 horas (`docs/DESPLIEGUE.md` §7.2).
- **Aportes (decidido el 2026-11-01):** Wompi solo para tarjetas (`Donaciones__Url`, cobra 2,65 % + $700 + IVA); lo demás
  (Nequi, Daviplata, cualquier banco) por llave Bre-B, sin comisión (`Donaciones__LlaveBreB`). /apoya muestra la llave
  para copiar con los pasos, y la tarjeta como segunda opción. Pendiente del dueño: crear la llave (mejor la alfanumérica,
  @…, para no publicar el celular ni la cédula) y ponerla en Render.
- **Dominio propio:**
  - resuelve la cookie de sesión entre sitios distintos (Safari/iPhone);
  - permite cambiar la cookie a `SameSite=Strict`;
  - al tenerlo, agregarlo en los hostnames del widget de Turnstile (además de Google y Wompi).
- **Servidor:**
  - hoy la plataforma corre en la fase gratis (front en GitHub Pages, API en Render Free, que se duerme a los 15 minutos);
  - se evalúa un VPS o un plan pago para el tráfico real, y sacar el front de GitHub Pages;
  - guía en `docs/DESPLIEGUE.md`.
- **Wompi en producción:**
  - cambiar `BaseUrl` en `render.yaml` y poner las llaves de producción;
  - **antes**, borrar los datos de prueba, como promete la interfaz.
- **Después de cada despliegue:** verificar en producción la subida de fotos, por el `ngsw-bypass`.

**Con terceros:**
- **Contador / abogado:**
  - confirmar el régimen de IVA (`Facturacion:ResponsableIva`);
  - el tratamiento tributario de las recargas de Eco-Puntos;
  - la resolución de facturación de la DIAN;
  - el texto final de los términos, la política de datos y la declaración de accesibilidad (versión 2026-10-18), y si la
    política debe nombrar las fotos del chat (privadas, sin metadatos) como dato tratado;
  - si el responsable debe inscribir las bases de datos en el RNBD (hoy no, por ser persona natural);
  - si nombrar a Groq (asistente), a Sentry (monitoreo de errores) y a Cloudflare (captcha Turnstile, desde el 2026-11-01)
    como encargados exige subir la versión de la política (hoy no se subió);
  - los términos versión 2026-12-01 (varias unidades de un producto, ajuste de una venta aceptada, contador informativo) y si el
    tope de 20 unidades sin identidad verificada es razonable frente al art. 53 de la Ley 1480.
- **Cuando haya contratos:** cobro recurrente con fuentes de pago de Wompi y factura electrónica automática con un proveedor.

**Producto (por decidir):**
- Revisión de la monetización: planes, precios y beneficios.
