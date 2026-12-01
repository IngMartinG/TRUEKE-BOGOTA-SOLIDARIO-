import { expect, test, type APIRequestContext, type Browser, type Page } from '@playwright/test';
import { randomBytes } from 'node:crypto';
import { cuentaLista, fotoPng, ingresar, subirFoto, type Cuenta } from './utilidades';

/** Cada persona en su propio navegador (cookies y sesión separadas), con el mismo dispositivo del proyecto. */
async function persona(browser: Browser, nombre: string, opciones: Parameters<Browser['newContext']>[0]): Promise<{ page: Page; cuenta: Cuenta }> {
  const contexto = await browser.newContext(opciones);
  const page = await contexto.newPage();
  const cuenta = await cuentaLista(page, nombre);
  await ingresar(page, cuenta);
  return { page, cuenta };
}

/** El registro de vendedor que la ley pide antes de publicar una venta (lo hace la API, como lo haría el formulario). */
async function registrarVendedor(api: APIRequestContext, cuenta: Cuenta): Promise<void> {
  const r = await api.put('/api/v1/usuarios/yo/oferente', {
    headers: { Authorization: `Bearer ${cuenta.token}` },
    data: { tipoDocumento: 'CC', documento: '1012345678', nombre: `${cuenta.nombre} Pruebas`, direccion: 'Calle 45 # 12-30', municipioCodigo: '11001', telefono: '3001234567' },
  });
  expect(r.ok(), await r.text()).toBe(true);
}

/** Venta de mercancía nueva con unidades, creada por la API (para las pruebas que empiezan con algo ya publicado). */
async function publicarConUnidades(api: APIRequestContext, cuenta: Cuenta, titulo: string, unidades: number): Promise<string> {
  const foto = await subirFoto(api, cuenta.token, fotoPng());
  const r = await api.post('/api/v1/publicaciones', {
    headers: { Authorization: `Bearer ${cuenta.token}` },
    data: {
      titulo, descripcion: 'Camisetas de algodón, talla M, publicadas por las pruebas.', categoriaId: 1, modo: 'Compra', condicion: 'Nuevo',
      esMercanciaNueva: true, unidades, municipioCodigo: '11001', localidad: 'Chapinero', precioReferenciaCop: 10_000, imagenes: [foto],
    },
  });
  expect(r.status(), await r.text()).toBe(201);
  return ((await r.json()) as { id: string }).id;
}

/** Elige una opción tocando su tarjeta visible: los radios son sr-only y en celular un clic forzado sobre el input puede fallar. */
async function elegir(page: Page, nombre: string | RegExp): Promise<void> {
  const radio = page.getByRole('radio', { name: nombre });
  await page.locator('label', { has: radio }).click();
  await expect(radio).toBeChecked();
}

