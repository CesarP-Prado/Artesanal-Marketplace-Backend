USE ArtesanalMarketplace;
GO

-- =============================================
-- 1. AUTENTICACION Y USUARIOS
-- =============================================

DROP PROCEDURE IF EXISTS dbo.sp_RegistrarUsuario;
GO
CREATE PROCEDURE dbo.sp_RegistrarUsuario
    @Nombre NVARCHAR(100),
    @Correo NVARCHAR(120),
    @PasswordHash NVARCHAR(255),
    @Rol NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;

    IF @Rol NOT IN ('Cliente', 'Vendedor', 'Administrador')
    BEGIN
        SELECT 0 AS Success, N'El rol especificado no es válido.' AS Message;
        RETURN;
    END

    IF EXISTS (SELECT 1 FROM dbo.Usuarios WHERE Correo = @Correo)
    BEGIN
        SELECT 0 AS Success, N'Ya existe una cuenta registrada con ese correo.' AS Message;
        RETURN;
    END

    DECLARE @IdRol INT = (SELECT IdRol FROM dbo.Roles WHERE NombreRol = @Rol);

    INSERT INTO dbo.Usuarios (Nombre, Correo, PasswordHash, IdRol)
    VALUES (@Nombre, @Correo, @PasswordHash, @IdRol);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    SELECT
        1 AS Success,
        N'Usuario registrado exitosamente.' AS Message,
        u.IdUsuario,
        u.Nombre,
        u.Correo,
        r.NombreRol AS Rol
    FROM dbo.Usuarios u
    INNER JOIN dbo.Roles r ON u.IdRol = r.IdRol
    WHERE u.IdUsuario = @NewId;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ObtenerUsuarioPorCorreo;
GO
CREATE PROCEDURE dbo.sp_ObtenerUsuarioPorCorreo
    @Correo NVARCHAR(120)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.IdUsuario,
        u.Nombre,
        u.Correo,
        u.PasswordHash,
        u.Activo,
        r.NombreRol AS Rol
    FROM dbo.Usuarios u
    INNER JOIN dbo.Roles r ON u.IdRol = r.IdRol
    WHERE u.Correo = @Correo;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ObtenerUsuarioPorId;
GO
CREATE PROCEDURE dbo.sp_ObtenerUsuarioPorId
    @IdUsuario INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.IdUsuario,
        u.Nombre,
        u.Correo,
        u.Activo,
        r.NombreRol AS Rol
    FROM dbo.Usuarios u
    INNER JOIN dbo.Roles r ON u.IdRol = r.IdRol
    WHERE u.IdUsuario = @IdUsuario;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_GuardarRefreshToken;
GO
CREATE PROCEDURE dbo.sp_GuardarRefreshToken
    @IdUsuario INT,
    @Token NVARCHAR(128),
    @ExpiraUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;
    INSERT INTO dbo.RefreshTokens (IdUsuario, Token, ExpiraUtc)
    VALUES (@IdUsuario, @Token, @ExpiraUtc);
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ValidarYRotarRefreshToken;
GO
CREATE PROCEDURE dbo.sp_ValidarYRotarRefreshToken
    @TokenActual NVARCHAR(128),
    @NuevoToken NVARCHAR(128),
    @NuevaExpiracionUtc DATETIME2
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IdRefreshToken INT;
    DECLARE @IdUsuario INT;
    DECLARE @ExpiraUtc DATETIME2;
    DECLARE @Revocado BIT;

    SELECT
        @IdRefreshToken = IdRefreshToken,
        @IdUsuario = IdUsuario,
        @ExpiraUtc = ExpiraUtc,
        @Revocado = Revocado
    FROM dbo.RefreshTokens
    WHERE Token = @TokenActual;

    IF @IdRefreshToken IS NULL OR @Revocado = 1 OR @ExpiraUtc < SYSUTCDATETIME()
    BEGIN
        SELECT 0 AS Success, N'Refresh token inválido o expirado.' AS Message;
        RETURN;
    END

    UPDATE dbo.RefreshTokens SET Revocado = 1 WHERE IdRefreshToken = @IdRefreshToken;

    INSERT INTO dbo.RefreshTokens (IdUsuario, Token, ExpiraUtc)
    VALUES (@IdUsuario, @NuevoToken, @NuevaExpiracionUtc);

    SELECT
        1 AS Success,
        N'Token renovado correctamente.' AS Message,
        u.IdUsuario,
        u.Nombre,
        u.Correo,
        r.NombreRol AS Rol
    FROM dbo.Usuarios u
    INNER JOIN dbo.Roles r ON u.IdRol = r.IdRol
    WHERE u.IdUsuario = @IdUsuario AND u.Activo = 1;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ListarUsuariosAdmin;
