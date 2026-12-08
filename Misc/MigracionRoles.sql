-- ==========================================
-- MIGRACION: agrega el rol 'Administrador' a una base FormulaTicketsDB existente.
-- Ejecutar UNA vez si la tabla Usuario se creó con CHECK (rol IN ('Mecanico', 'Cliente')).
-- Es seguro ejecutarlo más de una vez.
-- ==========================================
USE FormulaTicketsDB;
GO

-- 1. Quitar el CHECK anterior de Usuario.rol (SQL Server le puso un nombre automático).
DECLARE @sql NVARCHAR(MAX) = N'';
SELECT @sql = @sql + N'ALTER TABLE Usuario DROP CONSTRAINT ' + QUOTENAME(cc.name) + N';'
FROM sys.check_constraints cc
JOIN sys.columns c ON c.object_id = cc.parent_object_id AND c.column_id = cc.parent_column_id
WHERE cc.parent_object_id = OBJECT_ID('Usuario') AND c.name = 'rol';
EXEC sp_executesql @sql;
GO

-- 2. Nuevo CHECK con los tres roles.
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'ck_usuario_rol')
    ALTER TABLE Usuario ADD CONSTRAINT ck_usuario_rol
        CHECK (rol IN ('Administrador', 'Mecanico', 'Cliente'));
GO

-- 3. (Opcional) Si ya tenía usuarios creados, convierta uno en Administrador:
-- UPDATE Usuario SET rol = 'Administrador' WHERE correo = 'su-correo@ejemplo.com';
-- Si la tabla Usuario está vacía, la aplicación pedirá crear el administrador
-- la primera vez que se abra (/Account/Setup).
