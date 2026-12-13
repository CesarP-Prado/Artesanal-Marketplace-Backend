# Artesanal Marketplace — Backend REST API (v2.0)

Backend REST en **ASP.NET Core (`net9.0`)** con persistencia en **SQL Server 2022**, autenticación **JWT**, control de acceso basado en roles (**RBAC**), procedimientos almacenados transaccionales e integraciones externas mediante **`IHttpClientFactory`**.

## Módulos y Endpoints principales
- **Autenticación (`/api/auth`):** `POST /register`, `POST /login`, `POST /refresh` (PBKDF2-SHA256 + rotación de refresh tokens).
- **Catálogo, Galería, Reseñas y Q&A (`/api/categorias`, `/api/productos`):**
  - `GET /api/productos?categoriaId=&nombre=&orden=` (ordenamiento por precio y calificación).
  - `GET /api/productos/{id}` (ficha completa con galería `ProductoImagenes`, `Resenas` y `PreguntasProducto`).
  - `POST/PUT/DELETE /api/productos` (`Vendedor` dueño o `Administrador`).
  - `POST /api/productos/{id}/resenas`, `POST /api/productos/{id}/preguntas`, `POST /api/productos/preguntas/{idPregunta}/responder`.
- **Tiendas Públicas, Favoritos y Cuenta (`/api/tiendas`, `/api/favoritos`, `/api/cuenta`):**
  - `GET /api/tiendas/{idVendedor}` (perfil público del taller artesanal y reputación).
  - `GET/POST/DELETE /api/favoritos` (lista de deseos).
  - `GET/POST/DELETE /api/cuenta/direcciones` y `/api/cuenta/tarjetas` (direcciones geolocalizadas y tarjetas enmascaradas).
- **Pedidos, Pagos y Reportes (`/api/pedidos`, `/api/pagos`, `/api/vendedor`, `/api/admin`):**
  - `POST /api/pedidos` (descuento transaccional ACID vía `sp_CrearPedido`, validación geográfica con **Nominatim/OpenStreetMap** vía `IHttpClientFactory`, soporte para cupones `ARTESANO10` / `BIENVENIDO15`).
  - `POST /api/pagos/webhook` (validación `X-Webhook-Signature` HMAC-SHA256) y `POST /api/pagos/simular-checkout`.
  - `GET /api/vendedor/ventas`, `GET /api/vendedor/pedidos`, `PATCH /api/vendedor/pedidos/{idPedido}/estado-envio` y `GET /api/admin/usuarios`.

## Cómo ejecutar el proyecto
1. Levantar SQL Server 2022:
   ```bash
   docker compose up -d
   ```
2. Ejecutar los scripts `DatabaseScripts/01_esquema_inicial.sql` y `DatabaseScripts/02_stored_procedures.sql`.
3. Compilar y ejecutar:
   ```bash
   dotnet build
   dotnet run
   ```
4. Abrir Swagger UI en `http://localhost:5161/swagger`.

## Integración Continua (GitHub Actions)
Incluye `.github/workflows/ci.yml` para validar `dotnet restore` y `dotnet build --configuration Release` en cada push a `main`.