GO
CREATE PROCEDURE dbo.sp_ListarUsuariosAdmin
    @Rol NVARCHAR(30) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        u.IdUsuario,
        u.Nombre,
        u.Correo,
        r.NombreRol AS Rol,
        u.Activo,
        u.FechaRegistro
    FROM dbo.Usuarios u
    INNER JOIN dbo.Roles r ON u.IdRol = r.IdRol
    WHERE (@Rol IS NULL OR @Rol = '' OR r.NombreRol = @Rol)
    ORDER BY u.IdUsuario ASC;
END;
GO

-- =============================================
-- 2. CATEGORIAS Y PRODUCTOS
-- =============================================

DROP PROCEDURE IF EXISTS dbo.sp_ListarCategorias;
GO
CREATE PROCEDURE dbo.sp_ListarCategorias
AS
BEGIN
    SET NOCOUNT ON;
    SELECT IdCategoria, Nombre, Descripcion
    FROM dbo.Categorias
    ORDER BY IdCategoria ASC;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ListarProductosActivos;
GO
CREATE PROCEDURE dbo.sp_ListarProductosActivos
    @IdCategoria INT = NULL,
    @Nombre NVARCHAR(120) = NULL,
    @IdVendedor INT = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.IdProducto,
        p.Nombre,
        p.Descripcion,
        p.Precio,
        p.Stock,
        p.ImagenUrl,
        p.Activo,
        p.IdCategoria,
        c.Nombre AS Categoria,
        p.IdVendedor,
        u.Nombre AS Vendedor,
        p.FechaCreacion
    FROM dbo.Productos p
    INNER JOIN dbo.Categorias c ON p.IdCategoria = c.IdCategoria
    INNER JOIN dbo.Usuarios u ON p.IdVendedor = u.IdUsuario
    WHERE p.Activo = 1
      AND (@IdCategoria IS NULL OR p.IdCategoria = @IdCategoria)
      AND (@Nombre IS NULL OR @Nombre = '' OR p.Nombre LIKE '%' + @Nombre + '%' OR p.Descripcion LIKE '%' + @Nombre + '%')
      AND (@IdVendedor IS NULL OR p.IdVendedor = @IdVendedor)
    ORDER BY p.IdProducto DESC;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ObtenerProductoPorId;
GO
CREATE PROCEDURE dbo.sp_ObtenerProductoPorId
    @IdProducto INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.IdProducto,
        p.Nombre,
        p.Descripcion,
        p.Precio,
        p.Stock,
        p.ImagenUrl,
        p.Activo,
        p.IdCategoria,
        c.Nombre AS Categoria,
        p.IdVendedor,
        u.Nombre AS Vendedor,
        p.FechaCreacion
    FROM dbo.Productos p
    INNER JOIN dbo.Categorias c ON p.IdCategoria = c.IdCategoria
    INNER JOIN dbo.Usuarios u ON p.IdVendedor = u.IdUsuario
    WHERE p.IdProducto = @IdProducto AND p.Activo = 1;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_CrearProducto;
GO
CREATE PROCEDURE dbo.sp_CrearProducto
    @Nombre NVARCHAR(120),
    @Descripcion NVARCHAR(500),
    @Precio DECIMAL(18,2),
    @Stock INT,
    @ImagenUrl NVARCHAR(350) = NULL,
    @IdCategoria INT,
    @IdVendedor INT
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE IdCategoria = @IdCategoria)
    BEGIN
        SELECT 0 AS Success, N'La categoría especificada no existe.' AS Message;
        RETURN;
    END

    IF @Precio <= 0 OR @Stock < 0
    BEGIN
        SELECT 0 AS Success, N'El precio debe ser mayor a cero y el stock no puede ser negativo.' AS Message;
        RETURN;
    END

    INSERT INTO dbo.Productos (Nombre, Descripcion, Precio, Stock, ImagenUrl, IdCategoria, IdVendedor)
    VALUES (@Nombre, @Descripcion, @Precio, @Stock, @ImagenUrl, @IdCategoria, @IdVendedor);

    DECLARE @NewId INT = SCOPE_IDENTITY();

    SELECT
        1 AS Success,
        N'Producto creado correctamente.' AS Message,
        p.IdProducto,
        p.Nombre,
        p.Descripcion,
        p.Precio,
        p.Stock,
        p.ImagenUrl,
        p.Activo,
        p.IdCategoria,
        c.Nombre AS Categoria,
        p.IdVendedor,
        u.Nombre AS Vendedor,
        p.FechaCreacion
    FROM dbo.Productos p
    INNER JOIN dbo.Categorias c ON p.IdCategoria = c.IdCategoria
    INNER JOIN dbo.Usuarios u ON p.IdVendedor = u.IdUsuario
    WHERE p.IdProducto = @NewId;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ActualizarProducto;
