# POS integrado con Odoo 20 Community

Proyecto integrador de **Patrones de Software** — Universidad Técnica de Ambato (FISEI).
Autora: Sheyla Pacha.

Punto de venta web para **Ecuador**: **React (Vite) → API REST ASP.NET Core (.NET 10) → Odoo 20 Community (JSON-2)**.
El frontend nunca habla con Odoo y la API key de Odoo nunca sale del backend. Todo lo que hace el POS
(ventas, pagos, cambio, cajero, clientes) queda registrado en el Punto de Venta de Odoo.

**Funcionalidades:** catálogo y búsqueda · carrito con IVA 15 % · descuentos (Strategy) · cobro en **efectivo con cambio** o
tarjeta · cliente **Consumidor Final** o con **cédula / RUC / pasaporte** validados (dígito verificador) y creados en Odoo ·
**cuentas y roles de Odoo** (cajero / administrador) · historial y detalle por rol · idempotencia · modo **dos computadoras**.
**Requisitos de clase:** búsqueda **mientras se escribe** y **filtros segmentados por columna** sin botón Buscar · **validaciones
estilo NorthWind** (caracteres bloqueados al tipear, mensajes en español debajo de cada campo, mismas reglas en la API) ·
**confirmación** al eliminar y al limpiar · **PDF** con vista previa, descarga e impresión · **1 millón de registros por tabla**
con respuesta **< 1 s** · **bloqueo de usuarios desde Odoo** · **publicado en la red por IP** (sin dominio). Ver la sección 11.

> **¿Primera vez?** Con Docker Desktop abierto, .NET 10 y Node 20+:
> `powershell -ExecutionPolicy Bypass -File .\scripts\instalar-desde-cero.ps1`
> deja Odoo, la API y el POS funcionando con datos y cuentas de prueba.
> Cómo funciona y cómo complementarlo: [`docs/guia-para-companeros.md`](docs/guia-para-companeros.md).
> Los pasos manuales de abajo (sección 3) son lo mismo que hace el script, por si se quiere hacer a mano.

---

## 1. Arquitectura

```
┌────────────────────┐   HTTP/JSON + JWT    ┌──────────────────────────────┐   JSON-2 + API key   ┌──────────────────┐
│ frontend (React)   │ ───────────────────▶ │ backend (ASP.NET Core)       │ ──────────────────▶ │ Odoo 20 (Docker) │
│ localhost:5173     │   /api/...           │ localhost:5080               │  /json/2/<modelo>/   │ localhost:8069   │
└────────────────────┘                      └──────────────────────────────┘                      └──────────────────┘
```

### Backend — Clean Architecture (dependencias hacia adentro)

| Capa | Proyecto | Responsabilidad |
|---|---|---|
| **Domain** | `PosOdoo.Domain` | `SaleAggregate`, `SaleLine`, `SaleState`, `CatalogProduct`, descuentos (`IDiscountPolicy`), `CustomerIdentification` (cédula/RUC/pasaporte), `SalePayment` (efectivo y cambio), `Money`. Sin dependencias. |
| **Application** | `PosOdoo.Application` | Casos de uso (Interactor + puertos), validación, idempotencia (`IIdempotencyStore`), puertos externos `IPosErpGateway`, `IUserDirectory` y `ICurrentUser`, roles (`PosRole`). |
| **Infrastructure** | `PosOdoo.Infrastructure` | `OdooJson2Client` + `OdooPosGateway` (JSON-2), `OdooUserDirectory` (login y roles contra Odoo), `InMemoryIdempotencyStore`. |
| **Presentation** | `PosOdoo.WebApi` | Endpoints (Minimal API), Presenters (incluido el JWT del login), `HttpContextCurrentUser`, ProblemDetails, Swagger/OpenAPI. |

`WebApi → Application, Infrastructure` · `Infrastructure → Application` · `Application → Domain`. Domain no depende de nada.

### Frontend — Clean Architecture

| Capa | Carpeta | Responsabilidad |
|---|---|---|
| **Domain** | `src/domain` | `Cart` (carrito inmutable y totales), `identification` (cédula/RUC/pasaporte), `payment` (efectivo y cambio), `money`. JavaScript puro. |
| **Application** | `src/application` | Casos de uso (`checkoutSale`, `searchProducts`, `loadSaleSetup`, `salesHistory`, `customers`, `authentication`), puertos (`ports.js`) y `OperationError`. Sin React ni HTTP (RNF-02). |
| **Infrastructure** | `src/infrastructure` | `httpClient` (único que conoce `fetch` y los códigos HTTP), gateways, `tokenStorage`. |
| **Presentation** | `src/presentation` | ViewModels (hooks), vistas React, mensajes de error. |
| Composición | `src/ioc` | Une casos de uso con implementaciones. |