test('vender varias unidades: se publica con la opción visible, se compran 5, se aparta, se entrega y el contador sube', async ({ browser, contextOptions, viewport, userAgent, isMobile, hasTouch }) => {
  const dispositivo = { ...contextOptions, viewport, userAgent, isMobile, hasTouch };
  const titulo = `Camisetas E2E ${randomBytes(3).toString('hex')}`;
  const ana = await persona(browser, 'Ana', dispositivo);   // vende
  const beto = await persona(browser, 'Beto', dispositivo); // compra
  await registrarVendedor(ana.page.request, ana.cuenta);

  await test.step('Ana publica mercancía nueva y elige «Tengo varias»', async () => {
    await ana.page.goto('/publicar');
    await elegir(ana.page, /^Compra y venta\b/);
    await ana.page.getByRole('button', { name: 'Continuar' }).click();

    await ana.page.getByLabel('Título').fill(titulo);
    await elegir(ana.page, 'Ropa y calzado');
    await elegir(ana.page, /^Nuevo\b/);
    // Sin elegir el origen no aparece la pregunta de unidades: es una venta de mercancía.
    await expect(ana.page.getByText('¿Cuántas unidades vas a vender?')).toHaveCount(0);
    await elegir(ana.page, /Mercancía nueva para vender/);

    // El bloque es visible junto al precio y «Solo una» viene marcada.
    await expect(ana.page.getByText('¿Cuántas unidades vas a vender?')).toBeVisible();
    await expect(ana.page.getByRole('radio', { name: /Solo una/ })).toBeChecked();
    await expect(ana.page.getByLabel('Precio de venta')).toBeVisible();

    await elegir(ana.page, /Tengo varias/);
    await ana.page.getByLabel('¿Cuántas unidades tienes?').fill('20');
    await expect(ana.page.getByLabel('Precio por unidad')).toBeVisible();
    await ana.page.getByLabel('Precio por unidad').fill('10000');
    await ana.page.getByLabel('Descripción').fill('Camisetas de algodón, talla M, varios colores.');
    await ana.page.getByRole('button', { name: 'Continuar' }).click();

    await ana.page.locator('input[type=file]:not([capture])').setInputFiles({ name: 'camisetas.png', mimeType: 'image/png', buffer: fotoPng(800, 600) });
    await expect(ana.page.getByText('Portada', { exact: true })).toBeVisible();
    await ana.page.getByRole('button', { name: 'Continuar' }).click();

    await ana.page.getByLabel('Localidad').selectOption('Chapinero');
    await ana.page.getByRole('button', { name: 'Continuar' }).click();

    // La revisión repite lo elegido.
    await expect(ana.page.locator('[data-resumen-unidades]')).toContainText('20 unidades');
    await ana.page.getByRole('button', { name: 'Publicar ahora' }).click();
    await expect(ana.page).toHaveURL(/\/publicacion\/[0-9a-f-]{36}/);
    await expect(ana.page.getByRole('heading', { name: titulo })).toBeVisible();
    await expect(ana.page.locator('[data-existencias]')).toContainText('Quedan 20 unidades');
  });
  const url = ana.page.url();

  await test.step('quien compra ve el precio por unidad y las unidades que quedan', async () => {
    await beto.page.goto(url);
    await expect(beto.page.getByText('por unidad', { exact: true })).toBeVisible();
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 20 unidades');
    await expect(beto.page.locator('[data-vendidas]')).toHaveCount(0); // el contador aparece desde la primera venta
  });

  await test.step('Beto pide 5 unidades y ve el total, sin proponer precio', async () => {
    await beto.page.getByRole('button', { name: 'Quiero comprarlo' }).click();
    const dialogo = beto.page.getByRole('dialog');
    await expect(dialogo.getByLabel('¿Propones otro precio?')).toHaveCount(0);
    await dialogo.getByLabel('¿Cuántas unidades quieres?').fill('5');
    await expect(dialogo.locator('[data-total]')).toContainText(/5 × \$\s?10\.000 = \$\s?50\.000/);
    await dialogo.getByLabel('Tu mensaje').fill('Quiero cinco camisetas, ¿las recojo esta semana?');
    await dialogo.getByRole('button', { name: 'Enviar solicitud' }).click();
    await expect(beto.page).toHaveURL(/\/intercambios/);
    await expect(beto.page.locator('app-tarjeta-solicitud', { hasText: titulo }).locator('[data-venta-unidades]')).toContainText(/5 unidades × \$\s?10\.000 = \$\s?50\.000/);
  });

  await test.step('Ana acepta por el total y la publicación sigue a la venta con 15 unidades', async () => {
    await ana.page.goto('/intercambios');
    const tarjeta = ana.page.locator('app-tarjeta-solicitud', { hasText: titulo });
    // Con varias unidades ve los dos caminos con el mismo peso: aceptar o cambiar el precio de esta venta.
    await expect(tarjeta.getByRole('button', { name: 'Cambiar precio para esta venta' })).toBeVisible();
    await expect(tarjeta.locator('[data-ayuda-rebaja]')).toBeVisible();
    await tarjeta.getByRole('button', { name: /^Aceptar por \$\s?50\.000$/ }).click();
    await ana.page.getByRole('dialog').getByRole('button', { name: /^Aceptar por \$\s?50\.000$/ }).click();
    await expect(tarjeta.getByRole('link', { name: 'Abrir chat' })).toBeVisible();

    await beto.page.goto(url);
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 15 unidades');
    // La publicación sigue disponible (no se reservó completa) y Ana ve cuántas unidades tiene apartadas.
    const publicada = await beto.page.request.get(`/api/v1/publicaciones/${url.split('/').pop()}`);
    expect(((await publicada.json()) as { estado: string }).estado).toBe('Disponible');
    await ana.page.goto(url);
    await expect(ana.page.locator('[data-panel-unidades]')).toContainText('15 disponibles · 5 apartadas · 0 vendidas');
  });

  await test.step('las dos partes confirman la entrega y el contador público sube a 5', async () => {
    await ana.page.goto('/intercambios');
    await ana.page.locator('app-tarjeta-solicitud', { hasText: titulo }).getByRole('button', { name: 'Confirmar entrega' }).click();
    await expect(ana.page.getByRole('dialog')).toContainText('las 5 unidades');
    await ana.page.getByRole('dialog').getByRole('button', { name: 'Sí, confirmar entrega' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Entrega confirmada' })).toBeVisible();

    await beto.page.goto('/intercambios?tab=enviadas');
    await beto.page.locator('app-tarjeta-solicitud', { hasText: titulo }).getByRole('button', { name: 'Confirmar entrega' }).click();
    await beto.page.getByRole('dialog').getByRole('button', { name: 'Sí, confirmar entrega' }).click();
    await expect(beto.page.locator('app-tarjeta-solicitud', { hasText: titulo }).getByRole('button', { name: 'Calificar' })).toBeVisible();

    await beto.page.goto(url);
    await expect(beto.page.locator('[data-vendidas]')).toContainText('5 unidades vendidas');
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 15 unidades');
  });

  await test.step('Ana ve sus unidades y puede reponerlas desde «Unidades y precio»', async () => {
    await ana.page.goto('/mis-publicaciones');
    const fila = ana.page.locator('li', { hasText: titulo });
    await expect(fila.locator('[data-existencias]')).toContainText(/15 disponibles/);
    await expect(fila.locator('[data-existencias]')).toContainText(/5 vendidas/);
    await fila.getByRole('button', { name: 'Unidades y precio' }).click();
    const dialogo = ana.page.getByRole('dialog');
    // Sin identidad verificada el tope es de 20 unidades en venta: 21 se rechaza y el diálogo explica por qué.
    await dialogo.getByLabel('Unidades disponibles ahora').fill('21');
    await dialogo.getByRole('button', { name: 'Guardar cambios' }).click();
    await expect(dialogo.getByRole('alert')).toContainText('más de 20 unidades');
    await dialogo.getByLabel('Unidades disponibles ahora').fill('18');
    await dialogo.getByRole('button', { name: 'Guardar cambios' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Cambios guardados' })).toBeVisible();
    await expect(fila.locator('[data-existencias]')).toContainText(/18 disponibles/);
  });
});

test('rebaja por cantidad: el vendedor cambia el precio de esta venta, el comprador lo acepta y el de la publicación no cambia', async ({ browser, contextOptions, viewport, userAgent, isMobile, hasTouch }) => {
  const dispositivo = { ...contextOptions, viewport, userAgent, isMobile, hasTouch };
  const titulo = `Gorras E2E ${randomBytes(3).toString('hex')}`;
  const ana = await persona(browser, 'Ana', dispositivo);
  const beto = await persona(browser, 'Beto', dispositivo);
  await registrarVendedor(ana.page.request, ana.cuenta);
  const id = await publicarConUnidades(ana.page.request, ana.cuenta, titulo, 20);

  await test.step('Beto pide 10 unidades', async () => {
    await beto.page.goto(`/publicacion/${id}`);
    await beto.page.getByRole('button', { name: 'Quiero comprarlo' }).click();
    const dialogo = beto.page.getByRole('dialog');
    await dialogo.getByLabel('¿Cuántas unidades quieres?').fill('10');
    await dialogo.getByLabel('Tu mensaje').fill('Compro diez, ¿me haces un mejor precio?');
    await dialogo.getByRole('button', { name: 'Enviar solicitud' }).click();
    await expect(beto.page).toHaveURL(/\/intercambios/);
  });

  await test.step('Ana cambia el precio de esta venta a $9.000 por unidad', async () => {
    await ana.page.goto('/intercambios');
    const tarjeta = ana.page.locator('app-tarjeta-solicitud', { hasText: titulo });
    await tarjeta.getByRole('button', { name: 'Cambiar precio para esta venta' }).click();
    const dialogo = ana.page.getByRole('dialog');
    await expect(dialogo).toContainText('Este cambio es solo para esta venta y el comprador debe aceptarlo');
    await dialogo.getByLabel('Precio por unidad para esta venta').fill('9000');
    await expect(dialogo.locator('[data-contraoferta-unidades]')).toContainText(/10 × \$\s?9\.000 = \$\s?90\.000/);
    await dialogo.getByRole('button', { name: 'Enviar cambio' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Cambio enviado' })).toBeVisible();
  });

  await test.step('Beto ve la rebaja, no puede cambiar el precio y la acepta', async () => {
    await beto.page.goto('/intercambios?tab=enviadas');
    const tarjeta = beto.page.locator('app-tarjeta-solicitud', { hasText: titulo });
    await expect(tarjeta.locator('[data-venta-unidades]')).toContainText(/10 unidades × \$\s?9\.000 = \$\s?90\.000/);
    await expect(tarjeta.locator('[data-venta-unidades]')).toContainText(/Hoy la publicación está en \$\s?10\.000 por unidad/);
    await tarjeta.getByRole('button', { name: 'Cambiar unidades' }).click();
    await expect(beto.page.getByRole('dialog').getByLabel('Precio por unidad para esta venta')).toHaveCount(0); // solo el vendedor lo cambia
    await beto.page.getByRole('dialog').getByRole('button', { name: 'Volver' }).click();
    await tarjeta.getByRole('button', { name: 'Aceptar contraoferta' }).click();
    await beto.page.getByRole('dialog').getByRole('button', { name: 'Aceptar contraoferta' }).click();
    await expect(tarjeta.getByRole('link', { name: 'Abrir chat' })).toBeVisible();
  });

  await test.step('el precio de la publicación sigue en $10.000 y quedan 10 unidades', async () => {
    await beto.page.goto(`/publicacion/${id}`);
    await expect(beto.page.getByText(/\$\s?10\.000/).first()).toBeVisible();
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 10 unidades');
  });
});

test('ajustar una venta aceptada: el comprador baja las unidades, el vendedor baja el precio y se vende solo lo acordado', async ({ browser, contextOptions, viewport, userAgent, isMobile, hasTouch }) => {
  const dispositivo = { ...contextOptions, viewport, userAgent, isMobile, hasTouch };
  const titulo = `Medias E2E ${randomBytes(3).toString('hex')}`;
  const ana = await persona(browser, 'Ana', dispositivo);
  const beto = await persona(browser, 'Beto', dispositivo);
  await registrarVendedor(ana.page.request, ana.cuenta);
  const id = await publicarConUnidades(ana.page.request, ana.cuenta, titulo, 20);
  const tarjetaDe = (p: Page) => p.locator('app-tarjeta-solicitud', { hasText: titulo });

  await test.step('Beto pide 5 y Ana acepta', async () => {
    await beto.page.goto(`/publicacion/${id}`);
    await beto.page.getByRole('button', { name: 'Quiero comprarlo' }).click();
    const dialogo = beto.page.getByRole('dialog');
    await dialogo.getByLabel('¿Cuántas unidades quieres?').fill('5');
    await dialogo.getByLabel('Tu mensaje').fill('Quiero cinco pares.');
    await dialogo.getByRole('button', { name: 'Enviar solicitud' }).click();
    await expect(beto.page).toHaveURL(/\/intercambios/);

    await ana.page.goto('/intercambios');
    await tarjetaDe(ana.page).getByRole('button', { name: /^Aceptar por \$\s?50\.000$/ }).click();
    await ana.page.getByRole('dialog').getByRole('button', { name: /^Aceptar por \$\s?50\.000$/ }).click();
    await expect(tarjetaDe(ana.page).getByRole('link', { name: 'Abrir chat' })).toBeVisible();
  });

  await test.step('al entregar solo 3, Beto propone ajustar las unidades y no puede cambiar el precio', async () => {
    await beto.page.goto('/intercambios?tab=enviadas');
    const tarjeta = tarjetaDe(beto.page);
    await expect(tarjeta.locator('[data-ayuda-ajuste]')).toBeVisible();
    await tarjeta.getByRole('button', { name: 'Ajustar la venta' }).click();
    const dialogo = beto.page.getByRole('dialog');
    await expect(dialogo.locator('#precio-ajuste')).toHaveCount(0);
    await expect(dialogo.locator('[data-precio-fijo]')).toContainText('Solo el vendedor cambia el precio por unidad');
    await dialogo.getByLabel('Unidades', { exact: true }).fill('3');
    await expect(dialogo.locator('[data-total-ajuste]')).toContainText(/3 × \$\s?10\.000 = \$\s?30\.000/);
    await dialogo.getByRole('button', { name: 'Enviar ajuste' }).click();
    await expect(beto.page.getByRole('status').filter({ hasText: 'Ajuste enviado' })).toBeVisible();

    // Mientras espera, la venta sigue como estaba y no se puede confirmar la entrega.
    await expect(tarjeta.locator('[data-ajuste]')).toContainText('Propusiste ajustar la venta');
    await expect(tarjeta.getByRole('button', { name: 'Retirar mi ajuste' })).toBeVisible();
    await expect(tarjeta.getByRole('button', { name: 'Confirmar entrega' })).toHaveCount(0);
    await expect(tarjeta.locator('[data-venta-unidades]')).toContainText(/5 unidades × \$\s?10\.000 = \$\s?50\.000/);
  });

  await test.step('Ana lo acepta: la venta queda en 3 unidades y las 2 sobrantes vuelven a estar libres', async () => {
    await ana.page.goto('/intercambios');
    const tarjeta = tarjetaDe(ana.page);
    await expect(tarjeta.locator('[data-ajuste]')).toContainText('propone ajustar la venta');
    await expect(tarjeta.getByRole('button', { name: 'Confirmar entrega' })).toHaveCount(0);
    await tarjeta.getByRole('button', { name: 'Aceptar ajuste' }).click();
    await ana.page.getByRole('dialog').getByRole('button', { name: 'Aceptar ajuste' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Ajuste aceptado' })).toBeVisible();
    await expect(tarjeta.locator('[data-venta-unidades]')).toContainText(/3 unidades × \$\s?10\.000 = \$\s?30\.000/);

    await beto.page.goto(`/publicacion/${id}`);
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 17 unidades');
  });

  await test.step('Ana baja el precio a $9.000 por unidad y Beto lo acepta', async () => {
    const tarjeta = tarjetaDe(ana.page);
    await tarjeta.getByRole('button', { name: 'Ajustar la venta' }).click();
    const dialogo = ana.page.getByRole('dialog');
    await dialogo.getByLabel('Precio por unidad').fill('9000');
    await expect(dialogo.locator('[data-total-ajuste]')).toContainText(/3 × \$\s?9\.000 = \$\s?27\.000/);
    await dialogo.getByRole('button', { name: 'Enviar ajuste' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Ajuste enviado' })).toBeVisible();

    await beto.page.goto('/intercambios?tab=enviadas');
    const suya = tarjetaDe(beto.page);
    await expect(suya.locator('[data-ajuste]')).toContainText(/3 unidades × \$\s?9\.000 = \$\s?27\.000/);
    await suya.getByRole('button', { name: 'Aceptar ajuste' }).click();
    await beto.page.getByRole('dialog').getByRole('button', { name: 'Aceptar ajuste' }).click();
    await expect(suya.locator('[data-venta-unidades]')).toContainText(/3 unidades × \$\s?9\.000 = \$\s?27\.000/);
  });

  await test.step('las dos partes confirman de nuevo y el contador suma solo las 3 acordadas', async () => {
    await ana.page.goto('/intercambios');
    await tarjetaDe(ana.page).getByRole('button', { name: 'Confirmar entrega' }).click();
    await expect(ana.page.getByRole('dialog')).toContainText('las 3 unidades');
    await ana.page.getByRole('dialog').getByRole('button', { name: 'Sí, confirmar entrega' }).click();
    await expect(ana.page.getByRole('status').filter({ hasText: 'Entrega confirmada' })).toBeVisible();

    await beto.page.goto('/intercambios?tab=enviadas');
    await tarjetaDe(beto.page).getByRole('button', { name: 'Confirmar entrega' }).click();
    await beto.page.getByRole('dialog').getByRole('button', { name: 'Sí, confirmar entrega' }).click();
    await expect(tarjetaDe(beto.page).getByRole('button', { name: 'Calificar' })).toBeVisible();

    await beto.page.goto(`/publicacion/${id}`);
    await expect(beto.page.locator('[data-vendidas]')).toContainText('3 unidades vendidas');
    await expect(beto.page.locator('[data-existencias]')).toContainText('Quedan 17 unidades');
  });
});
