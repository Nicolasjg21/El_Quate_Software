-- =============================================================================
-- 007 · Combos con variantes (Fase 3)
-- Qué hace, en una sola transacción:
--   1. Crea las tablas Combos, ComboGrupos, ComboOpciones y PedidoCombos, con llaves, índices y CHECK.
--   2. Agrega DetallePedidos.idPedidoCombo (NULL en las ventas sueltas) con su llave foránea.
--   3. Crea el permiso combos.gestionar y lo asigna a los roles que tienen seguridad.gestionar.
--   4. Carga los 49 combos de la carta (hoja "Combos" del inventario), con sus grupos y opciones.
--      Solo si la tabla Combos está vacía (no duplica si se ejecuta otra vez).
--   5. Verifica: todos los productos existen, 49 combos / 81 grupos / 120 opciones, y ningún combo
--      cuesta más que sus productos por separado (opción más barata de cada grupo).
-- Modo:
--   'ENSAYO'     -> hace todo, muestra el resultado y DESHACE (ROLLBACK). Úselo primero.
--   'DEFINITIVO' -> hace todo y CONFIRMA (COMMIT).
-- ORDEN DE DESPLIEGUE: ejecute este script en DEFINITIVO ANTES de arrancar el backend nuevo.
-- Requisito: respaldo .bacpac reciente. Base: ELQUATE (Azure SQL). Se puede ejecutar más de una vez.
-- =============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Modo varchar(10) = 'ENSAYO';   -- cambie a 'DEFINITIVO' solo cuando el ENSAYO salga bien

IF DB_NAME() <> N'ELQUATE'
    THROW 50001, N'Este script solo se ejecuta sobre la base ELQUATE.', 1;

IF @Modo NOT IN ('ENSAYO', 'DEFINITIVO')
    THROW 50002, N'@Modo debe ser ENSAYO o DEFINITIVO.', 1;

BEGIN TRANSACTION;

-- ---------------------------------------------------------------------------
-- 1. Tablas
-- ---------------------------------------------------------------------------
IF OBJECT_ID(N'dbo.Combos', N'U') IS NULL
    CREATE TABLE dbo.Combos (
        idCombo     int IDENTITY(1,1) NOT NULL CONSTRAINT PK_Combos PRIMARY KEY,
        nombreCombo nvarchar(150) NOT NULL,
        precioVenta decimal(10,2) NOT NULL,
        estado      bit NOT NULL CONSTRAINT DF_Combos_estado DEFAULT (1),
        CONSTRAINT UX_Combos_nombreCombo UNIQUE (nombreCombo),
        CONSTRAINT CK_Combos_precio CHECK (precioVenta > 0)
    );

IF OBJECT_ID(N'dbo.ComboGrupos', N'U') IS NULL
    CREATE TABLE dbo.ComboGrupos (
        idGrupo       int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ComboGrupos PRIMARY KEY,
        idCombo       int NOT NULL CONSTRAINT FK_ComboGrupos_Combos REFERENCES dbo.Combos (idCombo),
        nombreGrupo   nvarchar(60) NOT NULL,
        cantidad      int NOT NULL,
        permiteMezcla bit NOT NULL CONSTRAINT DF_ComboGrupos_mezcla DEFAULT (0),
        orden         int NOT NULL CONSTRAINT DF_ComboGrupos_orden DEFAULT (1),
        CONSTRAINT UX_ComboGrupos_combo_nombre UNIQUE (idCombo, nombreGrupo),
        CONSTRAINT CK_ComboGrupos_cantidad CHECK (cantidad >= 1),
        CONSTRAINT CK_ComboGrupos_mezcla CHECK (permiteMezcla = 0 OR cantidad > 1)
    );

