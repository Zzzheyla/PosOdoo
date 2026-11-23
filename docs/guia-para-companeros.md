# Guía para compañeros: levantar, entender y complementar el POS

Esta guía explica cómo poner a funcionar el proyecto en una computadora nueva, cómo funciona hoy y cómo agregarle cosas sin romper lo que ya está.

---

## 1. Levantarlo desde cero (un solo comando)

### Requisitos

| Programa | Versión | Comprobar |
|---|---|---|
| Windows 10/11 con **Docker Desktop** abierto ("Engine running") | reciente | `docker info` |
| **.NET SDK** | 10 | `dotnet --list-sdks` |
| **Node.js** | 20 o superior | `node -v` |
| **Git** | cualquiera | `git --version` |

### Pasos

```powershell
git clone https://github.com/Zzzheyla/<repositorio>.git
cd <repositorio>
powershell -ExecutionPolicy Bypass -File .\scripts\instalar-desde-cero.ps1
```

Tarda entre 5 y 10 minutos la primera vez (descarga las imágenes de Odoo y PostgreSQL). El script:

1. Revisa que estén Docker, .NET 10 y Node.
2. Levanta **Odoo 20 + PostgreSQL** en Docker (`odoo/docker-compose.yml`), con una contraseña aleatoria de PostgreSQL en `odoo/.env`.
3. Crea la base **`pos_odoo`** con país **Ecuador** e idioma español (`odoo db init`). Esto instala la localización ecuatoriana: dólares, plan contable, IVA 15 % y el cliente *Consumidor Final* (RUC 9999999999999).
4. Instala el módulo **Punto de Venta**.
5. Ejecuta `odoo/setup/configurar_pos.py` dentro de Odoo. Ese script:
   - deja el IVA 15 % sin incluir en el precio;
   - crea 5 productos (`PROD-001` a `PROD-005`);
   - crea la caja con **Efectivo** y **Tarjeta**;
   - crea los usuarios;
   - genera la API key del usuario técnico;
   - **abre la caja**.
6. Guarda la API key en los *user-secrets* del backend. Nunca va al repositorio.
7. Corre las pruebas unitarias del backend (xUnit) y del frontend (Vitest).
8. Levanta el backend y le hace **25 llamadas reales** que pasan por Odoo: login, ventas, cambio, cliente con cédula, roles y errores esperados.
9. Deja corriendo el frontend.

Al final se ve:

| Qué | Dónde | Usuario / contraseña |
|---|---|---|
| POS (lo que usa el cajero) | http://localhost:5173 | `ana@posodoo.local` / `ana12345` (administradora) · `carlos@posodoo.local` / `carlos12345` (cajero) |
| API + Swagger | http://localhost:5080/swagger | (token del login) |
| Odoo (backoffice) | http://localhost:8069 | `admin` / `admin` |

Opciones: `-ClaveAdminOdoo`, `-ClaveAna`, `-ClaveCarlos`, `-SinIniciar` (no deja nada corriendo) y `-Reinstalar` (**borra** la base y la vuelve a crear).

### Las siguientes veces

```powershell
cd odoo; docker compose up -d; cd ..
.\scripts\iniciar-backend.ps1
.\scripts\iniciar-frontend.ps1
```

**Si se reinicia Odoo y la caja queda cerrada**, la API responde *"No hay una sesión de caja abierta"*. Se abre en Odoo → Punto de venta → **Abrir caja registradora**.

### Problemas comunes

| Síntoma | Causa / solución |
|---|---|
| "Docker Desktop no está abierto" | Abrirlo y esperar *Engine running* |
| "La base 'pos_odoo' ya existe" | Ya se instaló antes. Usar los comandos de *Las siguientes veces*, o `-Reinstalar` para empezar de cero |
| El puerto 8069, 5080 o 5173 está ocupado | Cerrar el otro programa (XAMPP, otro Odoo, otra API) |
| Caracteres raros (Ã±) en un `.ps1` que editaste | Guardar el script como **UTF-8 con BOM** (PowerShell 5.1 lo necesita) |
| El backend tarda en Odoo con `localhost` | En Windows `localhost` puede ir por IPv6; la API usa `127.0.0.1:8069` |

---

## 2. Cómo funciona ahora

```
 Navegador (React)  ──HTTP/JSON──►  API .NET 10  ──JSON-2 + API key──►  Odoo 20  ──►  PostgreSQL
   frontend/                         backend/                            (Docker)       (Docker)
   puerto 5173                       puerto 5080                         puerto 8069
```

