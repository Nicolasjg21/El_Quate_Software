-- =============================================================================
-- 008 · Combos surtidos (Fase 3)
-- Qué hace, en una sola transacción:
--   1. Mezcla: todos los grupos de 2 o más unidades permiten pedirse surtidos (3 y 3, 5 y 1...),
--      excepto el grupo "Smirnoff Ice (mismo sabor)", que en la carta es de un solo sabor.
--   2. Sustitutos: a cada grupo se le agregan como opción los productos ACTIVOS de la misma categoría
--      que sus opciones actuales, con precio igual o hasta 10 % mayor que su opción más barata.
--      Ejemplo: en "Cubetazo 6 Águila" ($5.000) entran Águila Light ($5.500), Poker, Andina...; no Stella.
--      Como ningún sustituto es más barato que la opción más barata, el precio "por separado"
--      de cada combo no cambia y la regla de precio sigue cumpliéndose.
--   3. Verifica y muestra lo agregado. Si algo no cuadra, deshace.
-- Modo:
--   'ENSAYO'     -> hace todo, muestra el resultado y DESHACE (ROLLBACK). Úselo primero.
--   'DEFINITIVO' -> hace todo y CONFIRMA (COMMIT).
-- Requisito: script 007 aplicado. Se puede ejecutar más de una vez (no duplica opciones).
-- Después, cada combo se puede ajustar a mano en Inventario > Combos > Editar.
-- =============================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;

DECLARE @Modo varchar(10) = 'ENSAYO';   -- cambie a 'DEFINITIVO' solo cuando el ENSAYO salga bien
DECLARE @Margen decimal(5,2) = 1.10;     -- sustitutos hasta 10 % más caros que la opción más barata

IF DB_NAME() <> N'ELQUATE'
    THROW 50001, N'Este script solo se ejecuta sobre la base ELQUATE.', 1;

IF @Modo NOT IN ('ENSAYO', 'DEFINITIVO')
    THROW 50002, N'@Modo debe ser ENSAYO o DEFINITIVO.', 1;

IF OBJECT_ID(N'dbo.ComboGrupos', N'U') IS NULL
    THROW 50003, N'Primero aplique el script 007 (no existe ComboGrupos).', 1;

BEGIN TRANSACTION;

DECLARE @opcionesAntes int = (SELECT COUNT(*) FROM dbo.ComboOpciones);
DECLARE @mezclaAntes int = (SELECT COUNT(*) FROM dbo.ComboGrupos WHERE permiteMezcla = 1);

-- ---------------------------------------------------------------------------
-- 1. Mezcla en los grupos de 2 o más unidades
-- ---------------------------------------------------------------------------
UPDATE dbo.ComboGrupos
SET permiteMezcla = 1
WHERE cantidad >= 2
  AND permiteMezcla = 0
  AND nombreGrupo <> N'Smirnoff Ice (mismo sabor)';

-- ---------------------------------------------------------------------------
-- 2. Sustitutos: misma categoría, precio entre el mínimo del grupo y el mínimo + 10 %
-- ---------------------------------------------------------------------------
;WITH referencia AS (
    SELECT o.idGrupo, MIN(p.precioVenta) AS precioMinimo
    FROM dbo.ComboOpciones o
    JOIN dbo.Productos p ON p.idProducto = o.idProducto
    GROUP BY o.idGrupo
),
categorias AS (
    SELECT DISTINCT o.idGrupo, p.idCategoria
    FROM dbo.ComboOpciones o
    JOIN dbo.Productos p ON p.idProducto = o.idProducto
)
INSERT INTO dbo.ComboOpciones (idGrupo, idProducto)
SELECT DISTINCT c.idGrupo, p.idProducto
FROM categorias c
JOIN referencia r ON r.idGrupo = c.idGrupo
JOIN dbo.Productos p ON p.idCategoria = c.idCategoria
WHERE p.estado = 1
  AND p.precioVenta >= r.precioMinimo
  AND p.precioVenta <= r.precioMinimo * @Margen
  AND NOT EXISTS (SELECT 1 FROM dbo.ComboOpciones x WHERE x.idGrupo = c.idGrupo AND x.idProducto = p.idProducto);

-- ---------------------------------------------------------------------------
-- 3. Verificaciones
-- ---------------------------------------------------------------------------
-- La regla de precio sigue cumpliéndose (ningún combo más caro que por separado)
;WITH minimos AS (
    SELECT g.idCombo, g.cantidad * MIN(p.precioVenta) AS minimo
    FROM dbo.ComboGrupos g
    JOIN dbo.ComboOpciones o ON o.idGrupo = g.idGrupo
    JOIN dbo.Productos p ON p.idProducto = o.idProducto
    GROUP BY g.idGrupo, g.idCombo, g.cantidad
)
SELECT c.idCombo, c.nombreCombo, c.precioVenta, SUM(m.minimo) AS precioSuelto
INTO #caros
FROM dbo.Combos c JOIN minimos m ON m.idCombo = c.idCombo
GROUP BY c.idCombo, c.nombreCombo, c.precioVenta
HAVING c.precioVenta > SUM(m.minimo);

IF EXISTS (SELECT 1 FROM #caros)
BEGIN
    SELECT * FROM #caros;
    THROW 50004, N'Algún combo quedó más caro que sus productos por separado (ver resultado). No se confirmó nada.', 1;
END;
DROP TABLE #caros;

-- Ningún grupo con mezcla tiene una sola unidad (lo exige el CHECK, se verifica igual)
IF EXISTS (SELECT 1 FROM dbo.ComboGrupos WHERE permiteMezcla = 1 AND cantidad < 2)
    THROW 50005, N'Hay grupos con mezcla y una sola unidad. No se confirmó nada.', 1;

-- ---------------------------------------------------------------------------
-- Resultado
-- ---------------------------------------------------------------------------
SELECT @opcionesAntes AS opciones_antes,
       (SELECT COUNT(*) FROM dbo.ComboOpciones) AS opciones_despues,
       @mezclaAntes AS grupos_con_mezcla_antes,
       (SELECT COUNT(*) FROM dbo.ComboGrupos WHERE permiteMezcla = 1) AS grupos_con_mezcla_despues;

SELECT c.nombreCombo, g.nombreGrupo, g.cantidad,
       CASE WHEN g.permiteMezcla = 1 THEN N'sí' ELSE N'no' END AS mezcla,
       STRING_AGG(CONCAT(p.nombreProducto, N' ($', FORMAT(p.precioVenta, 'N0', 'es-CO'), N')'), N' · ')
           WITHIN GROUP (ORDER BY p.precioVenta, p.nombreProducto) AS opciones
FROM dbo.Combos c
JOIN dbo.ComboGrupos g ON g.idCombo = c.idCombo
JOIN dbo.ComboOpciones o ON o.idGrupo = g.idGrupo
JOIN dbo.Productos p ON p.idProducto = o.idProducto
GROUP BY c.idCombo, c.nombreCombo, g.orden, g.nombreGrupo, g.cantidad, g.permiteMezcla
ORDER BY c.idCombo, g.orden;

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