IF OBJECT_ID(N'dbo.ComboOpciones', N'U') IS NULL
    CREATE TABLE dbo.ComboOpciones (
        idGrupo    int NOT NULL CONSTRAINT FK_ComboOpciones_Grupos REFERENCES dbo.ComboGrupos (idGrupo),
        idProducto int NOT NULL CONSTRAINT FK_ComboOpciones_Productos REFERENCES dbo.Productos (idProducto),
        CONSTRAINT PK_ComboOpciones PRIMARY KEY (idGrupo, idProducto)
    );

IF OBJECT_ID(N'dbo.PedidoCombos', N'U') IS NULL
    CREATE TABLE dbo.PedidoCombos (
        idPedidoCombo int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PedidoCombos PRIMARY KEY,
        idPedido      int NOT NULL CONSTRAINT FK_PedidoCombos_Pedidos REFERENCES dbo.Pedidos (idPedido),
        idCombo       int NOT NULL CONSTRAINT FK_PedidoCombos_Combos REFERENCES dbo.Combos (idCombo),
        nombreCombo   nvarchar(150) NOT NULL,
        precioCombo   decimal(10,2) NOT NULL,
        fecha         datetime2 NOT NULL,
        CONSTRAINT CK_PedidoCombos_precio CHECK (precioCombo > 0)
    );

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_PedidoCombos_Pedido' AND object_id = OBJECT_ID(N'dbo.PedidoCombos'))
    CREATE INDEX IX_PedidoCombos_Pedido ON dbo.PedidoCombos (idPedido);

-- ---------------------------------------------------------------------------
-- 2. DetallePedidos.idPedidoCombo (SQL dinámico: la columna no existía al compilar el lote)
-- ---------------------------------------------------------------------------
IF COL_LENGTH(N'dbo.DetallePedidos', N'idPedidoCombo') IS NULL
    ALTER TABLE dbo.DetallePedidos ADD idPedidoCombo int NULL;

IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_DetallePedidos_PedidoCombos')
    EXEC sys.sp_executesql N'
        ALTER TABLE dbo.DetallePedidos
            ADD CONSTRAINT FK_DetallePedidos_PedidoCombos FOREIGN KEY (idPedidoCombo) REFERENCES dbo.PedidoCombos (idPedidoCombo);';

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_DetallePedidos_PedidoCombo' AND object_id = OBJECT_ID(N'dbo.DetallePedidos'))
    EXEC sys.sp_executesql N'
        CREATE INDEX IX_DetallePedidos_PedidoCombo ON dbo.DetallePedidos (idPedidoCombo) WHERE idPedidoCombo IS NOT NULL;';

-- ---------------------------------------------------------------------------
-- 3. Permiso combos.gestionar para los roles administrativos
-- ---------------------------------------------------------------------------
INSERT INTO dbo.Permisos (nombrePermiso)
SELECT N'combos.gestionar'
WHERE NOT EXISTS (SELECT 1 FROM dbo.Permisos WHERE nombrePermiso = N'combos.gestionar');

INSERT INTO dbo.RolesPermisos (idRol, idPermiso)
SELECT DISTINCT rp.idRol, pc.idPermiso
FROM dbo.RolesPermisos rp
JOIN dbo.Permisos ps ON ps.idPermiso = rp.idPermiso AND ps.nombrePermiso = N'seguridad.gestionar'
CROSS JOIN (SELECT idPermiso FROM dbo.Permisos WHERE nombrePermiso = N'combos.gestionar') pc
WHERE NOT EXISTS (SELECT 1 FROM dbo.RolesPermisos x WHERE x.idRol = rp.idRol AND x.idPermiso = pc.idPermiso);

IF NOT EXISTS (SELECT 1 FROM dbo.RolesPermisos rp JOIN dbo.Permisos p ON p.idPermiso = rp.idPermiso
               WHERE p.nombrePermiso = N'combos.gestionar')
    THROW 50003, N'Ningún rol quedó con combos.gestionar (¿ningún rol tiene seguridad.gestionar?). No se confirmó nada.', 1;

