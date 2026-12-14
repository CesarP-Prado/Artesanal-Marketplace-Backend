<div align="center">

# ⚙️ Mercado Artesanal — Backend REST API (v2.0)

**API REST en ASP.NET Core 9 con SQL Server 2022, 27 procedimientos almacenados transaccionales, JWT/RBAC, Webhook HMAC-SHA256 e integración geográfica con OpenStreetMap.**

[![.NET 9](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![SQL Server 2022](https://img.shields.io/badge/SQL_Server-2022-CC2927?style=for-the-badge&logo=microsoftsqlserver&logoColor=white)](https://www.microsoft.com/sql-server)
[![JWT + RBAC](https://img.shields.io/badge/Auth-JWT_%2B_RBAC-014F83?style=for-the-badge&logo=jsonwebtokens&logoColor=white)](https://jwt.io/)
[![Swagger OpenAPI](https://img.shields.io/badge/Swagger-OpenAPI_3.0-85EA2D?style=for-the-badge&logo=swagger&logoColor=black)](https://swagger.io/)
[![CI Build](https://img.shields.io/badge/GitHub_Actions-CI_Ready-2088FF?style=for-the-badge&logo=githubactions&logoColor=white)](.github/workflows/ci.yml)

[🌐 Tienda Frontend (.io)](https://cesarp-prado.github.io/Artesanal-Marketplace/) · [🎭 Presentación Interactiva](https://cesarp-prado.github.io/Artesanal-Marketplace/presentacion/) · [🖥️ Repo Frontend](https://github.com/CesarP-Prado/Artesanal-Marketplace)

</div>

---

## 🏗️ Arquitectura General

```mermaid
flowchart TB
    FE["🌐 Frontend (.io o localhost:5500)<br/>+ Swagger UI (:5161/swagger)"] --> API["🚀 ASP.NET Core 9 API<br/>Controllers + JWT + GeneralResponse"]
    API --> REPO["📦 Repositorios ADO.NET<br/>(Auth, Product, Order, Seeder)"]
    API --> EXT["🔌 Services (IHttpClientFactory)"]
    REPO --> DB[("🗄️ SQL Server 2022<br/>27 Stored Procedures + UPDLOCK ACID")]
    EXT --> OSM["🗺️ Nominatim / OpenStreetMap<br/>(Validación de direcciones)"]
    EXT --> PAY["💳 Pasarela Webhook<br/>(Firma HMAC-SHA256)"]
```

### Características clave
- **Contrato uniforme `GeneralResponse<T>`** en respuestas exitosas, errores de validación, `401 Unauthorized`, `403 Forbidden` y excepciones globales (`500`).
- **Seguridad robusta:** contraseñas con **PBKDF2-SHA256** + sal aleatoria, **JWT** firmados, rotación de **Refresh Tokens** y autorización **RBAC** (`Cliente`, `Vendedor`, `Administrador`).
- **Transacciones ACID:** `sp_CrearPedido` aplica bloqueo optimizado (`UPDLOCK`) por producto para impedir sobreventa de inventario.
- **Clientes HTTP nombrados (`IHttpClientFactory`):** pool reutilizable para **Nominatim/OpenStreetMap**, simulación de pasarela de pagos y alertas desacopladas.
- **Semilla automática (`DatabaseSeeder`):** al arrancar con la base vacía crea 8 usuarios, 4 talleres artesanales, 14 productos multi-imagen, reseñas, preguntas y pedidos de ejemplo.

---

## 📋 Requisitos Previos

| Herramienta | Uso |
| :--- | :--- |
| **[.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)** | Compilar y ejecutar la API REST |
| **[Docker Desktop](https://www.docker.com/products/docker-desktop/)** *(Opción A)* | Levantar SQL Server 2022 en 1 comando con `docker-compose.yml` |
| **SQL Server 2022 + SSMS / `sqlcmd`** *(Opción B)* | Alternativa si ya tienes SQL Server instalado nativamente en Windows |
| **[Frontend](https://github.com/CesarP-Prado/Artesanal-Marketplace)** *(Opcional)* | Puedes usar la web pública `.io` o servir el repo frontend en `:5500` |

---

## 🚀 Instalación y Arranque Local (Paso a Paso)

### 1. Clonar el repositorio y revisar configuración
```bash
git clone https://github.com/CesarP-Prado/Artesanal-Marketplace-Backend.git
cd Artesanal-Marketplace-Backend
```
Si deseas usar variables de entorno personalizadas (opcional, `appsettings.json` ya trae valores listos para desarrollo local):
```bash
cp .env.example .env
```

### 2. Preparar SQL Server 2022

#### Opción A — Docker Compose (Recomendada)
```bash
docker compose up -d
```
Espera ~10 segundos a que el contenedor `artesanal-sqlserver` termine de iniciar y ejecuta los scripts de esquema y procedimientos almacenados:

**En PowerShell (Windows):**
```powershell
Get-Content DatabaseScripts/01_esquema_inicial.sql -Raw | docker exec -i artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C
Get-Content DatabaseScripts/02_stored_procedures.sql -Raw | docker exec -i artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C
```

**En Bash (Linux / macOS / Git Bash):**
```bash
cat DatabaseScripts/01_esquema_inicial.sql | docker exec -i artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C
cat DatabaseScripts/02_stored_procedures.sql | docker exec -i artesanal-sqlserver /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -P "Artesanal2026!" -C
```

#### Opción B — SQL Server instalado localmente en Windows
1. Abre **SQL Server Management Studio (SSMS)** o `sqlcmd` conectado a `localhost,1433` (ajusta `ConnectionStrings:DefaultConnection` en `appsettings.json` si tu instancia o credenciales cambian).
2. Ejecuta en orden:
   1. [`DatabaseScripts/01_esquema_inicial.sql`](DatabaseScripts/01_esquema_inicial.sql) (crea la BD `ArtesanalMarketplace` y tablas).
   2. [`DatabaseScripts/02_stored_procedures.sql`](DatabaseScripts/02_stored_procedures.sql) (crea los 27 procedimientos almacenados).

### 3. Compilar y ejecutar la API
```bash
dotnet restore
dotnet build
dotnet run
```
- La API escuchará en **`http://localhost:5161`**.
- **Swagger UI** estará disponible en **`http://localhost:5161/swagger`**.
- El archivo [`requests.http`](requests.http) incluye peticiones listas para probar endpoints desde VS Code o Rider.

---

## 🌐 Conectar con el Frontend (`.io` en GitHub Pages o Local)

Una vez que `dotnet run` esté corriendo en `http://localhost:5161`:

### Desde la página pública en GitHub Pages (`.io`)
1. Abre [`https://cesarp-prado.github.io/Artesanal-Marketplace/`](https://cesarp-prado.github.io/Artesanal-Marketplace/) en **Chrome** o **Edge**.
2. En la barra superior derecha pulsa el botón **`API`** (junto a `Cambiar modo`).
3. En el modal **Conexión Backend / Modo Demo**:
   - Deja **`http://localhost:5161`** como URL base.
   - Haz clic en **`⚡ Probar conexión`** para comprobar la respuesta en vivo (`HTTP 200`).
   - Verifica que **Usar Modo Demo local** quede desmarcado y pulsa **`Aplicar configuración`**.

### O levantando ambos repos en local
```bash
# En otra terminal, dentro del repo Frontend:
git clone https://github.com/CesarP-Prado/Artesanal-Marketplace.git
cd Artesanal-Marketplace
python -m http.server 5500
```
Abre `http://localhost:5500/` (desactiva el Modo Demo automáticamente al detectar `localhost`) y `http://localhost:5500/presentacion/` para la guía interactiva.

---

## 🔌 Módulos y Endpoints Principales

| Módulo | Endpoints clave | Acceso |
| :--- | :--- | :--- |
| **Autenticación (`/api/auth`)** | `POST /register`, `POST /login`, `POST /refresh` | Público |
| **Catálogo (`/api/categorias`, `/api/productos`)** | `GET /api/categorias`, `GET /api/productos?categoriaId=&nombre=&orden=`, `GET /api/productos/{id}` | Público |
| **Gestión Productos (`/api/productos`)** | `POST /`, `PUT /{id}`, `DELETE /{id}` | `Vendedor` dueño / `Admin` |
| **Reseñas y Q&A (`/api/productos`)** | `POST /{id}/resenas`, `POST /{id}/preguntas`, `POST /preguntas/{idPregunta}/responder` | Autenticado / `Vendedor` |
| **Tiendas (`/api/tiendas`)** | `GET /api/tiendas/{idVendedor}` | Público |
| **Favoritos y Cuenta (`/api/favoritos`, `/api/cuenta`)** | `GET/POST/DELETE /api/favoritos`, `/api/cuenta/direcciones`, `/api/cuenta/tarjetas` | Autenticado |
| **Pedidos y Pagos (`/api/pedidos`, `/api/pagos`)** | `POST /api/pedidos`, `GET /api/pedidos/mis-pedidos`, `POST /api/pagos/simular-checkout`, `POST /api/pagos/webhook` (`X-Webhook-Signature`) | Autenticado / HMAC |
| **Vendedor y Admin (`/api/vendedor`, `/api/admin`)** | `GET /api/vendedor/ventas`, `GET /api/vendedor/pedidos`, `PATCH /api/vendedor/pedidos/{id}/estado-envio`, `GET /api/admin/usuarios` | `Vendedor` / `Administrador` |

---

## 🔑 Usuarios Iniciales (Semilla Automática)

| Rol | Correo | Contraseña |
| :--- | :--- | :--- |
| **Administrador** | `admin@artesanal.mx` | `Admin123!` |
| **Vendedor (Oaxaca)** | `vendedor@artesanal.mx` | `Vendedor123!` |
| **Vendedor (Chiapas)** | `textiles@artesanal.mx` | `Vendedor123!` |
| **Vendedor (Taxco)** | `plateria@artesanal.mx` | `Vendedor123!` |
| **Vendedor (Michoacán)** | `palma@artesanal.mx` | `Vendedor123!` |
| **Cliente** | `cliente@artesanal.mx` | `Cliente123!` |

*(Cupones soportados en órdenes: `ARTESANO10` y `BIENVENIDO15`).*

---

## 📁 Estructura del Repositorio

```text
Artesanal-Marketplace-Backend/
├── .github/workflows/ci.yml        # CI: dotnet restore & build --configuration Release
├── Controllers/                    # 10 controladores REST por dominio
├── Database/                       # Factoría SQL, repositorios ADO.NET y DatabaseSeeder
├── DatabaseScripts/
│   ├── 01_esquema_inicial.sql      # Tablas, PK/FK e índices
│   └── 02_stored_procedures.sql    # 27 procedimientos almacenados
├── Models/                         # DTOs y envoltorio GeneralResponse<T>
├── Properties/launchSettings.json  # Perfil HTTP local en puerto 5161
├── Security/                       # JwtTokenGenerator y PasswordHasher (PBKDF2)
├── Services/                       # Nominatim/OpenStreetMap, Webhook y Notificaciones
├── appsettings.json
├── docker-compose.yml              # Contenedor SQL Server 2022 Developer
├── Program.cs
├── requests.http
└── README.md
```

---

## 🔄 Integración Continua (GitHub Actions)

El workflow [`.github/workflows/ci.yml`](.github/workflows/ci.yml) valida automáticamente `dotnet restore` y `dotnet build --configuration Release` en cada `push` o *Pull Request* hacia `main`.