### Endpoints de la API

| Método | Ruta | Uso | Rol |
|---|---|---|---|
| POST | `/api/auth/login` | Login con cuenta de Odoo; devuelve JWT con el rol | — |
| GET | `/api/products?name=&code=&barcode=&categoryId=` | Catálogo vendible en el POS con un filtro por campo (nombre sin tildes, código, código de barras) y stock de Odoo (RF-01, RF-02) | Ambos |
| GET | `/api/pos/sessions/active` | Caja abierta y métodos de pago (RF-10) | Ambos |
| GET | `/api/discounts` | Descuentos habilitados (RF-06) | Ambos |
| GET | `/api/customers/{identificacion}` | Buscar cliente por cédula, RUC o pasaporte | Ambos |
| POST | `/api/sales` + `Idempotency-Key` | Registrar venta, pago, cambio y cliente en Odoo (RF-09 a RF-12, RF-16) | Ambos |
| GET | `/api/sales?page=&pageSize=&cashierId=` | Historial (RF-13): el cajero solo ve las suyas | Ambos |
| GET | `/api/sales/{id}` | Detalle (RF-14): 403 si un cajero pide una venta ajena | Ambos |
| GET | `/api/cashiers` | Usuarios del POS (filtro del historial) | Administrador |

Documentación OpenAPI completa: `http://localhost:5080/swagger` y exportada en [`docs/openapi.json`](docs/openapi.json).

Mecanismo de registro **validado** en esta instancia: `pos.order/sync_from_ui` por JSON-2 (ver `docs/evidencias/bloque-b`).

---

## 2. Requisitos previos

- Windows 10/11 con **Docker Desktop**
- **.NET SDK 10** (`dotnet --list-sdks`)
- **Node.js 20+** (probado con Node 24)
- PowerShell (los scripts de `scripts/` son `.ps1`)

---

## 3. Preparar Odoo 20

```powershell
cd odoo
copy .env.example .env      # cambiar PG_PASSWORD
docker compose up -d
docker compose ps           # db: healthy, odoo: Up
```

En `http://localhost:8069`:

1. Crear la base `pos_odoo` (sin datos de demostración, país Ecuador).
2. Instalar **Point of Sale** y elegir *Venta minorista*.
3. Verificar el impuesto **IVA 15% (411, B)**: ventas, porcentaje, *impuestos no incluidos*.
4. Crear dos productos con *Punto de venta* marcado e IVA 15 %: `PROD-001 Cuaderno universitario $10` y `PROD-002 Bolígrafo azul $15`.
5. Confirmar el método de pago **Efectivo**.
6. **Usuarios** (Ajustes → Usuarios y compañías → Usuarios → Nuevo, *Función: User*; contraseña con ⚙ Acciones → Cambiar contraseña):

   | Usuario | Rol "Punto de venta" | Para qué |
   |---|---|---|
   | `Integración POS` | Administrador (+ Contacto: crear) | Dueño de la API key que usa el backend; no es una persona |
   | Administrador del POS (p. ej. `Ana Administradora`) | **Administrador** | Ve todas las ventas y filtra por cajero |
   | Cajeros (p. ej. `Carlos Cajero`) | **Usuario** | Vende y ve solo sus ventas |

   Un usuario sin rol de Punto de venta, o desactivado, **no puede entrar** al POS.

   **Cajas registradoras.** Cada cajero vende en la caja que tiene asignada; clientes y productos son compartidos y el administrador ve las órdenes de todas las cajas.
   Se crean con `.\scripts\instalar-cajas.ps1`: Carlos → **Caja 1**, María Sánchez (`maria@posodoo.local` / `maria12345`) → **Caja 2**, Ana → **Caja 3**.
   Para reasignar: Odoo → Punto de venta → Configuración → Cajas → abrir la caja → campo **Cajeros asignados**. Al quitarle la caja a un usuario, su siguiente venta se rechaza ("No tiene una caja asignada") y al volver a entrar no tiene caja.

   **Panel de administración (solo rol Administrador).** En el POS, menú **Administración**: crear usuarios, cambiar su rol, bloquear/activar y asignarlos a una caja; crear cajas nuevas (con su efectivo y la sesión abierta) y ver las ventas de cada una; buscar productos (lista inicial de 50, también por código de barras), crear, editar y eliminar productos (IVA 15 %), ajustar su stock, editar usuarios (nombre y contraseña) y eliminar cajas sin cajeros. «Eliminar» archiva en Odoo: las ventas ya hechas se conservan. Hace lo mismo que Odoo, pero desde el POS. Para que funcione, `instalar-cajas.ps1` da a la clave de integración los permisos de Odoo necesarios (Derechos de acceso, Productos/Crear, Inventario/Administrador, Facturación/Administrador para crear el diario de efectivo de cada caja). Un cambio de rol exige que la persona vuelva a iniciar sesión; un bloqueo se aplica en unos 15 segundos.