-- ---------------------------------------------------------------------------
-- 4. Los combos de la carta (solo si la tabla está vacía)
-- ---------------------------------------------------------------------------
DECLARE @combos TABLE (orden int PRIMARY KEY, nombre nvarchar(150) NOT NULL, precio decimal(10,2) NOT NULL);
DECLARE @grupos TABLE (ordenCombo int, ordenGrupo int, nombreGrupo nvarchar(60), cantidad int, mezcla bit);
DECLARE @opciones TABLE (ordenCombo int, ordenGrupo int, producto nvarchar(200));

INSERT INTO @combos (orden, nombre, precio) VALUES
    (1, N'Cubetazo 6 Poker', 28000),
    (2, N'Cubetazo 6 Águila', 28000),
    (3, N'Cubetazo 6 Budweiser', 32000),
    (4, N'Cubetazo 6 Coronitas', 32000),
    (5, N'Cubetazo 6 Heineken', 33000),
    (6, N'Cubetazo 6 Águila Light', 32000),
    (7, N'Cubetazo 6 Sol', 32000),
    (8, N'Cubetazo 6 Michelob Ultra', 35000),
    (9, N'Cubetazo 6 Club Colombia Dorada', 37000),
    (10, N'Cubetazo 6 Club Colombia Roja', 37000),
    (11, N'Cubetazo 6 Stella Artois', 45000),
    (12, N'Cubetazo 6 Modelo', 66000),
    (13, N'Cubetazo 6 Tres Cordilleras', 55000),
    (14, N'Cubetazo 6 Smirnoff Ice', 78000),
    (15, N'Cubetazo 6 Los Cuates', 55000),
    (16, N'6 Poker + Todo Rico pequeño', 32000),
    (17, N'6 Águila + maní limón-pimienta pequeño', 32000),
    (18, N'6 Budweiser + maní pequeño', 35000),
    (19, N'6 Coronitas + Todo Rico pequeño', 35000),
    (20, N'6 Heineken + maní mediano', 39000),
    (21, N'6 Club Colombia + Todo Rico mediano', 45000),
    (22, N'6 Stella + maní mediano', 50000),
    (23, N'6 Modelo + Todo Rico mediano', 72000),
    (24, N'2 Smirnoff Ice + Todo Rico pequeño', 31000),
    (25, N'2 Los Cuates + maní pequeño', 23000),
    (26, N'Media Néctar + 6 Poker', 75000),
    (27, N'Media Néctar + 6 Águila', 75000),
    (28, N'Media Antioqueño verde + 6 Poker', 80000),
    (29, N'Media Antioqueño verde + 6 Águila', 80000),
    (30, N'Media Amarillo + 6 Poker', 85000),
    (31, N'Media Amarillo + 6 Club Colombia', 90000),
    (32, N'Botella Néctar + 6 Poker', 120000),
    (33, N'Botella Antioqueño + 6 Águila', 130000),
    (34, N'Botella Amarillo + 6 Club Colombia', 145000),
    (35, N'Buchanan’s Deluxe + 6 Coronitas', 285000),
    (36, N'Buchanan’s Deluxe + 6 Club Colombia', 295000),
    (37, N'Buchanan’s Master + 6 Heineken', 340000),
    (38, N'Jack Daniel’s + 6 Budweiser', 245000),
    (39, N'Old Parr 12 + 6 Stella', 295000),
    (40, N'Ron Santa Fe + Coca-Cola 1,5 L', 115000),
    (41, N'Bacardí Mojito + 4 Coca-Colas personales', 120000),
    (42, N'Jimador + 6 Coronitas', 210000),
    (43, N'Don Julio Blanco + 6 Corona', 440000),
    (44, N'Gatorade + Todo Rico pequeño', 9000),
    (45, N'Electrolit + maní pequeño', 15000),
    (46, N'Coca-Cola personal + maní pequeño', 8000),
    (47, N'Agua Cristal + Todo Rico pequeño', 7000),
    (48, N'2 Gatorade', 11000),
    (49, N'2 Electrolit', 22000);

