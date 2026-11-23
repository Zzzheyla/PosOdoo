# Rendimiento de la API con datos masivos en Odoo

- Fecha: 2026-11-23 15:26 · Equipo: HP · API: http://localhost:5080
- Ventas registradas en Odoo: 1.000.003
- Cada consulta se ejecutó 3 veces; se informa el **peor** tiempo, medido desde el cliente (incluye API .NET + Odoo + PostgreSQL).
- Peor tiempo: 283 ms. Consultas sobre 1000 ms o con error: 0 de 22.

| Consulta | Ruta | Peor (ms) | Registros | Resultado |
|---|---|---:|---:|---|
| Catálogo inicial | `/api/products` | 127 | 50 | OK |
| Categorías del POS | `/api/products/categories` | 31 | 5 | OK |
| Filtro por categoría | `/api/products?categoryId=1` | 96 | 50 | OK |
| Buscar 'cua' (al tipear) | `/api/products?search=cua` | 178 | 50 | OK |
| Buscar 'Cuaderno' | `/api/products?search=Cuaderno` | 283 | 50 | OK |
| Buscar 'Norma' | `/api/products?search=Norma` | 256 | 50 | OK |
| Buscar 'Cuaderno Norma' | `/api/products?search=Cuaderno%20Norma` | 99 | 50 | OK |
| Buscar código CM-0500000 | `/api/products?search=CM-0500000` | 60 | 1 | OK |
| Buscar código de barras 7790999999 | `/api/products?search=7790999999` | 54 | 1 | OK |
| Categoría + texto | `/api/products?categoryId=4&search=Norma` | 245 | 50 | OK |
| Cliente por pasaporte PCM0999999 | `/api/customers/PCM0999999` | 33 | 1 | OK |
| Historial página 1 | `/api/sales?page=1&pageSize=10` | 86 | 1.000.003 | OK |
| Historial página 50 000 | `/api/sales?page=50000&pageSize=10` | 159 | 1.000.003 | OK |
| Historial: canceladas | `/api/sales?pageSize=10&state=cancel` | 70 | 166.666 | OK |
| Historial: hoy | `/api/sales?pageSize=10&from=2026-11-23T05:00:00Z` | 36 | 1.792 | OK |
| Historial: 30 días + facturadas | `/api/sales?pageSize=10&state=invoiced&from=2026-10-25T05:00:00Z` | 41 | 13.769 | OK |
| Historial: N.º de orden 'CM/0000123' | `/api/sales?pageSize=10&number=CM%2F0000123` | 43 | 1 | OK |
| Historial: cliente 'Cliente 0000123' | `/api/sales?pageSize=10&customer=Cliente%200000123` | 89 | 1 | OK |
| Historial: cliente 'Cliente' (común) | `/api/sales?pageSize=10&customer=Cliente` | 55 | > 10.000 | OK |
| Historial: identificación PCM000012 | `/api/sales?pageSize=10&identification=PCM000012` | 46 | 7 | OK |
| Historial: N.º + cliente combinados | `/api/sales?pageSize=10&number=CM%2F000012&customer=Cliente` | 46 | 6 | OK |
| Detalle de una venta | `/api/sales/500000` | 85 | 1 | OK |
