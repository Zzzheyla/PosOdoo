# POS integrado con Odoo 20 Community

Proyecto integrador de Patrones de Software, Universidad Técnica de Ambato (FISEI).

Flujo: Frontend → API REST ASP.NET Core (Clean Architecture) → Odoo 20 Community (JSON-2).

## Estructura

| Carpeta | Contenido |
|---|---|
| `backend/` | API ASP.NET Core: Domain, Application, Infrastructure, Presentation y pruebas |
| `frontend/` | Aplicación web con Clean Architecture |
| `odoo/` | Docker Compose de Odoo 20 y PostgreSQL |
| `docs/` | Decisiones de diseño y evidencias de integración |

## Levantar Odoo

```powershell
cd odoo
copy .env.example .env   # y cambiar la contraseña
docker compose up -d
docker compose ps
```

Odoo queda en http://localhost:8069 y la documentación de la API en http://localhost:8069/doc.

> Las claves (contraseña de PostgreSQL, API key de Odoo) nunca se suben al repositorio.