INSERT INTO @grupos (ordenCombo, ordenGrupo, nombreGrupo, cantidad, mezcla) VALUES
    (1, 1, N'Cervezas', 6, 0),
    (2, 1, N'Cervezas', 6, 0),
    (3, 1, N'Cervezas', 6, 0),
    (4, 1, N'Cervezas', 6, 0),
    (5, 1, N'Cervezas', 6, 0),
    (6, 1, N'Cervezas', 6, 0),
    (7, 1, N'Cervezas', 6, 0),
    (8, 1, N'Cervezas', 6, 0),
    (9, 1, N'Cervezas', 6, 0),
    (10, 1, N'Cervezas', 6, 0),
    (11, 1, N'Cervezas', 6, 0),
    (12, 1, N'Cervezas', 6, 0),
    (13, 1, N'Cervezas', 6, 0),
    (14, 1, N'Smirnoff Ice (mismo sabor)', 6, 0),
    (15, 1, N'Cervezas', 6, 0),
    (16, 1, N'Cervezas', 6, 0),
    (16, 2, N'Pasabocas', 1, 0),
    (17, 1, N'Cervezas', 6, 0),
    (17, 2, N'Maní', 1, 0),
    (18, 1, N'Cervezas', 6, 0),
    (18, 2, N'Maní', 1, 0),
    (19, 1, N'Cervezas', 6, 0),
    (19, 2, N'Pasabocas', 1, 0),
    (20, 1, N'Cervezas', 6, 0),
    (20, 2, N'Maní', 1, 0),
    (21, 1, N'Cervezas', 6, 0),
    (21, 2, N'Pasabocas', 1, 0),
    (22, 1, N'Cervezas', 6, 0),
    (22, 2, N'Maní', 1, 0),
    (23, 1, N'Cervezas', 6, 0),
    (23, 2, N'Pasabocas', 1, 0),
    (24, 1, N'Smirnoff Ice', 2, 1),
    (24, 2, N'Pasabocas', 1, 0),
    (25, 1, N'Cervezas', 2, 0),
    (25, 2, N'Maní', 1, 0),
    (26, 1, N'Aguardiente', 1, 0),
    (26, 2, N'Cervezas', 6, 0),
    (27, 1, N'Aguardiente', 1, 0),
    (27, 2, N'Cervezas', 6, 0),
    (28, 1, N'Aguardiente', 1, 0),
    (28, 2, N'Cervezas', 6, 0),
    (29, 1, N'Aguardiente', 1, 0),
    (29, 2, N'Cervezas', 6, 0),
    (30, 1, N'Aguardiente', 1, 0),
    (30, 2, N'Cervezas', 6, 0),
    (31, 1, N'Aguardiente', 1, 0),
    (31, 2, N'Cervezas', 6, 0),
    (32, 1, N'Aguardiente', 1, 0),
    (32, 2, N'Cervezas', 6, 0),
    (33, 1, N'Aguardiente', 1, 0),
    (33, 2, N'Cervezas', 6, 0),
    (34, 1, N'Aguardiente', 1, 0),
    (34, 2, N'Cervezas', 6, 0),
    (35, 1, N'Whisky', 1, 0),
    (35, 2, N'Cervezas', 6, 0),
    (36, 1, N'Whisky', 1, 0),
    (36, 2, N'Cervezas', 6, 1),
    (37, 1, N'Whisky', 1, 0),
    (37, 2, N'Cervezas', 6, 0),
    (38, 1, N'Whisky', 1, 0),
    (38, 2, N'Cervezas', 6, 0),
    (39, 1, N'Whisky', 1, 0),
    (39, 2, N'Cervezas', 6, 0),
    (40, 1, N'Ron', 1, 0),
    (40, 2, N'Gaseosa', 1, 0),
    (41, 1, N'Ron', 1, 0),
    (41, 2, N'Gaseosas', 4, 0),
    (42, 1, N'Tequila', 1, 0),
    (42, 2, N'Cervezas', 6, 0),
    (43, 1, N'Tequila', 1, 0),
    (43, 2, N'Cervezas', 6, 0),
    (44, 1, N'Bebida', 1, 0),
    (44, 2, N'Pasabocas', 1, 0),
    (45, 1, N'Bebida', 1, 0),
    (45, 2, N'Maní', 1, 0),
    (46, 1, N'Gaseosa', 1, 0),
    (46, 2, N'Maní', 1, 0),
    (47, 1, N'Agua', 1, 0),
    (47, 2, N'Pasabocas', 1, 0),
    (48, 1, N'Gatorade', 2, 1),
    (49, 1, N'Electrolit', 2, 1);