- **Odoo es la fuente de verdad.** Productos, precios, impuestos, clientes, usuarios, la caja y las ventas viven en Odoo. **No hay base de datos propia** y la API **nunca** se conecta a PostgreSQL. Todo pasa por la API JSON-2 de Odoo (`POST /json/2/<modelo>/<método>`).
- **El frontend nunca habla con Odoo.** Solo llama a `/api/...` de la API .NET. En desarrollo, Vite reenvía `/api` al backend (`frontend/vite.config.js`).
- **La API key de Odoo es del usuario técnico *Integración POS*.** Solo la conoce el backend (user-secrets).

### Quién entra y qué ve

Las cuentas **son usuarios de Odoo**. Solo entra quien el administrador creó en Odoo con permiso de Punto de Venta.

| Rol en Odoo (Punto de venta) | Rol en el POS | Puede |
|---|---|---|
| Administrador | **Manager** (Administrador) | Vender, ver **todas** las ventas, filtrar por cajero, ver la lista de cajeros |
| Usuario | **Cashier** (Cajero) | Vender y ver **solo sus** ventas (403 si pide una ajena) |
| Sin rol, o usuario archivado | — | No entra (401) |

Login: el backend valida usuario y contraseña con `/web/session/authenticate` de Odoo, consulta el rol con `has_group` y entrega un **JWT** con el id de usuario de Odoo y el rol.

### Flujo de una venta

1. El cajero busca productos (`GET /api/products`). Salen de `product.product` con *Disponible en PdV*.
2. Arma el carrito. El IVA 15 % y los totales se calculan en el **dominio** (`SaleAggregate`).
3. Cliente: **Consumidor Final** por defecto, o cédula / RUC / pasaporte validados con el algoritmo ecuatoriano. Si el cliente no existe, se crea en Odoo (`res.partner`).
4. Pago: **efectivo** (obligatorio, calcula el **cambio**) o tarjeta.
5. `POST /api/sales` con el encabezado `Idempotency-Key`. Si se reenvía la misma venta, no se duplica.
6. El backend registra la venta con `pos.order/sync_from_ui`. Queda en Odoo como pedido **pagado**, a nombre del cajero, con el cliente, las líneas de pago y el cambio.
7. Historial: `GET /api/sales` y el detalle `GET /api/sales/{id}`.

### Estructura (Clean Architecture, como NorthWind)

```
backend/src/
  PosOdoo.Domain          Reglas puras: SaleAggregate, Money, CustomerIdentification (cédula/RUC), SalePayment (cambio), descuentos
  PosOdoo.Application     Casos de uso (Interactor + puertos de entrada/salida), DTOs, validación, interfaces (IPosErpGateway, IUserDirectory)
  PosOdoo.Infrastructure  Adaptadores de Odoo: OdooJson2Client, OdooPosGateway, OdooUserDirectory, idempotencia en memoria
  PosOdoo.WebApi          Controladores (Minimal API), Presenters, JWT, manejo de errores (ProblemDetails), Swagger
backend/tests/PosOdoo.UnitTests   Pruebas con dobles (Fakes): no necesitan Odoo

frontend/src/
  domain/          Carrito, dinero, identificación ecuatoriana, efectivo/cambio (JS puro, con pruebas)
  application/     Casos de uso del front (checkoutSale, salesHistory, authentication...)
  infrastructure/  Llamadas HTTP a la API y almacenamiento del token
  ioc/container.js Arma las dependencias
  presentation/    Vistas React y viewmodels (hooks)
```

La regla es que **las dependencias apuntan hacia adentro**. Domain no conoce a nadie; Application solo conoce Domain e interfaces; Infrastructure y WebApi implementan esas interfaces. Las decisiones de diseño (Gateway/Adapter, Strategy, Idempotency Key, roles) están explicadas en [`decisiones-de-diseno.md`](decisiones-de-diseno.md).

### Pruebas

```powershell
dotnet test backend\PosOdoo.slnx        # 104 pruebas, sin Odoo
cd frontend; npm test; cd ..             # 71 pruebas
.\scripts\probar-api-dotnet.ps1          # 25 llamadas reales contra Odoo (backend levantado)
.\scripts\carga-masiva.ps1               # 1 millón de registros por tabla en Odoo (una sola vez, 5-15 min)
.\scripts\medir-rendimiento.ps1          # 22 consultas con tiempos; todas deben dar < 1 s
```

---

## 3. Cómo complementarlo

### Ejemplo A: agregar una política de descuento (patrón Strategy)

