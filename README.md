# Artesanal Marketplace — Backend REST API

Backend REST en **ASP.NET Core (`net9.0`)** con persistencia en **SQL Server**, autenticación **JWT**, control de acceso basado en roles (**RBAC**), procedimientos almacenados transaccionales e integraciones externas mediante **`IHttpClientFactory`**.

## Arquitectura y Módulos
- **Autenticación (`/api/auth`):** Registro (`POST /register`), inicio de sesión (`POST /login`) y rotación de refresh tokens (`POST /refresh`) con contraseñas PBKDF2-SHA256.
- **Catálogo y Productos (`/api/categorias`, `/api/productos`):** Consulta pública con filtros por categoría y nombre, detalle por ID, alta/edición y desactivación lógica con validación de propietario (`Vendedor` dueño o `Administrador`).
- **Pedidos y Pagos (`/api/pedidos`, `/api/pagos`):** Creación atómica de órdenes mediante procedimiento almacenado `sp_CrearPedido` (bloqueo `UPDLOCK`, verificación de stock y cálculo de total en servidor), validación geográfica vía **Nominatim/OpenStreetMap** (`IHttpClientFactory`) y recepción de *webhook* firmado con HMAC-SHA256 (`POST /api/pagos/webhook`).
- **Panel Vendedor y Administración (`/api/vendedor`, `/api/admin`):** Reportes de ventas agregados por vendedor, listado de catálogo propio y gestión administrativa de usuarios por rol.
- **Formato uniforme:** Todos los endpoints responden con el envoltorio `GeneralResponse<T>` (`success`, `message`, `data`).

## Cómo ejecutar el proyecto

### Requisitos
- [.NET 9 SDK](https://dotnet.microsoft.com/) (o .NET 10 SDK con `RollForward` habilitado en el `.csproj`)
- **Docker** (recomendado para levantar SQL Server 2022) o una instancia local de **SQL Server**

### 1. Levantar SQL Server y crear la base de datos
```bash
docker compose up -d
```

Ejecuta en orden los scripts ubicados en `DatabaseScripts/`:
1. `DatabaseScripts/01_esquema_inicial.sql`
2. `DatabaseScripts/02_stored_procedures.sql`

*(Ejemplo rápido usando el contenedor Docker):*
```bash
docker cp DatabaseScripts/01_esquema_inicial.sql artesanal-sqlserver:/tmp/01.sql
docker cp DatabaseScripts/02_stored_procedures.sql artesanal-sqlserver:/tmp/02.sql
docker exec artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C -i /tmp/01.sql
docker exec artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C -i /tmp/02.sql
```

### 2. Configurar variables locales
Copia `.env.example` a `.env` si deseas personalizar la cadena de conexión o clave JWT (sin subir `.env` al repositorio).

### 3. Compilar y ejecutar la API
```bash
dotnet build
dotnet run
```

La API quedará escuchando en `http://localhost:5161` y la documentación interactiva **Swagger UI** estará disponible en:
- `http://localhost:5161/swagger`

### Cuentas demo precargadas (solo entorno de desarrollo)
Al arrancar por primera vez con la base vacía, `DatabaseSeeder` crea estas cuentas de prueba:
- **Cliente:** `cliente@artesanal.mx` / `Cliente123!`
- **Vendedor:** `vendedor@artesanal.mx` / `Vendedor123!`
- **Administrador:** `admin@artesanal.mx` / `Admin123!`