INSERT INTO @opciones (ordenCombo, ordenGrupo, producto) VALUES
    (1, 1, N'Poker Botella/lata 330 ml'),
    (2, 1, N'Águila Botella/lata 330 ml'),
    (3, 1, N'Budweiser Lata/botella personal'),
    (4, 1, N'Coronita Botella personal'),
    (5, 1, N'Heineken Botella personal'),
    (6, 1, N'Águila Light Botella/lata personal'),
    (7, 1, N'Sol Botella personal'),
    (8, 1, N'Michelob Ultra Botella/lata personal'),
    (9, 1, N'Club Colombia Dorada Botella/lata personal'),
    (10, 1, N'Club Colombia Roja Botella personal'),
    (11, 1, N'Stella Artois Botella personal'),
    (12, 1, N'Modelo Especial Botella personal'),
    (13, 1, N'Tres Cordilleras Botella 330 ml aprox.'),
    (14, 1, N'Smirnoff Ice Roja Cóctel personal'),
    (14, 1, N'Smirnoff Ice Verde Cóctel personal'),
    (15, 1, N'Los Cuates Lata 269 ml'),
    (16, 1, N'Poker Botella/lata 330 ml'),
    (16, 2, N'Todo Rico Original Pequeño 45 g'),
    (17, 1, N'Águila Botella/lata 330 ml'),
    (17, 2, N'Maní pimienta y limón pequeño 30-40 g'),
    (18, 1, N'Budweiser Lata/botella personal'),
    (18, 2, N'Maní natural pequeño 30-40 g'),
    (18, 2, N'Maní salado pequeño 30-40 g'),
    (18, 2, N'Maní pimienta y limón pequeño 30-40 g'),
    (18, 2, N'Maní picante pequeño 30-40 g'),
    (18, 2, N'Maní BBQ pequeño 30-40 g'),
    (19, 1, N'Coronita Botella personal'),
    (19, 2, N'Todo Rico Original Pequeño 45 g'),
    (20, 1, N'Heineken Botella personal'),
    (20, 2, N'Maní natural mediano 100-150 g'),
    (20, 2, N'Maní salado mediano 100-150 g'),
    (20, 2, N'Maní pimienta y limón mediano 100-150 g'),
    (20, 2, N'Maní picante mediano 100-150 g'),
    (20, 2, N'Maní BBQ mediano 100-150 g'),
    (20, 2, N'Maní mixto mediano 100-150 g'),
    (21, 1, N'Club Colombia Dorada Botella/lata personal'),
    (21, 1, N'Club Colombia Roja Botella personal'),
    (21, 2, N'Todo Rico mediano 150 g'),
    (22, 1, N'Stella Artois Botella personal'),
    (22, 2, N'Maní natural mediano 100-150 g'),
    (22, 2, N'Maní salado mediano 100-150 g'),
    (22, 2, N'Maní pimienta y limón mediano 100-150 g'),
    (22, 2, N'Maní picante mediano 100-150 g'),
    (22, 2, N'Maní BBQ mediano 100-150 g'),
    (22, 2, N'Maní mixto mediano 100-150 g'),
    (23, 1, N'Modelo Especial Botella personal'),
    (23, 2, N'Todo Rico mediano 150 g'),
    (24, 1, N'Smirnoff Ice Roja Cóctel personal'),
    (24, 1, N'Smirnoff Ice Verde Cóctel personal'),
    (24, 2, N'Todo Rico Original Pequeño 45 g'),
    (25, 1, N'Los Cuates Lata 269 ml'),
    (25, 2, N'Maní natural pequeño 30-40 g'),
    (25, 2, N'Maní salado pequeño 30-40 g'),
    (25, 2, N'Maní pimienta y limón pequeño 30-40 g'),
    (25, 2, N'Maní picante pequeño 30-40 g'),
    (25, 2, N'Maní BBQ pequeño 30-40 g'),
    (26, 1, N'Néctar verde Media 375 ml'),
    (26, 2, N'Poker Botella/lata 330 ml'),
    (27, 1, N'Néctar verde Media 375 ml'),
    (27, 2, N'Águila Botella/lata 330 ml'),
    (28, 1, N'Antioqueño verde Media 375 ml'),
    (28, 2, N'Poker Botella/lata 330 ml'),
    (29, 1, N'Antioqueño verde Media 375 ml'),
    (29, 2, N'Águila Botella/lata 330 ml'),
    (30, 1, N'Amarillo Manzanares Media 375 ml'),
    (30, 2, N'Poker Botella/lata 330 ml'),
    (31, 1, N'Amarillo Manzanares Media 375 ml'),
    (31, 2, N'Club Colombia Dorada Botella/lata personal'),
    (31, 2, N'Club Colombia Roja Botella personal'),
    (32, 1, N'Néctar verde Botella 750 ml'),
    (32, 2, N'Poker Botella/lata 330 ml'),
    (33, 1, N'Antioqueño verde Botella 750 ml'),
    (33, 2, N'Águila Botella/lata 330 ml'),
    (34, 1, N'Amarillo Manzanares Botella 750 ml'),
    (34, 2, N'Club Colombia Dorada Botella/lata personal'),
    (34, 2, N'Club Colombia Roja Botella personal'),
    (35, 1, N'Buchanan’s Deluxe 12 años Botella 750 ml'),
    (35, 2, N'Coronita Botella personal'),
    (36, 1, N'Buchanan’s Deluxe 12 años Botella 750 ml'),
    (36, 2, N'Club Colombia Dorada Botella/lata personal'),
    (36, 2, N'Club Colombia Roja Botella personal'),
    (37, 1, N'Buchanan’s Master Botella 750 ml'),
    (37, 2, N'Heineken Botella personal'),
    (38, 1, N'Jack Daniel’s Old No. 7 Botella 750 ml'),
    (38, 2, N'Budweiser Lata/botella personal'),
    (39, 1, N'Old Parr 12 años Botella 750 ml'),
    (39, 2, N'Stella Artois Botella personal'),
    (40, 1, N'Ron Santa Fe Botella 750 ml'),
    (40, 2, N'Coca-Cola 1,5 L'),
    (41, 1, N'Bacardí Mojito Botella 750 ml'),
    (41, 2, N'Coca-Cola 400 ml'),
    (42, 1, N'El Jimador Blanco Botella 750 ml'),
    (42, 1, N'El Jimador Reposado Botella 750 ml'),
    (42, 2, N'Coronita Botella personal'),
    (43, 1, N'Don Julio Blanco Botella 750 ml'),
    (43, 2, N'Corona Botella 330 ml'),
    (44, 1, N'Gatorade 500 ml'),
    (44, 1, N'Gatorade Zero 500 ml'),
    (44, 2, N'Todo Rico Original Pequeño 45 g'),
    (45, 1, N'Electrolit 625 ml'),
    (45, 1, N'Electrolit manzana 625 ml'),
    (45, 1, N'Electrolit Ice 625 ml'),
    (45, 2, N'Maní natural pequeño 30-40 g'),
    (45, 2, N'Maní salado pequeño 30-40 g'),
    (45, 2, N'Maní pimienta y limón pequeño 30-40 g'),
    (45, 2, N'Maní picante pequeño 30-40 g'),
    (45, 2, N'Maní BBQ pequeño 30-40 g'),
    (46, 1, N'Coca-Cola 400 ml'),
    (46, 2, N'Maní natural pequeño 30-40 g'),
    (46, 2, N'Maní salado pequeño 30-40 g'),
    (46, 2, N'Maní pimienta y limón pequeño 30-40 g'),
    (46, 2, N'Maní picante pequeño 30-40 g'),
    (46, 2, N'Maní BBQ pequeño 30-40 g'),
    (47, 1, N'Agua Cristal 600 ml'),
    (47, 2, N'Todo Rico Original Pequeño 45 g'),
    (48, 1, N'Gatorade 500 ml'),
    (48, 1, N'Gatorade Zero 500 ml'),
    (49, 1, N'Electrolit 625 ml'),
    (49, 1, N'Electrolit manzana 625 ml'),
    (49, 1, N'Electrolit Ice 625 ml');

