# Decisiones de diseño

Cada decisión surge de una necesidad real del POS. Se distinguen las categorías:
**patrón GoF**, **patrón empresarial**, **enfoque arquitectónico** (Clean Architecture), **principio** (SOLID) y **práctica** (Clean Code).

---

## D1. Integración con Odoo sin acoplar la lógica a HTTP ni a JSON-2

**Problema.** Las reglas de la venta deben comprobarse contra Odoo (sesión, productos, precios, impuestos) y la venta se registra en Odoo. Si los casos de uso llamaran a `HttpClient` y armaran el JSON de `sync_from_ui`, no se podrían probar sin Odoo y cualquier cambio del mecanismo de integración obligaría a reescribirlos.

**Alternativas.**

| Alternativa | Ventaja | Desventaja |
|---|---|---|
| Llamar a Odoo desde el controlador | Rápido | Mezcla HTTP, reglas y JSON-2; imposible probar P03–P06 sin Odoo |
| Servicio concreto `OdooService` usado por el caso de uso | Separa algo el código | El caso de uso sigue dependiendo de una clase de infraestructura |
| **Puerto en Application + adaptador en Infrastructure** | Casos de uso probables con dobles; mecanismo intercambiable | Una interfaz y modelos de intercambio adicionales |

**Solución.** Patrón **Gateway** (*patrón empresarial*, Fowler) implementado como **Adapter** (*GoF*): `IPosErpGateway` (Application) define lo que el negocio necesita; `OdooPosGateway` + `OdooJson2Client` (Infrastructure) lo traducen a JSON-2. Aplica el principio de **inversión de dependencias** (*SOLID*, D).

**Consecuencias.** + Los casos de uso no conocen URLs, JSON ni la API key. + `OdooJson2Client` concentra la traducción de fallos de red y respuestas de error a `ErpUnavailableException` / `ErpRejectedException`, sin dejar pasar trazas de Odoo (RF-17). − Hay que mantener la correspondencia entre los modelos del contrato (`ErpSaleRecord`, `PosSessionInfo`) y los campos de Odoo.

**Código.** `backend/src/PosOdoo.Application/Gateways/IPosErpGateway.cs`, `backend/src/PosOdoo.Infrastructure/Odoo/OdooPosGateway.cs`, `OdooJson2Client.cs`.

**Prueba.** `FakePosErpGateway` sustituye a Odoo en las 18 pruebas de `RegisterSaleTests` (P03, P04, P05, P06). La integración real se verifica en `docs/evidencias/api-dotnet` (venta *My Company - 000002*, estado `paid`, 28,75).

---

## D2. Políticas de descuento variables

**Problema.** RF-06, RF-07 y RF-08 piden aplicar descuentos habilitados, poder agregar o cambiar políticas sin afectar otras funciones y rechazar descuentos no autorizados con mensajes claros. Las políticas son la parte del POS que más cambia.

**Alternativas.**

| Alternativa | Ventaja | Desventaja |
|---|---|---|
| `if/switch` por código dentro del caso de uso | Simple con 1–2 políticas | Cada política nueva modifica el caso de uso; viola abierto/cerrado |
| Tabla de configuración (porcentaje fijo por código) | Sin código nuevo para cambiar porcentajes | No expresa reglas distintas (monto mínimo, por línea, por categoría) |
| **Strategy** registrada por DI + lista de habilitadas en configuración | Cada política aislada y probable; agregar = clase nueva | Una clase por política |

**Solución.** Patrón **Strategy** (*GoF*). `IDiscountPolicy` en Domain; estrategias `NoDiscountPolicy`, `MinimumAmountDiscountPolicy` (TOTAL10) y `VolumeDiscountPolicy` (VOLUMEN5). `DiscountPolicyCatalog` expone solo las habilitadas en `Discounts:EnabledCodes`. Aplica **abierto/cerrado** y **responsabilidad única** (*SOLID*).

