# POS integrado con Odoo 20 Community

Proyecto integrador de **Patrones de Software** — Universidad Técnica de Ambato (FISEI).
Autora: Sheyla Pacha.

Punto de venta web para **Ecuador**: **React (Vite) → API REST ASP.NET Core (.NET 10) → Odoo 20 Community (JSON-2)**.
El frontend nunca habla con Odoo y la API key de Odoo nunca sale del backend. Todo lo que hace el POS
(ventas, pagos, cambio, cajero, clientes) queda registrado en el Punto de Venta de Odoo.

**Funcionalidades:** catálogo y búsqueda · carrito con IVA 15 % · descuentos (Strategy) · cobro en **efectivo con cambio** o
tarjeta · cliente **Consumidor Final** o con **cédula / RUC / pasaporte** validados (dígito verificador) y creados en Odoo ·
**cuentas y roles de Odoo** (cajero / administrador) · historial y detalle por rol · idempotencia · modo **dos computadoras**.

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
| GET | `/api/products?search=` | Catálogo vendible en el POS (RF-01, RF-02) | Ambos |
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
| `Odoo:PosConfigId` | `1` |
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

Resultados de la última ejecución: **backend 78/78**, **frontend 44/44**, **API punta a punta contra Odoo 25/25**.

---

## 7. Presentación con dos computadoras

PC 1: Odoo + API (`.\scripts\preparar-servidor.ps1`, como administrador). PC 2: frontend
(`.\scripts\preparar-caja.ps1 -ServidorIp <IP de la PC 1>`). Guía completa: [`docs/presentacion-dos-computadoras.md`](docs/presentacion-dos-computadoras.md).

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