-- Todos los productos de las opciones deben existir con ese nombre exacto
IF EXISTS (SELECT 1 FROM @opciones o WHERE NOT EXISTS (SELECT 1 FROM dbo.Productos p WHERE p.nombreProducto = o.producto))
BEGIN
    SELECT DISTINCT o.producto AS producto_no_encontrado
    FROM @opciones o
    WHERE NOT EXISTS (SELECT 1 FROM dbo.Productos p WHERE p.nombreProducto = o.producto);
    THROW 50004, N'Hay productos de los combos que no existen en Productos (ver resultado). No se confirmó nada.', 1;
END;

IF NOT EXISTS (SELECT 1 FROM dbo.Combos)
BEGIN
    INSERT INTO dbo.Combos (nombreCombo, precioVenta, estado)
    SELECT nombre, precio, 1 FROM @combos ORDER BY orden;

    INSERT INTO dbo.ComboGrupos (idCombo, nombreGrupo, cantidad, permiteMezcla, orden)
    SELECT cb.idCombo, g.nombreGrupo, g.cantidad, g.mezcla, g.ordenGrupo
    FROM @grupos g
    JOIN @combos c ON c.orden = g.ordenCombo
    JOIN dbo.Combos cb ON cb.nombreCombo = c.nombre;

    INSERT INTO dbo.ComboOpciones (idGrupo, idProducto)
    SELECT gr.idGrupo, p.idProducto
    FROM @opciones o
    JOIN @combos c ON c.orden = o.ordenCombo
    JOIN dbo.Combos cb ON cb.nombreCombo = c.nombre
    JOIN dbo.ComboGrupos gr ON gr.idCombo = cb.idCombo AND gr.orden = o.ordenGrupo
    JOIN dbo.Productos p ON p.nombreProducto = o.producto;