**Consecuencias.** + El caso de uso pide la política por código y nunca conoce clases concretas. + Habilitar o deshabilitar es configuración. + Un código inexistente o deshabilitado se rechaza con un mensaje claro (RF-08). − Cada política nueva es una clase y una línea de registro.

**Código.** `backend/src/PosOdoo.Domain/Discounts/*`, `backend/src/PosOdoo.Application/Discounts/DiscountPolicyCatalog.cs`, registro en `PosOdoo.Application/DependencyContainer.cs`.

**Prueba.** **P10** `ExtensibilityTests.P10_Una_politica_nueva_se_incorpora_sin_tocar_el_caso_de_uso`: agrega `ESCOLAR20` sin modificar el caso de uso, el gateway ni las otras políticas (total 26,45). `DiscountPolicyTests` y `RF08_Rechaza_un_descuento_no_autorizado_con_mensaje_claro`.

**Cambio de requisito típico en la defensa.** "Agregar 15 % los viernes": crear `FridayDiscountPolicy : IDiscountPolicy`, registrarla en `DependencyContainer` y agregar su código a `EnabledCodes`.

---

## D3. Peticiones repetidas que podrían crear otra venta

**Problema.** RN-08, RF-16 y RF-17: un doble clic, un reintento tras un timeout o una caída de red no deben crear una segunda venta, y la API no debe afirmar éxito si Odoo no lo confirmó. Un timeout es especialmente peligroso: la venta pudo quedar registrada aunque la respuesta se perdiera.

**Alternativas.**

| Alternativa | Ventaja | Desventaja |
|---|---|---|
| Solo deshabilitar el botón en el frontend | Trivial | No cubre reintentos, timeouts ni otros clientes |
| Consultar en Odoo "ventas parecidas" antes de enviar | No requiere clave | Heurística frágil: dos ventas iguales legítimas se confunden |
| **Idempotency Key** de extremo a extremo | Determinista; permite reintentar con seguridad | El cliente debe generar y conservar la clave |

**Solución.** Patrón **Idempotency Key** (*patrón empresarial de integración*):

1. El frontend genera un UUID por operación (`checkoutSale.js`) y lo **reutiliza en los reintentos**; si cambia el carrito, el pago o el descuento, genera otro.
2. La API exige el encabezado `Idempotency-Key`, bloquea por clave (`IIdempotencyStore.Lock`) y guarda el resultado. Misma clave con otro contenido → **409**.
3. La clave se envía a Odoo como `uuid` de `pos.order`. Odoo ignora un segundo `sync_from_ui` con el mismo `uuid` y tiene `unique(uuid)` (verificado en `pos_order.py` de la instancia y en `docs/evidencias/bloque-b`).
4. Antes de enviar, la API busca en Odoo por `uuid`: un intento anterior incierto se **recupera** en lugar de duplicarse.
5. Un timeout se informa como **503 "Resultado no confirmado"** (`SaleResultUncertainException`), nunca como éxito.

El estado de la venta (`SaleState`) se modela con un **enum y transiciones validadas** en el agregado. Se evaluó el patrón **State** y se descartó: con cuatro estados y reglas simples no aporta flexibilidad y añade clases (ejemplo de cuándo un patrón no agrega valor).

**Consecuencias.** + Reintentar es seguro. + La API no inventa éxitos. − El almacén de claves es en memoria (se pierde al reiniciar), pero no hay riesgo de duplicado porque la verificación por `uuid` en Odoo lo cubre. Con varias instancias de la API se cambiaría por Redis o una tabla sin tocar Application.

**Código.** `backend/src/PosOdoo.Application/UseCases/RegisterSale/RegisterSaleInteractor.cs`, `Idempotency/IIdempotencyStore.cs`, `PosOdoo.Infrastructure/Idempotency/InMemoryIdempotencyStore.cs`, `frontend/src/application/usecases/checkoutSale.js`.

