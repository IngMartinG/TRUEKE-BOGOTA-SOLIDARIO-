import { expect, test } from '@playwright/test';
import { randomBytes } from 'node:crypto';
import { CLAVE, correoUnico, enlaceDe, esperarCorreo, fotoPng, fotoRostro } from './utilidades';

test('cuenta nueva: registro, correo de verificación, foto obligatoria y primera publicación con foto', async ({ page }) => {
  const correo = correoUnico('carla');
  const titulo = `Mesa auxiliar E2E ${randomBytes(3).toString('hex')}`;

  await test.step('se registra', async () => {
    await page.goto('/registro');
    await page.getByLabel('Nombre completo').fill('Carla Pruebas Gómez');
    await page.getByLabel('Localidad donde vives').selectOption('Chapinero');
    await page.getByLabel('Correo electrónico').fill(correo);
    await page.getByLabel('Fecha de nacimiento').fill('1990-05-20');
    await page.getByLabel('Contraseña', { exact: true }).fill(CLAVE);
    await page.getByRole('checkbox', { name: /Autorizo el tratamiento/ }).check();
    await page.getByRole('checkbox', { name: /Acepto los términos/ }).check();
    await page.getByRole('button', { name: 'Crear mi cuenta' }).click();
    await expect(page.getByRole('heading', { name: 'Confirma tu correo' })).toBeVisible();
  });

  await test.step('confirma el correo con el enlace que le llegó (SMTP real con TLS)', async () => {
    const texto = await esperarCorreo(page.request, correo, /confirma|verifica/i);
    await page.goto(enlaceDe(texto, 'verificar-correo'));
    await expect(page.getByRole('heading', { name: '¡Correo confirmado!' })).toBeVisible();
  });

  await test.step('sin foto de perfil, publicar la lleva a subirla', async () => {
    await page.goto('/publicar');
    // Llega a subir la foto con ?volver=, y al subirla regresa sola a publicar
    await expect(page).toHaveURL(/\/cuenta\/perfil\?volver=%2Fpublicar#foto/);
    await expect(page.getByRole('button', { name: 'Subir foto' })).toBeVisible(); // la pantalla terminó de cargar
    // Una imagen sin cara se rechaza al subirla
    await page.locator('input[type=file]:not([capture])').first().setInputFiles({ name: 'paisaje.png', mimeType: 'image/png', buffer: fotoPng(500, 500, [200, 120, 60]) });
    await expect(page.getByText(/No encontramos un rostro/)).toBeVisible();
    await expect(page).toHaveURL(/\/cuenta\/perfil/);
    await page.locator('input[type=file]:not([capture])').first().setInputFiles({ name: 'yo.jpg', mimeType: 'image/jpeg', buffer: fotoRostro() });
    await expect(page.getByText('¡Foto lista!')).toBeVisible();
    await expect(page).toHaveURL(/\/publicar$/);
  });

  await test.step('publica con foto en 5 pasos', async () => {
    await page.goto('/publicar');
    // El nombre accesible de cada opción incluye su descripción ("Trueke Cambia lo que ya no usas…")
    await page.getByRole('radio', { name: /^Trueke\b/ }).check({ force: true });
    await page.getByRole('button', { name: 'Continuar' }).click();

    await page.getByLabel('Título').fill(titulo);
    // Se pulsa la etiqueta visible (no el radio oculto con force): en el celular las franjas de arriba mueven el formulario y
    // un clic forzado puede caer bajo la barra fija de abajo sin marcar la opción.
    await page.locator('label').filter({ hasText: 'Hogar y muebles' }).click();
    await page.locator('label').filter({ hasText: 'Como nuevo' }).click();
    await expect(page.getByRole('radio', { name: 'Hogar y muebles' })).toBeChecked();
    await expect(page.getByRole('radio', { name: 'Como nuevo' })).toBeChecked();
    await page.getByLabel('Descripción').fill('Mesa de madera, 50 cm de alto. Sin rayones.');
    await page.getByRole('button', { name: 'Continuar' }).click();

    await expect(page.getByRole('heading', { name: 'Agrega fotos' })).toBeVisible();
    await page.locator('input[type=file]:not([capture])').setInputFiles({ name: 'mesa.png', mimeType: 'image/png', buffer: fotoPng(800, 600) });
    await expect(page.getByText('Portada', { exact: true })).toBeVisible(); // "Continuar" espera a que termine la subida
    await page.getByRole('button', { name: 'Continuar' }).click();

    await page.getByLabel('Localidad').selectOption('Chapinero');
    await page.getByRole('button', { name: 'Continuar' }).click();

    await expect(page.getByRole('heading', { name: 'Así se verá tu publicación' })).toBeVisible();
    await page.getByRole('button', { name: 'Publicar ahora' }).click();
    await expect(page).toHaveURL(/\/publicacion\/[0-9a-f-]{36}/);
    await expect(page.getByRole('heading', { name: titulo })).toBeVisible();
  });

  await test.step('aparece en el catálogo con su foto (miniatura)', async () => {
    await page.goto(`/explorar?texto=${encodeURIComponent(titulo)}`);
    const tarjeta = page.locator('app-tarjeta-publicacion', { hasText: titulo });
    await expect(tarjeta).toBeVisible();
    const foto = tarjeta.locator('img').first();
    await expect(foto).toHaveAttribute('src', /\.min\.webp$/);
    await expect.poll(() => foto.evaluate((img: HTMLImageElement) => img.complete && img.naturalWidth > 0)).toBe(true);
  });
});