7. Entrar como **Integración POS** → Mi perfil → Seguridad de la cuenta → **Nueva clave API** (1 mes). Guardarla en `Escritorio\odoo-api-key.txt` (fuera del repositorio).
8. Punto de venta → **Abrir caja registradora**.

Comprobar la integración (lee la API key del archivo y no la imprime):

```powershell
.\scripts\probar-odoo-bloque-a.ps1     # lecturas: productos, impuesto, sesión, pagos
.\scripts\probar-odoo-bloque-b.ps1     # venta real con sync_from_ui + reenvío idempotente
```

IDs de esta instancia: productos 3 y 4, impuesto 1, caja (`pos.config`) 1, efectivo 1.

---

## 4. Backend

### Secretos (nunca en el repositorio)

```powershell
.\scripts\configurar-secretos.ps1
```

Guarda con `dotnet user-secrets`: `Odoo:ApiKey` (la de **Integración POS**) y `Auth:SecurityKey` (firma de los JWT).
Los usuarios **no** se configuran en la API: son las cuentas de Odoo.

Variables equivalentes (por ejemplo, en un servidor): `Odoo__ApiKey`, `Auth__SecurityKey`.

Configuración no secreta en `backend/src/PosOdoo.WebApi/appsettings.json`:

| Clave | Valor |
|---|---|
| `Odoo:BaseUrl` | `http://127.0.0.1:8069` (IPv4: en Windows `localhost` resuelve primero a `::1` y Docker solo publica en IPv4) |
| `Odoo:Database` | `pos_odoo` |
| `Odoo:TimeoutSeconds` | `15` |
| `Discounts:EnabledCodes` | `["TOTAL10", "VOLUMEN5"]` |

### Ejecutar

```powershell
cd backend
dotnet run --project src/PosOdoo.WebApi --launch-profile http
# o en segundo plano: .\scripts\iniciar-backend.ps1          (solo esta PC)
#                    .\scripts\iniciar-backend.ps1 -Red     (accesible desde otra PC)
```

Swagger: `http://localhost:5080/swagger`.

### Pruebas

```powershell
cd backend
dotnet test
.\scripts\probar-api-dotnet.ps1    # 25 pruebas punta a punta contra Odoo real (API en ejecución)
```