**Prueba.** **P06** `P06_Una_peticion_repetida_no_crea_otra_venta`, `P06_Tras_un_timeout_el_reintento_recupera_la_venta_sin_duplicarla`, `P06_La_misma_clave_con_otra_venta_se_rechaza`; **P05** `P05_No_declara_exito_si_Odoo_no_responde_a_tiempo`; frontend `checkoutSale.test.js`. Real: `docs/evidencias/api-dotnet/07` (201) y `08` (200, `replayed: true`, misma orden).

---

## D4. Quién puede entrar al POS y qué puede ver cada uno

**Problema.** Solo debe entrar a la caja quien tenga una cuenta creada por el administrador; cada venta debe quedar a nombre de quien la hizo; el cajero no debe ver las ventas de otros, el administrador sí. Si la API tuviera su propia tabla de usuarios habría dos lugares donde dar de alta y de baja personas, y Odoo no sabría quién vendió.

**Alternativas.**

| Alternativa | Ventaja | Desventaja |
|---|---|---|
| Usuarios propios en la API (tabla o configuración) | Independiente de Odoo | Duplica cuentas; desactivar a alguien en Odoo no lo saca del POS; la venta en Odoo no tiene cajero real |
| Que el frontend llame a Odoo con la sesión del cajero | Sin backend de identidad | Viola la arquitectura (el navegador hablaría con Odoo) y expone Odoo |
| **Odoo como directorio de identidad + autorización por roles en la API** | Una sola fuente de cuentas y roles; todo se refleja en Odoo | La API depende de Odoo para el login |

**Solución.** Puerto **`IUserDirectory`** (Application) con su adaptador **`OdooUserDirectory`** (Infrastructure), otra aplicación del patrón **Gateway/Adapter**: valida usuario y contraseña con `/web/session/authenticate` y obtiene el rol con `res.users.has_group` (*Punto de venta / Usuario* → **Cajero**, *Administrador* → **Administrador**). El rol viaja en el JWT (*claims-based authorization*) y los casos de uso lo consultan mediante el puerto **`ICurrentUser`** (como `IUserService` en NorthWind), así la regla "un cajero solo ve sus ventas" vive en **Application** y se prueba sin HTTP. La venta se envía a Odoo con `user_id` = cajero autenticado. La API sigue usando la API key de un **usuario de integración** (no la del administrador), como pide la sección 13.

**Consecuencias.** + El administrador gestiona todo desde Odoo: crear, cambiar de rol o desactivar a un cajero tiene efecto inmediato en el próximo login. + Cada venta en Odoo muestra el cajero real. + La seguridad está en la API: el frontend solo oculta opciones. − Un JWT ya emitido sigue siendo válido hasta que vence (8 h), aunque el usuario se desactive; se mitigaría con tokens más cortos o verificando el estado en cada operación.

**Código.** `PosOdoo.Application/Security/*`, `UseCases/Login`, `UseCases/SearchSales`, `UseCases/GetSaleDetail`, `PosOdoo.Infrastructure/Odoo/OdooUserDirectory.cs`, `PosOdoo.WebApi/Security/*`.

**Prueba.** `RoleTests` (login por rol, cuenta sin rol de POS → 403, contraseña incorrecta → 401, cajero solo sus ventas, cajero → 403 en venta ajena, solo el administrador lista cajeros). Real: `docs/evidencias/api-dotnet/18` a `23`.

---

## D5. Responder en menos de 1 segundo con 1 millón de registros por tabla

**Problema.** Con 1 millón de productos, clientes y ventas en Odoo, la búsqueda del catálogo tardaba de 1,3 a 2 s. El dominio
`nombre OR código OR código de barras` mezcla dos tablas (`product_template` y `product_product`) y PostgreSQL no puede usar
índices para un OR así: recorre todo. Lo mismo pasaba al filtrar ventas por `partner_id.name`.

**Alternativas.** (a) Copiar los datos a una base propia de la API: duplica registros empresariales y lo prohíbe el enunciado.
(b) Caché en memoria del catálogo: no escala a un millón y queda desactualizado frente a Odoo. (c) Leer PostgreSQL directo
desde .NET: prohibido (sección 14). (d) **Consultas que puedan usar índices**, sin salir de JSON-2.

