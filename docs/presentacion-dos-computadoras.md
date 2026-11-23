# Presentación con dos computadoras

## Opción recomendada: versión publicada (la PC 2 solo necesita un navegador)

```
 PC 1 · SERVIDOR (Odoo + PostgreSQL + API .NET publicada con el frontend adentro)
   http://<IP de la PC 1>:5080   ◀── WiFi / hotspot / cable ──  PC 2, celular o cualquier navegador
```

1. Conectar las dos computadoras a la **misma red** (se recomienda el hotspot de un celular).
2. **PC 1**: abrir Docker Desktop y, en **PowerShell como administrador**:
   ```powershell
   cd $HOME\Documents\PosOdoo
   powershell -ExecutionPolicy Bypass -File .\scripts\publicar.ps1
   ```
   Al final muestra las direcciones, por ejemplo `http://192.168.43.20:5080`.
3. **PC 2**: abrir esa dirección en el navegador e iniciar sesión. No hay que instalar ni clonar nada.
4. Para apagarlo: `.\scripts\publicar.ps1 -Detener`.

No se usa dominio: se entra por la **IP** de la PC 1. Odoo (8069) y la API key **no** se exponen a la red; solo el puerto 5080.

---

## Opción en modo desarrollo (frontend con Vite en la PC 2)

```
 PC 1 · SERVIDOR                                  PC 2 · CAJA
 ┌──────────────────────────────┐                ┌──────────────────────────┐
 │ Odoo 20 + PostgreSQL (Docker)│                │ Frontend React (Vite)    │
 │ API .NET  :5080  ◀───────────┼── WiFi/hotspot─┼── /api (proxy de Vite)   │
 └──────────────────────────────┘                │ Navegador → localhost:5173│
                                                 └──────────────────────────┘
```

- El navegador de la PC 2 **solo** habla con su Vite; Vite reenvía `/api` a la PC 1.
- La API key de Odoo y Odoo mismo **nunca salen de la PC 1**.
- Se recomienda el **hotspot de un celular**: las redes de la universidad suelen bloquear el tráfico entre equipos.

## Antes del día (una sola vez)

| PC 1 (servidor) | PC 2 (caja) |
|---|---|
| Docker Desktop, .NET SDK 10, el repositorio, Odoo configurado (README §3) y secretos (`configurar-secretos.ps1`) | Node.js 20+ y el repositorio clonado (`git clone ...`) |

## El día de la presentación

1. **Conectar las dos computadoras a la misma red** (hotspot del celular).
2. **PC 1**: abrir Docker Desktop. Abrir **PowerShell como administrador** y ejecutar:
   ```powershell
   cd $HOME\Documents\PosOdoo
   .\scripts\preparar-servidor.ps1
   ```
   Anotar la IP que dice **"API responde"** (por ejemplo `192.168.43.20`).
3. **PC 1**: en Odoo (`http://localhost:8069`) comprobar que la caja esté **abierta** (Punto de venta → Abrir caja registradora).
4. **PC 2**: en PowerShell:
   ```powershell
   cd $HOME\Documents\PosOdoo
   .\scripts\preparar-caja.ps1 -ServidorIp 192.168.43.20
   ```
   Se abre el navegador en `http://localhost:5173`.
5. **PC 2**: iniciar sesión con una cuenta de Odoo (cajero o administrador) y vender. Mostrar en la **PC 1** la orden en Odoo (Punto de venta → Órdenes): cajero, cliente, pago y cambio.

## Si algo falla

| Síntoma | Causa probable | Solución |
|---|---|---|
| `preparar-caja` dice "No hay conexión" | Redes distintas, firewall o IP equivocada | Misma red; ejecutar `preparar-servidor.ps1` **como administrador**; usar la IP que dice "API responde" |
| La IP de la PC 1 cambió | El hotspot asignó otra | Volver a ejecutar `preparar-servidor.ps1` y `preparar-caja.ps1` con la IP nueva |
| "No hay una sesión de punto de venta abierta" | Caja cerrada | Abrir la caja en Odoo (PC 1) |
| "Sin conexión con el servidor" en la PC 2 | API detenida | En la PC 1: `.\scripts\iniciar-backend.ps1 -Red` |

Para volver a trabajar en una sola computadora: `.\scripts\restaurar-modo-local.ps1` y `.\scripts\iniciar-backend.ps1` (sin `-Red`).
