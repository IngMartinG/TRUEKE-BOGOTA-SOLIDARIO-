import { Routes } from '@angular/router';
import { exigirCorreoVerificado, exigirCuentaCompleta, exigirFotoReal, exigirMayoriaEdad, exigirModerador, exigirSesion, soloInvitado } from './core/guardas';

const paginas: Routes = [
  { path: '', title: '', loadComponent: () => import('./features/inicio/inicio') },
  { path: 'explorar', title: 'Explorar', loadComponent: () => import('./features/catalogo/catalogo') },
  { path: 'como-funciona', title: 'Cómo funciona', loadComponent: () => import('./features/info/como-funciona') },
  { path: 'impacto', title: 'Impacto de la comunidad', loadComponent: () => import('./features/info/impacto') },
  { path: 'fundaciones', title: 'Fundaciones', loadComponent: () => import('./features/fundaciones/fundaciones') },
  { path: 'negocios', title: 'Negocios', loadComponent: () => import('./features/negocios/negocios') },
  { path: 'negocios/:id', title: 'Negocio', loadComponent: () => import('./features/negocios/vitrina') },
  { path: 'fundaciones/necesidades', title: 'Lo que piden las fundaciones', loadComponent: () => import('./features/fundaciones/necesidades') },
  { path: 'fundaciones/:id', title: 'Fundación', loadComponent: () => import('./features/fundaciones/fundacion') },
  { path: 'apoya', title: 'Apoya el proyecto', loadComponent: () => import('./features/info/apoya') },
  { path: 'apoya/gracias', title: 'Gracias por tu aporte', loadComponent: () => import('./features/info/apoya-gracias') },
  { path: 'ayuda', title: 'Centro de ayuda', loadComponent: () => import('./features/info/ayuda') },
  { path: 'pqrs', title: 'PQRS: peticiones, quejas y reclamos', loadComponent: () => import('./features/info/pqrs') },
  { path: 'publicacion/:id', title: 'Publicación', loadComponent: () => import('./features/publicacion/detalle') },
  {
    path: 'publicar',
    title: 'Publicar',
    canActivate: [exigirCuentaCompleta],
    loadComponent: () => import('./features/publicacion/publicar'),
  },
  {
    path: 'publicacion/:id/editar',
    title: 'Editar publicación',
    canActivate: [exigirCuentaCompleta],
    loadComponent: () => import('./features/publicacion/publicar'),
  },
  {
    path: 'mis-publicaciones',
    title: 'Mis publicaciones',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/publicacion/mis-publicaciones'),
  },
  {
    path: 'favoritos',
    title: 'Favoritos',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/catalogo/favoritos'),
  },
  {
    path: 'lo-que-busco',
    title: 'Lo que busco',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/catalogo/lo-que-busco'),
  },
  {
    path: 'intercambios',
    title: 'Mis intercambios',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/intercambios/intercambios'),
  },
  {
    path: 'mensajes',
    title: 'Mensajes',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/mensajes/mensajes'),
  },
  {
    path: 'mensajes/:id',
    title: 'Mensajes',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/mensajes/mensajes'),
  },
  {
    path: 'bienvenida',
    title: 'Bienvenida',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/inicio/bienvenida'),
  },
  {
    path: 'notificaciones',
    title: 'Notificaciones',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/notificaciones/notificaciones'),
  },
  { path: 'eco-puntos', title: 'Eco-Puntos', loadComponent: () => import('./features/eco-puntos/eco-puntos') },
  { path: 'planes', title: 'Planes', loadComponent: () => import('./features/eco-puntos/planes') },
  {
    path: 'pagos/:referencia',
    title: 'Estado del pago',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/eco-puntos/estado-pago'),
  },
  { path: 'usuarios/:id', title: 'Perfil', loadComponent: () => import('./features/perfil/perfil-publico') },
  {
    path: 'cuenta',
    canActivate: [exigirCorreoVerificado],
    loadComponent: () => import('./features/cuenta/cuenta'),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'perfil' },
      { path: 'perfil', title: 'Mi cuenta', loadComponent: () => import('./features/cuenta/perfil') },
      { path: 'estadisticas', title: 'Estadísticas de la cuenta', loadComponent: () => import('./features/cuenta/estadisticas') },
      { path: 'seguridad', title: 'Seguridad', loadComponent: () => import('./features/cuenta/seguridad') },
      { path: 'facturacion', title: 'Pagos y facturas', loadComponent: () => import('./features/cuenta/facturacion') },
      { path: 'vendedor', title: 'Registro de vendedor', loadComponent: () => import('./features/cuenta/vendedor') },
      { path: 'fundacion', title: 'Fundación', loadComponent: () => import('./features/cuenta/fundacion') },
      { path: 'empresa', title: 'Empresa', loadComponent: () => import('./features/cuenta/empresa') },
      { path: 'soporte', title: 'Soporte y PQR', loadComponent: () => import('./features/cuenta/soporte') },
      { path: 'reportes', title: 'Reportes sobre ti', loadComponent: () => import('./features/cuenta/reportes') },
      { path: 'avisos', title: 'Avisos y notificaciones', loadComponent: () => import('./features/cuenta/avisos') },
      { path: 'busquedas', title: 'Búsquedas guardadas', loadComponent: () => import('./features/cuenta/busquedas') },
      { path: 'privacidad', title: 'Privacidad y datos', loadComponent: () => import('./features/cuenta/privacidad') },
    ],
  },
  {
    path: 'admin',
    canActivate: [exigirModerador],
    loadChildren: () => import('./features/admin/admin.routes'),
  },

  // Autenticación
  { path: 'ingresar', title: 'Ingresar', canActivate: [soloInvitado], loadComponent: () => import('./features/auth/ingresar') },
  { path: 'registro', title: 'Crear cuenta', canActivate: [soloInvitado], loadComponent: () => import('./features/auth/registro') },
  { path: 'olvide-clave', title: 'Recuperar contraseña', loadComponent: () => import('./features/auth/olvide-clave') },
  { path: 'restablecer-clave', title: 'Nueva contraseña', loadComponent: () => import('./features/auth/restablecer-clave') },
  { path: 'verificar-correo', title: 'Verificar correo', loadComponent: () => import('./features/auth/verificar-correo') },
  { path: 'baja-correos', title: 'Dejar de recibir recordatorios', loadComponent: () => import('./features/auth/baja-correos') },
  {
    path: 'completar-perfil',
    title: 'Completa tu perfil',
    canActivate: [exigirSesion],
    loadComponent: () => import('./features/auth/completar-perfil'),
  },
  {
    path: 'verifica-tu-correo',
    title: 'Verifica tu correo',
    canActivate: [exigirSesion],
    loadComponent: () => import('./features/auth/verifica-tu-correo'),
  },

  // Legales
  { path: 'privacidad', title: 'Política de tratamiento de datos', loadComponent: () => import('./features/info/privacidad') },
  { path: 'terminos', title: 'Términos de uso', loadComponent: () => import('./features/info/terminos') },
  { path: 'accesibilidad', title: 'Declaración de accesibilidad', loadComponent: () => import('./features/info/accesibilidad') },

  { path: '**', title: 'Página no encontrada', loadComponent: () => import('./features/info/no-encontrada') },
];

/** Toda página pasa por la mayoría de edad: una cuenta sin fecha de nacimiento solo puede registrarla (y lo legal y su ayuda). */
export const routes: Routes = [{ path: '', canActivateChild: [exigirMayoriaEdad, exigirFotoReal], children: paginas }];