**Solución elegida.** (d), en el adaptador `OdooPosGateway` (Infrastructure): la búsqueda por nombre (índice trigram que trae
Odoo) y la búsqueda por código / código de barras se hacen en **dos consultas paralelas** y se unen. El texto del historial se
resuelve en dos pasos (primero hasta 100 clientes que coinciden y luego sus ventas). Sin texto se ordena por código, que
tiene índice. La paginación y el conteo los hace Odoo. `carga_masiva.py` agrega índices para los filtros del historial
(`config_id + user_id/state + date_order`) e índices trigram en el número de orden y en el nombre y la identificación
del cliente. Los filtros de cliente van como dominio relacional (`partner_id.name`, `partner_id.vat`) para que se combinen
bien con los demás filtros; con un nombre muy común el conteo se limita a 10 000. PostgreSQL recibe más memoria y
`pg_prewarm` en `docker-compose.yml`. Es una decisión de
**Infrastructure**: los casos de uso y el frontend no cambian si mañana se usa otro mecanismo (otra vez el Gateway de D1).

**Consecuencias.** Peor caso medido: 590 ms (`docs/evidencias/rendimiento.md`). Con 1 o 2 caracteres solo se busca el valor
exacto, y con un nombre de cliente muy común el historial muestra "Más de 10.000 ventas" en lugar del número exacto.

**Código.** `PosOdoo.Infrastructure/Odoo/OdooPosGateway.cs` (`SearchProducts`, `SearchSales`, `TextFilter`),
`odoo/setup/carga_masiva.py`, `odoo/docker-compose.yml`. **Prueba.** `scripts/medir-rendimiento.ps1`, `FilterTests`.

---

## D6. Bloquear usuarios desde Odoo aunque ya tengan sesión

**Problema.** El JWT dura 8 horas. Si el administrador archiva a un cajero en Odoo, el token sigue siendo válido y el cajero
seguiría vendiendo hasta 8 horas.

**Alternativas.** (a) Tokens de 5 minutos con renovación: más código en el frontend y el bloqueo igual tarda hasta 5 minutos.
(b) Lista negra de tokens en la API: hay que avisarle a la API, y quien bloquea es Odoo. (c) **Preguntar a Odoo** en cada
petición si la cuenta sigue activa y con el mismo rol, con una caché corta.

**Solución elegida.** (c). `AccountStatusChecker` (Application) usa el puerto `IUserDirectory.GetCurrentRole`, y
`AccountStatusMiddleware` (WebApi) lo ejecuta después de validar el JWT, guardando el resultado 15 s en `IMemoryCache`.
Si la cuenta está archivada o perdió el rol de POS, responde 401 con el motivo y el frontend vuelve al login mostrándolo.
Odoo sigue siendo el único dueño de los usuarios.

**Consecuencias.** El bloqueo tarda como máximo 15 s y cuesta una consulta a Odoo cada 15 s por usuario activo. Si Odoo no
responde, no se expulsa a nadie: la operación misma informará el error.

**Código.** `Application/Security/AccountStatusChecker.cs`, `WebApi/Security/AccountStatusMiddleware.cs`,
`Infrastructure/Odoo/OdooUserDirectory.cs`. **Prueba.** `AccountStatusTests`; probado también contra Odoo 20 real
(archivar → 401 en ≤ 15 s → no puede volver a entrar → desarchivar → entra).

---

## D7. Las mismas validaciones en el navegador y en la API

**Problema.** El profesor pide validaciones como las de NorthWind: que no se pueda escribir lo que no corresponde, que el
mensaje salga en español debajo de cada campo y que una venta con datos inválidos (por ejemplo, cantidad 0) no se guarde.
Validar solo en el navegador no basta: la API se puede llamar sin el frontend.