1. Crear una clase en `backend/src/PosOdoo.Domain/Discounts/` que implemente `IDiscountPolicy` (código, descripción y `Evaluate`). Usar `MinimumAmountDiscountPolicy.cs` como modelo.
2. Registrarla en `backend/src/PosOdoo.Application/DependencyContainer.cs`: `services.AddSingleton<IDiscountPolicy, MiPolitica>();`.
3. Habilitar su código en `appsettings.json` → `Discounts:EnabledCodes`.
4. Agregar pruebas en `backend/tests/PosOdoo.UnitTests/Domain/DiscountPolicyTests.cs`.

**No se toca el caso de uso de la venta.** `ExtensibilityTests` lo demuestra.

### Ejemplo B: agregar un endpoint nuevo

Sigan el mismo camino que `GetCashiers` o `FindCustomer`:

1. **Application**: crear `UseCases/<Nombre>/` con el puerto de entrada (`I<Nombre>InputPort`), el de salida (`I<Nombre>OutputPort`) y el `Interactor`. Si necesita datos de Odoo, agregar el método a `IPosErpGateway`.
2. **Infrastructure**: implementar ese método en `OdooPosGateway` con `client.Call("<modelo>", "<método>", args)`.
3. **WebApi**: crear el `Presenter` y el controlador `Use<Nombre>Controller()` con `.RequireAuthorization()` (o `PosClaims.ManagerPolicy` si es solo para administradores), y llamarlo en `Startup.cs`.
4. Registrar todo en los `DependencyContainer`.
5. **Pruebas**: agregar el método al `FakePosErpGateway` y escribir la prueba del caso de uso.
6. **Front**: agregar el gateway en `infrastructure/gateways`, el caso de uso en `application/usecases`, la vista en `presentation` y registrarlo en `ioc/container.js`.

### Requisitos de clase ya implementados

Búsqueda mientras se escribe, filtros segmentados por columna, validaciones estilo NorthWind (filtros de caracteres,
reglas encadenadas, mensajes en español debajo de cada campo), confirmación al eliminar y limpiar, modales que solo se
cierran con sus botones, números a la derecha, PDF con vista previa e impresión, 1 millón de registros con respuesta < 1 s,
bloqueo de usuarios desde Odoo y publicación por IP. Qué hace cada uno y en qué archivo está: README, sección 11.

**Para agregar una validación nueva** (igual que en NorthWind): escriba el mensaje en `frontend/src/resources/messages.js`,
agregue la regla al validador de `frontend/src/validation/validators/`, use `FieldError` debajo del campo y, si el campo
llega a la API, repita la regla en `backend/src/PosOdoo.Application/Validation/` con el mismo mensaje.

### Pendientes conocidos (buenas tareas para repartir)

| Tarea | Notas |
|---|---|
| Cerrar la caja desde el front | Hoy la caja se abre y cierra en Odoo |
| Facturas electrónicas (SRI) desde el POS | Requiere más módulos de Odoo; confirmar el alcance con el profesor |
| Crear usuarios desde el front | Hoy se crean y se **bloquean** en Odoo (Ajustes → Usuarios → Archivar); el bloqueo ya corta la sesión en ≤ 15 s |
| Idempotencia persistente | `InMemoryIdempotencyStore` se pierde al reiniciar la API |

### Forma de trabajo con Git

```powershell
git checkout -b feature/<lo-que-hago>
# ... cambios + pruebas en verde ...
git add .
git commit -m "Agrega <qué>"
git push -u origin feature/<lo-que-hago>
```

Luego abran un **Pull Request** en GitHub hacia `main` para que lo revise otra persona.

Reglas:
- **Nunca** subir contraseñas, API keys ni tokens. `.tmp/`, `odoo/.env` y los user-secrets ya están ignorados.
- Antes del PR, correr `dotnet test` y `npm test`.
- Si cambian algo de Odoo, agréguenlo a `odoo/setup/configurar_pos.py` para que los demás lo tengan al reinstalar.

---

## 4. Más documentación

- [`README.md`](../README.md): detalle de endpoints, secretos y pruebas P01–P10.
- [`decisiones-de-diseno.md`](decisiones-de-diseno.md): patrones y por qué se eligieron.
- [`presentacion-dos-computadoras.md`](presentacion-dos-computadoras.md): backend en una PC y frontend en otra.
- [`openapi.json`](openapi.json) y `http://localhost:5080/swagger`: contrato de la API.
- `docs/evidencias/`: respuestas reales de Odoo y de la API (sin secretos).