GO
CREATE PROCEDURE dbo.sp_ActualizarProducto
    @IdProducto INT,
    @Nombre NVARCHAR(120),
    @Descripcion NVARCHAR(500),
    @Precio DECIMAL(18,2),
    @Stock INT,
    @ImagenUrl NVARCHAR(350) = NULL,
    @IdCategoria INT,
    @IdUsuarioSolicitante INT,
    @EsAdmin BIT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IdVendedorActual INT;
    DECLARE @Activo BIT;

    SELECT @IdVendedorActual = IdVendedor, @Activo = Activo
    FROM dbo.Productos
    WHERE IdProducto = @IdProducto;

    IF @IdVendedorActual IS NULL OR @Activo = 0
    BEGIN
        SELECT 404 AS StatusCode, N'Producto no encontrado.' AS Message;
        RETURN;
    END

    IF @EsAdmin = 0 AND @IdVendedorActual <> @IdUsuarioSolicitante
    BEGIN
        SELECT 403 AS StatusCode, N'No tienes permisos para modificar un producto de otro vendedor.' AS Message;
        RETURN;
    END

    IF NOT EXISTS (SELECT 1 FROM dbo.Categorias WHERE IdCategoria = @IdCategoria)
    BEGIN
        SELECT 400 AS StatusCode, N'La categoría especificada no existe.' AS Message;
        RETURN;
    END

    IF @Precio <= 0 OR @Stock < 0
    BEGIN
        SELECT 400 AS StatusCode, N'El precio debe ser mayor a cero y el stock no negativo.' AS Message;
        RETURN;
    END

    UPDATE dbo.Productos
    SET Nombre = @Nombre,
        Descripcion = @Descripcion,
        Precio = @Precio,
        Stock = @Stock,
        ImagenUrl = @ImagenUrl,
        IdCategoria = @IdCategoria
    WHERE IdProducto = @IdProducto;

    SELECT
        200 AS StatusCode,
        N'Producto actualizado correctamente.' AS Message,
        p.IdProducto,
        p.Nombre,
        p.Descripcion,
        p.Precio,
        p.Stock,
        p.ImagenUrl,
        p.Activo,
        p.IdCategoria,
        c.Nombre AS Categoria,
        p.IdVendedor,
        u.Nombre AS Vendedor,
        p.FechaCreacion
    FROM dbo.Productos p
    INNER JOIN dbo.Categorias c ON p.IdCategoria = c.IdCategoria
    INNER JOIN dbo.Usuarios u ON p.IdVendedor = u.IdUsuario
    WHERE p.IdProducto = @IdProducto;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_DesactivarProducto;
GO
CREATE PROCEDURE dbo.sp_DesactivarProducto
    @IdProducto INT,
    @IdUsuarioSolicitante INT,
    @EsAdmin BIT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IdVendedorActual INT;
    DECLARE @Activo BIT;

    SELECT @IdVendedorActual = IdVendedor, @Activo = Activo
    FROM dbo.Productos
    WHERE IdProducto = @IdProducto;

    IF @IdVendedorActual IS NULL OR @Activo = 0
    BEGIN
        SELECT 404 AS StatusCode, N'Producto no encontrado o ya desactivado.' AS Message;
        RETURN;
    END

    IF @EsAdmin = 0 AND @IdVendedorActual <> @IdUsuarioSolicitante
    BEGIN
        SELECT 403 AS StatusCode, N'No tienes permisos para desactivar un producto de otro vendedor.' AS Message;
        RETURN;
    END

    UPDATE dbo.Productos SET Activo = 0 WHERE IdProducto = @IdProducto;
    SELECT 200 AS StatusCode, N'Producto desactivado lógicamente.' AS Message;
END;
GO

-- =============================================
-- 3. PEDIDOS TRANSACCIONALES Y REPORTES
-- =============================================