**Alternativas.** (a) Validar en cada componente con `if`: mensajes repetidos y distintos en cada pantalla. (b) Una librería
de formularios: otra dependencia y otra forma de trabajar distinta a la de clase. (c) **Un motor pequeño de reglas** con la
misma forma que `AbstractModelValidator` / `IModelValidatorHub` de NorthWind, más filtros de entrada como `data-filter`.

**Solución elegida.** (c). `frontend/src/validation/ModelValidator.js` (reglas encadenadas, colecciones, `stopOnFirstFailure`,
hub con `ValidationConstraint`), validadores por formulario (`loginValidator`, `saleValidator`), mensajes centralizados en
`src/resources/messages.js`, `useModelValidation` (errores del campo modificado al tipear y todos al guardar) e
`inputFilters.js` (quita caracteres mientras se escribe). En la API, `TextRules.cs` y `RegisterSaleValidator.cs` repiten las
reglas con los mismos mensajes.

**Consecuencias.** Una regla nueva se escribe dos veces (JavaScript y C#); a cambio, las dos están probadas
(`validation.test.js`, `ValidationRulesTests`). El navegador avisa de inmediato y la API nunca confía en él.

---

## D8. PDF de la venta generado en la API

**Problema.** Hay que poder ver, descargar e imprimir el comprobante de una venta, con los datos que quedaron en Odoo.

**Alternativas.** (a) Reporte de Odoo: su método de impresión es privado y no se expone por JSON-2. (b) Generarlo en el
navegador: el frontend tendría que reconstruir datos que ya tiene el backend. (c) **Generarlo en la API** detrás de un puerto,
como `IInvoicePdfGenerator` de NorthWind.

**Solución elegida.** (c). Puerto `ISalePdfGenerator` (Application) y adaptador `SalePdfGenerator` (Infrastructure) con un
escritor de PDF propio y pequeño (Helvetica estándar, A4, varias páginas), sin paquetes externos. El caso de uso
`GetSalePdf` reutiliza la regla de acceso del detalle (`SaleAccess`): un cajero solo descarga sus propias ventas.

**Consecuencias.** Cambiar a QuestPDF u otra librería solo toca Infrastructure. Es un comprobante, no la factura electrónica del SRI.

---

## Otras decisiones menores

| Decisión | Categoría | Motivo |
|---|---|---|
| Interactor + puertos de entrada/salida + Presenter | Clean Architecture | Igual que NorthWind: el controlador no contiene reglas (CA-02). |
| `ProblemDetails` único (`PosExceptionHandler`) | Práctica / patrón Exception Translator | Errores consistentes (RNF-08) sin trazas internas. |
| Redondeo por línea (`Money.Round`) | Regla de dominio | Coincide con Odoo (*round per line*): 25,00 + 3,75 = 28,75 en ambos. |
| `Cart` inmutable en el frontend | Práctica | Encaja con el estado de React y se prueba sin DOM (P07). |
| Proxy de Vite para `/api` | Configuración | Un solo origen en el navegador; sin CORS y sin exponer Odoo, también con dos computadoras. |
| Versión publicada: la API sirve el frontend (`wwwroot`) | Despliegue | Un solo puerto (5080) y un solo origen; la otra PC solo necesita un navegador y la IP. |
| Control segmentado reutilizable (`SegmentedControl`) | Componente de presentación | Un solo componente para categorías, estados y periodos; filtra al instante, sin botón Buscar. |
| `CustomerIdentification` (cédula, RUC, pasaporte) | Objeto de valor (DDD) | La regla de Ecuador (módulo 10 y 11) vive en el dominio, no en el formulario; el frontend repite la validación solo para avisar antes. |
| `SalePayment` (efectivo recibido y cambio) | Objeto de valor (DDD) | El cambio se calcula sobre el total final ya con descuento; en Odoo se envía como `amount_return` negativo, igual que el POS web (verificado). |
| Consumidor Final por defecto | Regla de negocio (Ecuador) | Se usa el cliente de la localización (RUC 9999999999999); un cliente identificado se busca y, si no existe, se crea en Odoo. |
