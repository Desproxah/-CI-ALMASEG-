/* =====================================================================
   Migración 002: agregar correo electrónico a tbl.cliente
   ---------------------------------------------------------------------
   Permite enviar la factura en PDF al correo del cliente.
   El script principal Ci.Almaseg.Ferreteria.Final_Datos.sql ya crea
   la tabla con esta columna; esta migración es para las bases creadas
   con versiones anteriores.
   ===================================================================== */

USE [Ci.Almaseg.Ferreteria.Final];
GO

IF COL_LENGTH('tbl.cliente', 'correo') IS NULL
BEGIN
    ALTER TABLE tbl.cliente ADD correo VARCHAR(120) NULL;
END
GO

/* Correos de ejemplo para los clientes demo (solo si están vacíos,
   así la migración es repetible y no pisa correos reales). */
UPDATE c
SET c.correo = v.correo
FROM tbl.cliente c
INNER JOIN (VALUES
    (1, 'compras@elpoblado.com.co'),
    (2, 'contacto@reparacionesenvigado.com'),
    (3, 'mostrador@cialmaseg.com'),
    (4, 'servicios@tecnosurdelsur.com'),
    (5, 'julian.torres@gmail.com'),
    (6, 'obras@menoresdelaburre.com.co')
) AS v(id_cliente, correo) ON v.id_cliente = c.id_cliente
WHERE c.correo IS NULL;
GO

SELECT id_cliente, nombre, correo
FROM tbl.cliente
ORDER BY id_cliente;
GO
