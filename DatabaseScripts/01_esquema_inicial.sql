-- =============================================
-- Base de Datos: ArtesanalMarketplace
-- Motor: Microsoft SQL Server 2022
-- =============================================

IF DB_ID('ArtesanalMarketplace') IS NULL
BEGIN
    CREATE DATABASE ArtesanalMarketplace;
END
GO

USE ArtesanalMarketplace;
GO

-- 1. TABLAS DEL MODELO RELACIONAL
-- =============================================

IF OBJECT_ID('dbo.DetallesOrden', 'U') IS NOT NULL DROP TABLE dbo.DetallesOrden;
IF OBJECT_ID('dbo.Pedidos', 'U') IS NOT NULL DROP TABLE dbo.Pedidos;
IF OBJECT_ID('dbo.Productos', 'U') IS NOT NULL DROP TABLE dbo.Productos;
IF OBJECT_ID('dbo.Categorias', 'U') IS NOT NULL DROP TABLE dbo.Categorias;
IF OBJECT_ID('dbo.RefreshTokens', 'U') IS NOT NULL DROP TABLE dbo.RefreshTokens;
IF OBJECT_ID('dbo.Usuarios', 'U') IS NOT NULL DROP TABLE dbo.Usuarios;
IF OBJECT_ID('dbo.Roles', 'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles (
    IdRol INT IDENTITY(1,1) PRIMARY KEY,
    NombreRol NVARCHAR(30) NOT NULL UNIQUE
);

CREATE TABLE dbo.Usuarios (
    IdUsuario INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(100) NOT NULL,
    Correo NVARCHAR(120) NOT NULL UNIQUE,
    PasswordHash NVARCHAR(255) NOT NULL,
    IdRol INT NOT NULL FOREIGN KEY REFERENCES dbo.Roles(IdRol),
    Activo BIT NOT NULL DEFAULT 1,
    FechaRegistro DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.RefreshTokens (
    IdRefreshToken INT IDENTITY(1,1) PRIMARY KEY,
    IdUsuario INT NOT NULL FOREIGN KEY REFERENCES dbo.Usuarios(IdUsuario),
    Token NVARCHAR(128) NOT NULL UNIQUE,
    ExpiraUtc DATETIME2 NOT NULL,
    Revocado BIT NOT NULL DEFAULT 0,
    CreadoUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Categorias (
    IdCategoria INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(80) NOT NULL UNIQUE,
    Descripcion NVARCHAR(250) NULL
);

CREATE TABLE dbo.Productos (
    IdProducto INT IDENTITY(1,1) PRIMARY KEY,
    Nombre NVARCHAR(120) NOT NULL,
    Descripcion NVARCHAR(500) NULL,
    Precio DECIMAL(18,2) NOT NULL CHECK (Precio > 0),
    Stock INT NOT NULL DEFAULT 0 CHECK (Stock >= 0),
    ImagenUrl NVARCHAR(350) NULL,
    Activo BIT NOT NULL DEFAULT 1,
    IdCategoria INT NOT NULL FOREIGN KEY REFERENCES dbo.Categorias(IdCategoria),
    IdVendedor INT NOT NULL FOREIGN KEY REFERENCES dbo.Usuarios(IdUsuario),
    FechaCreacion DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE dbo.Pedidos (
    IdPedido INT IDENTITY(1,1) PRIMARY KEY,
    IdCliente INT NOT NULL FOREIGN KEY REFERENCES dbo.Usuarios(IdUsuario),
    DireccionEnvio NVARCHAR(250) NOT NULL,
    Latitud DECIMAL(9,6) NULL,
    Longitud DECIMAL(9,6) NULL,
    Fecha DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    Estado NVARCHAR(20) NOT NULL DEFAULT 'Pendiente', -- Pendiente, Pagado, Fallido
    Total DECIMAL(18,2) NOT NULL,
    ReferenciaPago NVARCHAR(100) NULL,
    UrlPago NVARCHAR(300) NULL
);

CREATE TABLE dbo.DetallesOrden (
    IdDetalle INT IDENTITY(1,1) PRIMARY KEY,
    IdPedido INT NOT NULL FOREIGN KEY REFERENCES dbo.Pedidos(IdPedido),
    IdProducto INT NOT NULL FOREIGN KEY REFERENCES dbo.Productos(IdProducto),
    Cantidad INT NOT NULL CHECK (Cantidad > 0),
    PrecioUnitario DECIMAL(18,2) NOT NULL
);
GO

-- 2. DATOS SEMILLA (SEEDING)
-- =============================================

INSERT INTO dbo.Roles (NombreRol) VALUES
('Cliente'),
('Vendedor'),
('Administrador');

INSERT INTO dbo.Categorias (Nombre, Descripcion) VALUES
(N'Alfarería', N'Piezas elaboradas a mano en barro negro, talavera y cerámica tradicional.'),
(N'Textiles', N'Rebozos, huipiles, tapetes y prendas tejidas en telar de pedal o cintura.'),
(N'Madera Tallada', N'Alebrijes, máscaras y figuras talladas en copal y cedro.'),
(N'Joyería Artesanal', N'Aretes, collares y pulseras en plata, chaquira y filigrana.'),
(N'Cestería', N'Canastas, sombreros y artículos tejidos en palma y fibras naturales.');
GO