END
ELSE
    PRINT N'La tabla Combos ya tenía datos: no se cargaron combos de nuevo.';

-- ---------------------------------------------------------------------------
-- 5. Verificaciones
-- ---------------------------------------------------------------------------
IF (SELECT COUNT(*) FROM dbo.Combos) < 49
    THROW 50005, N'No quedaron cargados los 49 combos. No se confirmó nada.', 1;

IF (SELECT COUNT(*) FROM dbo.ComboGrupos g JOIN dbo.Combos c ON c.idCombo = g.idCombo
    WHERE c.nombreCombo IN (SELECT nombre FROM @combos)) <> 81
    THROW 50006, N'Los grupos de los combos no son 81. No se confirmó nada.', 1;

IF (SELECT COUNT(*) FROM dbo.ComboOpciones o JOIN dbo.ComboGrupos g ON g.idGrupo = o.idGrupo
    JOIN dbo.Combos c ON c.idCombo = g.idCombo WHERE c.nombreCombo IN (SELECT nombre FROM @combos)) <> 120
    THROW 50007, N'Las opciones de los combos no son 120. No se confirmó nada.', 1;

-- Ningún combo puede costar más que sus productos por separado (opción más barata de cada grupo)
;WITH minimos AS (
    SELECT g.idCombo, g.cantidad * MIN(p.precioVenta) AS minimo
    FROM dbo.ComboGrupos g
    JOIN dbo.ComboOpciones o ON o.idGrupo = g.idGrupo
    JOIN dbo.Productos p ON p.idProducto = o.idProducto
    GROUP BY g.idGrupo, g.idCombo, g.cantidad
),
comparacion AS (
    SELECT c.idCombo, c.nombreCombo, c.precioVenta, SUM(m.minimo) AS precioSuelto
    FROM dbo.Combos c JOIN minimos m ON m.idCombo = c.idCombo
    GROUP BY c.idCombo, c.nombreCombo, c.precioVenta
)
SELECT * INTO #caros FROM comparacion WHERE precioVenta > precioSuelto;