DROP PROCEDURE IF EXISTS dbo.sp_CrearPedido;
GO
CREATE PROCEDURE dbo.sp_CrearPedido
    @IdCliente INT,
    @DireccionEnvio NVARCHAR(250),
    @Latitud DECIMAL(9,6) = NULL,
    @Longitud DECIMAL(9,6) = NULL,
    @ItemsJson NVARCHAR(MAX)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @Items TABLE (
            IdProducto INT NOT NULL,
            Cantidad INT NOT NULL
        );

        INSERT INTO @Items (IdProducto, Cantidad)
        SELECT IdProducto, SUM(Cantidad)
        FROM OPENJSON(@ItemsJson)
        WITH (
            IdProducto INT '$.idProducto',
            Cantidad INT '$.cantidad'
        )
        GROUP BY IdProducto;

        IF NOT EXISTS (SELECT 1 FROM @Items)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 400 AS StatusCode, N'El pedido debe contener al menos un producto.' AS Message;
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM @Items WHERE Cantidad <= 0 OR IdProducto <= 0)
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 400 AS StatusCode, N'Las cantidades e identificadores de producto deben ser mayores a cero.' AS Message;
            RETURN;
        END

        -- Validar existencia y stock con bloqueo UPDLOCK para evitar condiciones de carrera
        DECLARE @ProductoFaltante NVARCHAR(150);
        DECLARE @StockDisponible INT;

        SELECT TOP 1
            @ProductoFaltante = ISNULL(p.Nombre, CONCAT('Id ', i.IdProducto)),
            @StockDisponible = ISNULL(p.Stock, 0)
        FROM @Items i
        LEFT JOIN dbo.Productos p WITH (UPDLOCK, ROWLOCK)
            ON p.IdProducto = i.IdProducto AND p.Activo = 1
        WHERE p.IdProducto IS NULL OR p.Stock < i.Cantidad;

        IF @ProductoFaltante IS NOT NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 400 AS StatusCode,
                   CONCAT(N'Stock insuficiente o producto no disponible: ', @ProductoFaltante, N' (disponible: ', @StockDisponible, N').') AS Message;
            RETURN;
        END

        DECLARE @Total DECIMAL(18,2);
        SELECT @Total = SUM(p.Precio * i.Cantidad)
        FROM @Items i
        INNER JOIN dbo.Productos p ON p.IdProducto = i.IdProducto;

        INSERT INTO dbo.Pedidos (IdCliente, DireccionEnvio, Latitud, Longitud, Estado, Total)
        VALUES (@IdCliente, @DireccionEnvio, @Latitud, @Longitud, 'Pendiente', @Total);

        DECLARE @IdPedido INT = SCOPE_IDENTITY();

        INSERT INTO dbo.DetallesOrden (IdPedido, IdProducto, Cantidad, PrecioUnitario)
        SELECT @IdPedido, i.IdProducto, i.Cantidad, p.Precio
        FROM @Items i
        INNER JOIN dbo.Productos p ON p.IdProducto = i.IdProducto;

        UPDATE p
        SET p.Stock = p.Stock - i.Cantidad
        FROM dbo.Productos p
        INNER JOIN @Items i ON p.IdProducto = i.IdProducto;

        COMMIT TRANSACTION;

        SELECT
            201 AS StatusCode,
            N'Pedido creado en estado Pendiente de pago.' AS Message,
            @IdPedido AS IdPedido,
            @Total AS Total,
            N'Pendiente' AS Estado;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SELECT 500 AS StatusCode, ERROR_MESSAGE() AS Message;
    END CATCH
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ActualizarPagoPedido;
GO
CREATE PROCEDURE dbo.sp_ActualizarPagoPedido
    @IdPedido INT,
    @ReferenciaPago NVARCHAR(100),
    @UrlPago NVARCHAR(300)
AS
BEGIN
    SET NOCOUNT ON;
    UPDATE dbo.Pedidos
    SET ReferenciaPago = @ReferenciaPago,
        UrlPago = @UrlPago
    WHERE IdPedido = @IdPedido;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ProcesarWebhookPago;