`probar-api-dotnet.ps1` usa las cuentas de prueba de `.tmp\usuarios-prueba.txt` (ignorado por Git), una por línea:
`<correo> <contraseña>` — línea 1 el administrador del POS, línea 2 un cajero.
```

---

## 5. Frontend

```powershell
cd frontend
copy .env.example .env
npm install
npm run dev        # http://localhost:5173  (Vite reenvía /api a http://localhost:5080)
npm test           # P07, P08, cobro, cliente ecuatoriano y efectivo
```

Iniciar sesión con una cuenta de Odoo (cajero o administrador).

---

## 6. Pruebas mínimas (P01–P10)

| ID | Dónde | Prueba |
|---|---|---|
| P01 | `backend/tests/.../RegisterSaleTests.cs`, `SaleAggregateTests.cs` | `P01_Rechaza_una_venta_sin_productos` |
| P02 | ídem | `P02_Rechaza_cantidad_cero_o_negativa` |
| P03 | `RegisterSaleTests.cs` | `P03_Rechaza_si_no_hay_sesion_POS_abierta`, `P03_Rechaza_una_sesion_POS_cerrada` |
| P04 | `RegisterSaleTests.cs` | `P04_Rechaza_un_producto_no_habilitado_y_no_envia_la_venta` |
| P05 | `RegisterSaleTests.cs` | `P05_No_declara_exito_si_Odoo_no_responde_a_tiempo` (+ estado no pagado, rechazo) |
| P06 | `RegisterSaleTests.cs` | `P06_Una_peticion_repetida_no_crea_otra_venta`, `P06_Tras_un_timeout_el_reintento_recupera_la_venta_sin_duplicarla` |
| P07 | `frontend/src/domain/Cart.test.js` | carrito, cantidades y total provisional |
| P08 | `frontend/src/infrastructure/http/httpClient.test.js` | errores comprensibles cuando falla la API |
| P09 | `docs/evidencias/bloque-b`, `docs/evidencias/api-dotnet` | venta real de 2 productos en efectivo, verificada en Odoo |
| P10 | `backend/tests/.../ExtensibilityTests.cs` | política de descuento nueva sin tocar el caso de uso |

Otras pruebas: roles y permisos (`RoleTests.cs`), cajero / cliente / efectivo (`CashierCustomerAndCashTests.cs`),
identificación ecuatoriana (`CustomerIdentificationTests.cs`, `identification.test.js`), cobro y cambio (`SalePaymentTests.cs`, `payment.test.js`).

Resultados de la última ejecución: **backend 104/104**, **frontend 71/71**, **API punta a punta contra Odoo 25/25**,
**rendimiento con 1 millón de registros por tabla: 22/22 consultas < 1 s** (`docs/evidencias/rendimiento.md`).

---

## 7. Presentación con dos computadoras

**Recomendado (publicado):** en la PC servidor, como administrador, `.\scripts\publicar.ps1`. La otra PC solo abre
`http://<IP del servidor>:5080` en el navegador (no instala nada). Alternativa en modo desarrollo: PC 1 `preparar-servidor.ps1`
y PC 2 `preparar-caja.ps1 -ServidorIp <IP>`. Guía completa: [`docs/presentacion-dos-computadoras.md`](docs/presentacion-dos-computadoras.md).

## 8. Decisiones de diseño

Ver [`docs/decisiones-de-diseno.md`](docs/decisiones-de-diseno.md).

## 9. Seguridad

- Solo entran cuentas **activas de Odoo con rol de Punto de venta**, creadas por el administrador. La API no guarda usuarios ni contraseñas.
- El rol viaja en el JWT y **la API** lo hace cumplir (el frontend solo oculta opciones): un cajero recibe 403 si pide ventas ajenas.
- La API usa la API key de un **usuario de integración** (no la del administrador); vive solo en *user-secrets*.
- `.gitignore` excluye `.env`, `appsettings.Development.json`, `secrets.json`, entornos de Postman y `.tmp/`.
- Las evidencias ocultan claves, contraseñas y tokens (`***`).
- La API valida entradas, exige `Idempotency-Key` y nunca reenvía al navegador trazas internas de Odoo o .NET.

## 10. Exclusiones

Facturación electrónica, pasarelas bancarias, contabilidad, inventario completo, varias sucursales y modo sin conexión (sección 12 del enunciado).

---

## 11. Requisitos de clase: HCI, rendimiento, bloqueo y publicación

Odoo sigue siendo el dueño de los datos (productos, clientes, ventas y usuarios); la API .NET es el puente y el frontend
solo habla con la API.