IF EXISTS (SELECT 1 FROM #caros)
BEGIN
    SELECT * FROM #caros;
    THROW 50008, N'Hay combos más caros que sus productos por separado (ver resultado). No se confirmó nada.', 1;
END;

-- Grupo sin opciones: no se podría vender
IF EXISTS (SELECT 1 FROM dbo.ComboGrupos g WHERE NOT EXISTS (SELECT 1 FROM dbo.ComboOpciones o WHERE o.idGrupo = g.idGrupo))
    THROW 50009, N'Hay grupos de combos sin productos para elegir. No se confirmó nada.', 1;

DROP TABLE #caros;

-- ---------------------------------------------------------------------------
-- Resultado
-- ---------------------------------------------------------------------------
SELECT COUNT(*) AS combos,
       SUM(CASE WHEN estado = 1 THEN 1 ELSE 0 END) AS activos,
       (SELECT COUNT(*) FROM dbo.ComboGrupos) AS grupos,
       (SELECT COUNT(*) FROM dbo.ComboOpciones) AS opciones,
       (SELECT COUNT(*) FROM dbo.ComboGrupos WHERE permiteMezcla = 1) AS grupos_con_mezcla
FROM dbo.Combos;

SELECT c.idCombo, c.nombreCombo, c.precioVenta,
       STRING_AGG(CONCAT(g.cantidad, N' × ', g.nombreGrupo, CASE WHEN g.permiteMezcla = 1 THEN N' (mezcla)' ELSE N'' END), N' + ')
           WITHIN GROUP (ORDER BY g.orden) AS composicion
FROM dbo.Combos c
JOIN dbo.ComboGrupos g ON g.idCombo = c.idCombo
GROUP BY c.idCombo, c.nombreCombo, c.precioVenta
ORDER BY c.idCombo;

SELECT r.nombreRol, p.nombrePermiso
FROM dbo.RolesPermisos rp
JOIN dbo.Roles r ON r.idRol = rp.idRol
JOIN dbo.Permisos p ON p.idPermiso = rp.idPermiso
WHERE p.nombrePermiso = N'combos.gestionar';

IF @Modo = 'DEFINITIVO'
BEGIN
    COMMIT TRANSACTION;
    PRINT N'DEFINITIVO: cambios confirmados.';
END
ELSE
BEGIN
    ROLLBACK TRANSACTION;
    PRINT N'ENSAYO: todo salió bien y se deshizo. Cambie @Modo a DEFINITIVO y vuelva a ejecutar.';
END;