GO
CREATE PROCEDURE dbo.sp_ProcesarWebhookPago
    @IdPedido INT,
    @ReferenciaPago NVARCHAR(100),
    @EstadoNuevo NVARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @EstadoNuevo NOT IN ('Pagado', 'Fallido')
    BEGIN
        SELECT 400 AS StatusCode, N'Estado de pago inválido. Use Pagado o Fallido.' AS Message;
        RETURN;
    END

    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @EstadoActual NVARCHAR(20);
        DECLARE @IdCliente INT;
        DECLARE @Total DECIMAL(18,2);

        SELECT @EstadoActual = Estado, @IdCliente = IdCliente, @Total = Total
        FROM dbo.Pedidos WITH (UPDLOCK, ROWLOCK)
        WHERE IdPedido = @IdPedido;

        IF @EstadoActual IS NULL
        BEGIN
            ROLLBACK TRANSACTION;
            SELECT 404 AS StatusCode, N'Pedido no encontrado.' AS Message;
            RETURN;
        END

        IF @EstadoActual = @EstadoNuevo
        BEGIN
            COMMIT TRANSACTION;
            SELECT 200 AS StatusCode, N'El pedido ya se encontraba en ese estado.' AS Message, @IdPedido AS IdPedido, @EstadoActual AS Estado, @IdCliente AS IdCliente, @Total AS Total;
            RETURN;
        END

        -- Si pasa de Pendiente a Fallido, restituimos el stock
        IF @EstadoActual = 'Pendiente' AND @EstadoNuevo = 'Fallido'
        BEGIN
            UPDATE p
            SET p.Stock = p.Stock + d.Cantidad
            FROM dbo.Productos p
            INNER JOIN dbo.DetallesOrden d ON p.IdProducto = d.IdProducto
            WHERE d.IdPedido = @IdPedido;
        END

        UPDATE dbo.Pedidos
        SET Estado = @EstadoNuevo,
            ReferenciaPago = ISNULL(NULLIF(@ReferenciaPago, ''), ReferenciaPago)
        WHERE IdPedido = @IdPedido;

        COMMIT TRANSACTION;

        SELECT
            200 AS StatusCode,
            CONCAT(N'Pedido actualizado a estado ', @EstadoNuevo, N'.') AS Message,
            @IdPedido AS IdPedido,
            @EstadoNuevo AS Estado,
            @IdCliente AS IdCliente,
            @Total AS Total;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        SELECT 500 AS StatusCode, ERROR_MESSAGE() AS Message;
    END CATCH
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ObtenerPedidosCliente;
GO
CREATE PROCEDURE dbo.sp_ObtenerPedidosCliente
    @IdCliente INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        p.IdPedido,
        p.DireccionEnvio,
        p.Latitud,
        p.Longitud,
        p.Fecha,
        p.Estado,
        p.Total,
        p.ReferenciaPago,
        p.UrlPago,
        d.IdDetalle,
        d.IdProducto,
        pr.Nombre AS NombreProducto,
        d.Cantidad,
        d.PrecioUnitario
    FROM dbo.Pedidos p
    INNER JOIN dbo.DetallesOrden d ON p.IdPedido = d.IdPedido
    INNER JOIN dbo.Productos pr ON d.IdProducto = pr.IdProducto
    WHERE p.IdCliente = @IdCliente
    ORDER BY p.IdPedido DESC, d.IdDetalle ASC;
END;
GO

DROP PROCEDURE IF EXISTS dbo.sp_ReporteVentasVendedor;
GO
CREATE PROCEDURE dbo.sp_ReporteVentasVendedor
    @IdVendedor INT = NULL,
    @FechaInicio DATETIME2 = NULL,
    @FechaFin DATETIME2 = NULL
AS
BEGIN
    SET NOCOUNT ON;

    -- Primer resultset: totales agregados
    SELECT
        ISNULL(SUM(d.Cantidad * d.PrecioUnitario), 0) AS TotalIngresos,
        COUNT(DISTINCT p.IdPedido) AS OrdenesPagadas,
        ISNULL(SUM(d.Cantidad), 0) AS UnidadesVendidas
    FROM dbo.Pedidos p
    INNER JOIN dbo.DetallesOrden d ON p.IdPedido = d.IdPedido
    INNER JOIN dbo.Productos pr ON d.IdProducto = pr.IdProducto
    WHERE p.Estado = 'Pagado'
      AND (@IdVendedor IS NULL OR pr.IdVendedor = @IdVendedor)
      AND (@FechaInicio IS NULL OR p.Fecha >= @FechaInicio)
      AND (@FechaFin IS NULL OR p.Fecha <= @FechaFin);

    -- Segundo resultset: top productos vendidos
    SELECT TOP 10
        pr.IdProducto,
        pr.Nombre,
        SUM(d.Cantidad) AS Unidades,
        SUM(d.Cantidad * d.PrecioUnitario) AS Ingresos
    FROM dbo.Pedidos p
    INNER JOIN dbo.DetallesOrden d ON p.IdPedido = d.IdPedido
    INNER JOIN dbo.Productos pr ON d.IdProducto = pr.IdProducto
    WHERE p.Estado = 'Pagado'
      AND (@IdVendedor IS NULL OR pr.IdVendedor = @IdVendedor)
      AND (@FechaInicio IS NULL OR p.Fecha >= @FechaInicio)
      AND (@FechaFin IS NULL OR p.Fecha <= @FechaFin)
    GROUP BY pr.IdProducto, pr.Nombre
    ORDER BY Unidades DESC, Ingresos DESC;
END;
GO