| Requisito | Cómo se cumple | Dónde |
|---|---|---|
| Búsqueda **mientras se escribe**, sin botón Buscar | Catálogo: busca 300 ms después de la última tecla. Cliente: se verifica solo cuando la cédula/RUC/pasaporte es válido. Historial: cada filtro a los 300 ms. Solo se envía **una** petición por palabra. | `useSaleViewModel.js`, `useSalesHistory.js` |
| **Filtros segmentados** | Historial con **un campo por columna**, como NorthWind: N.º de orden, Cliente, Identificación y Cajero (más estado y periodo); se combinan con Y, botón **Limpiar** y etiqueta *Filtros segmentados aplicados*. Catálogo por **categoría del POS** (vienen de Odoo). | `HistoryPage.jsx`, `ProductCatalog.jsx` |
| **Validaciones del front** (estilo NorthWind) | 1) **Filtros de entrada**: no se pueden teclear caracteres inválidos (la cantidad no acepta `-`, `e`, `.`, `,`; la cédula solo dígitos; el correo solo letras, dígitos y `@ . _ -`). 2) **Reglas encadenadas** (`ruleFor(...).notEmpty().maxLength().must()`, como `AbstractModelValidator`). 3) **Mensaje debajo de cada campo** al modificarlo y **resumen** al intentar guardar. 4) **Mensajes centralizados en español** (`src/resources/messages.js`). Las mismas reglas están en la API (`TextRules.cs`, `RegisterSaleValidator.cs`). | `src/validation/`, `inputFilters.js`, `FieldError.jsx` |
| **Cantidad** | No deja escribir `-1`; si queda vacía o en `0` sale *"La cantidad debe ser mayor que cero."* debajo, **con o sin foco**, y la venta **no se puede guardar** (no se envía nada a la API). | `QuantityControl.jsx`, `saleValidator.js` |
| **Confirmaciones y modales** | Eliminar un producto y **Limpiar** la venta piden confirmación. Los modales **solo se cierran con sus botones** (no con clic afuera ni Esc). | `ConfirmDialog.jsx`, `Modal.jsx` |
| **Alineación** | Textos a la izquierda y **números a la derecha** en carrito, catálogo, historial, detalle y PDF, para sumar a la vista. | vistas + `SalePdfGenerator.cs` |
| **PDF** | `GET /api/sales/{id}/pdf` genera el comprobante con los datos de Odoo; se ve en un modal con **Descargar** e **Imprimir** (desde la venta recién cobrada, el historial y el detalle). | `SalePdfGenerator.cs`, `SalePdfDialog.jsx` |
| **Mensajes de error en español** | Toda la UI y todas las respuestas de la API (validación, formato inválido como `page=abc`, permisos, Odoo caído). | `ExceptionHandlers.cs`, `messages.js` |
| **Máximo de caracteres** | Todos los campos tienen `maxLength` y filtro en el frontend y se validan otra vez en la API (correo 50, contraseña 50, nombre 100, búsquedas 60, N.º de orden 30, identificación 20, cantidad 5 dígitos). | vistas + Interactors |
| **1 millón de registros por tabla, respuesta < 1 s** | `carga-masiva.ps1` carga 1 000 000 de productos, clientes y ventas (con línea y pago) **dentro de Odoo** y crea índices. La API divide las búsquedas en consultas que usan índices, pagina en Odoo y ordena por columnas indexadas. PostgreSQL tiene memoria ajustada en `docker-compose.yml`. | `odoo/setup/carga_masiva.py`, `OdooPosGateway.cs` |
| **Bloquear usuarios desde Odoo** | En Odoo: Ajustes → Usuarios → abrir el usuario → ⚙ **Archivar** (o quitarle el rol de Punto de venta). La API lo comprueba en cada petición (con caché de 15 s): en **máximo 15 segundos** su sesión se cierra, ve el motivo en el login y ya no puede volver a entrar. Para desbloquearlo: Usuarios → filtro *Archivado* → **Desarchivar**. | `AccountStatusChecker.cs`, `AccountStatusMiddleware.cs` |
| **Publicado** en red, sin dominio | `publicar.ps1` compila el frontend, hace `dotnet publish` y sirve todo desde la API en `http://<IP>:5080`. | `scripts/publicar.ps1`, `Startup.cs` |

### Probar el millón de registros

```powershell
# 1. Una sola vez, después del instalador (5 a 15 minutos):
powershell -ExecutionPolicy Bypass -File .\scripts\carga-masiva.ps1
# 2. Con la API levantada (iniciar-backend.ps1 o publicar.ps1), medir:
powershell -ExecutionPolicy Bypass -File .\scripts\medir-rendimiento.ps1
```

`medir-rendimiento.ps1` hace 22 consultas reales (catálogo, búsquedas, filtros por columna, historial en la página 50 000…), muestra
el peor de 3 intentos de cada una y guarda la tabla en `docs/evidencias/rendimiento.md`.

Los registros generados se reconocen por su prefijo: productos `CM-0000001` (código de barras `7790000001`), clientes
con pasaporte `PCM0000001` y ventas `CM/0000001`. Los nombres combinan artículo, marca y color
(por ejemplo, *Cuaderno Norma Azul 0000500*) para que una palabra común no coincida con todo el catálogo.
Con 1 o 2 caracteres el catálogo busca solo el código exacto, porque con tan pocas letras no se puede usar el índice.
Al filtrar por un nombre de cliente muy común (por ejemplo, *Cliente*, que coincide con 600 000 ventas), el conteo se detiene
en 10 000 y la pantalla muestra *Más de 10.000 ventas*. PostgreSQL vuelve a cargar en memoria las tablas de búsqueda cada vez que
se enciende (`pg_prewarm`), así que la primera consulta después de abrir Docker también es rápida.

### PDF de la venta

El PDF lo arma la API .NET (`PosOdoo.Infrastructure/Pdf`) con los datos que Odoo tiene registrados, sin librerías externas.
El nombre de la empresa y el título se cambian en `appsettings.json` → `Documents` (`CompanyName`, `Title`). No es la factura
electrónica del SRI (fuera del alcance, sección 12 del enunciado); por eso el título por defecto es *Comprobante de venta*.

### Buscadores por campo e inventario (stock)

- **Vender:** un buscador por campo (nombre, código y código de barras) que se combinan; busca mientras se escribe, el nombre ignora tildes
  (`boli` encuentra «Bolígrafo») y solo acepta los caracteres de su campo. Muestra 50 resultados como máximo (el cajero busca, no recorre un millón).
- **Mis ventas:** N.º de orden e identificación solo admiten números; el cliente solo letras y espacios (sin números ni caracteres especiales).
  Las mismas reglas se validan en la API.
- **Stock:** el inventario vive en Odoo (módulo `pos_stock`). El POS muestra «Stock: N» o «Agotado», no deja agregar más unidades de las que hay
  y la API rechaza (400) cualquier venta que pida más. Si el stock cambia en Odoo, la pantalla lo refleja sola en ~2 s
  (`GET /api/products/stock?ids=`): solo cambia el número, sin spinner, sin recargar la lista y sin tocar las cantidades del carrito;
  si el stock baja de lo que hay en el carrito, aparece el aviso y la venta no se puede guardar. Las instalaciones nuevas ya lo traen; en una base existente:
  `powershell -ExecutionPolicy Bypass -File .\scripts\instalar-inventario.ps1` (con 1 millón de productos tarda ~7 minutos, una sola vez).

## Mi perfil

Cajeros y administradores tienen la pantalla **Mi perfil** (clic en su nombre en la barra superior) para cambiar su nombre,
su correo de acceso y su contraseña. Siempre se pide la contraseña actual; al guardar se cierra la sesión para entrar con los datos nuevos.
El administrador solo puede cambiar la contraseña de **cajeros** desde Administración → Usuarios; la de otro administrador no.

## Actualización automática

El historial de ventas y el panel de administración (usuarios, cajas y productos) consultan la API cada 8 segundos y al volver a la pestaña.
Es silencioso: sin spinner y solo se repinta si algo cambió, así que lo que se modifique en Odoo aparece sin pulsar F5.

## Ventas pendientes (guardar sin cobrar)

En **Vender**, el botón **Guardar sin cobrar** deja la venta como orden en **borrador** en Odoo (estado *Pendiente*): no mueve stock ni caja.
Desde su detalle se puede **Cobrar** (elige método de pago y efectivo) o **Cancelar venta**. Odoo solo permite cancelar órdenes en borrador;
una orden ya pagada no se puede cancelar. El cajero gestiona las suyas y el administrador todas. Filtro **Pendientes** en el historial.
API: `POST /api/sales/pending`, `POST /api/sales/pending/{id}/pay`, `POST /api/sales/pending/{id}/cancel`.

## Estados de una venta: qué puede hacer el administrador
Las transiciones respetan las reglas de Odoo; el POS nunca fuerza un estado.

| Estado | Cómo se llega | Qué se puede hacer desde el POS |
|---|---|---|
| Pendiente (borrador) | «Guardar sin cobrar» | Cobrar, o Cancelar (cajero dueño o administrador) |
| Pagada | Cobro | **Generar factura** (solo administrador, con cliente) |
| Contabilizada | **Cerrar caja** (Administración → Cajas) | Generar factura (solo administrador) |
| Facturada | Generar factura | Ver la factura y cambiar su estado según Odoo (ver abajo) |
| Cancelada | Cancelar una venta pendiente | Solo consulta |

Una venta ya cobrada no se puede cancelar (Odoo lo prohíbe): se corrige con una devolución. Cerrar una caja exige que no tenga ventas pendientes; abrirla de nuevo permite vender otra vez.

### Estado de la factura (igual que en Odoo)
En el detalle de una venta Facturada el administrador ve la factura y solo las acciones que Odoo permite:

| Factura | Acciones |
|---|---|
| Borrador | Publicar, Cancelar factura |
| Publicada sin pagar | Restablecer a borrador (solo si la caja de la venta ya está cerrada) |
| Cancelada | Restablecer a borrador |
| Publicada y pagada | Ninguna (Odoo no la deja tocar; se corrige con una devolución) |

Las facturas que genera el POS nacen Publicadas y Pagadas, por eso normalmente quedan bloqueadas.
