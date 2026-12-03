# CI Almaseg - Gestión de ferretería

Aplicación de escritorio para la ferretería **CI Almaseg S.A.S.**, desarrollada en
Windows Forms con .NET Framework 4.8. Incluye autenticación por roles, panel
administrativo, gestión de categorías, productos, proveedores, clientes, compras,
ventas y reportes, además del catálogo de productos.

**Novedades:**

- **Facturación en PDF y correos automáticos**: al confirmar la venta se genera la
  factura (QuestPDF) y, sin pedir confirmación, se envía el informe de la venta al
  administrador (resumen + factura adjunta) y la factura al cliente.
- **Informes de ventas en PDF**: desde Reportes se exporta o envía por correo el
  informe del período consultado, con las gráficas incluidas.
- **Rol VENDEDOR**: acceso restringido a Inicio, Ventas, Clientes, Productos,
  Categorías y Reportes (sin Compras, Proveedores ni Empleados, y con informes
  solo de ventas).

La base de datos corre en **SQL Server LocalDB**, un motor de SQL Server que se
ejecuta bajo demanda en el equipo. No requiere Docker, no instala un servicio de
Windows y no necesita configurar contraseñas de administrador.

## Requisitos

- Windows 10 u 11.
- .NET Framework 4.8.
- **SQL Server LocalDB** (2019 o superior) y `sqlcmd`.
- Visual Studio 2022 o superior con la carga de trabajo **.NET desktop development**
  (solo para compilar). También sirven las Build Tools con MSBuild.

Para comprobar que LocalDB está disponible:

```powershell
sqllocaldb info
sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "SELECT @@VERSION"
```

Si el primer comando no existe, instala **SQL Server Express LocalDB** desde el
instalador de SQL Server Express o desde el paquete `SqlLocalDB.msi`
([guía de Microsoft](https://learn.microsoft.com/sql/database-engine/configure-windows/sql-server-express-localdb)).
Si falta `sqlcmd`, instala las herramientas de línea de comandos de SQL Server.

## Inicio rápido

Desde la carpeta del proyecto:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\start.ps1
```

También puedes hacer doble clic en `iniciar.cmd`.

El script realiza todo el flujo:

1. Inicia la instancia `MSSQLLocalDB`.
2. Crea la base `Ci.Almaseg.Ferreteria.Final` y carga los datos de demostración
   si no existe.
3. Aplica las migraciones pendientes.
4. Compila la aplicación si el ejecutable no existe o el código cambió.
5. Abre la aplicación.

Para preparar la base de datos sin abrir la aplicación:

```powershell
.\scripts\init-db.ps1
```

## Credenciales de demostración

| Correo | Contraseña | Rol |
| --- | --- | --- |
| miguelzk232@gmail.com | Admin123* | ADMINISTRADOR |
| compras@cialmaseg.com | Compras123* | AUXILIAR_COMPRAS |
| laura.gomez@cialmaseg.com | Ventas123* | VENDEDOR |
| carlos.ramirez@cialmaseg.com | Ventas123* | VENDEDOR |
| andrea.lopez@cialmaseg.com | Ventas123* | VENDEDOR |
| inventario@cialmaseg.com | Inventario123* | ENCARGADO_INVENTARIO |

Solo los roles **ADMINISTRADOR** y **VENDEDOR** entran al panel administrativo; el
vendedor ve únicamente Inicio, Ventas, Clientes, Productos, Categorías y Reportes
(y en Reportes solo el informe de ventas). El catálogo se puede abrir desde la
pantalla de acceso sin iniciar sesión.

## Facturación e informes en PDF

Los PDF se generan con [QuestPDF](https://www.questpdf.com/) (licencia Community,
incluida en `packages\`). Los archivos quedan en:

| Documento | Ruta |
| --- | --- |
| Facturas | `%LOCALAPPDATA%\CIAlmaseg\facturas\VENTA-00001.pdf` |
| Informes de ventas | `%LOCALAPPDATA%\CIAlmaseg\informes\informe-ventas_2026-01-01_2026-12-31.pdf` |
| Informes de compras | `%LOCALAPPDATA%\CIAlmaseg\informes\informe-compras_2026-01-01_2026-12-31.pdf` |

- **Ventas**: al confirmar una venta, la aplicación genera la factura y envía los
  correos **automáticamente, sin pedir confirmación**:
  - **Al administrador**: *Reporte de venta* con el resumen (fecha, cliente,
    productos y total) y la factura PDF adjunta.
  - **Al cliente**: la *Factura de venta* con el PDF adjunto (si tiene correo
    registrado en su ficha).

  Solo se muestra un mensaje de éxito con el total de la venta; si algún envío
  falla, el mismo mensaje añade el aviso. También hay botones *Factura PDF* y
  *Enviar por correo* en la pestaña **Historial de ventas** para regenerar o
  reenviar.
- **Reportes**: selector **Ventas / Compras** en la pantalla de Reportes (el rol
  VENDEDOR solo ve **Ventas**). Los botones *Exportar informe PDF* y *Enviar
  informe por correo* generan el informe del período filtrado (incluye las
  gráficas de pantalla). El informe de ventas trae el detalle por vendedor; el de
  compras, el detalle por proveedor.

Si el correo no está configurado, el PDF **se genera igualmente** y la aplicación
avisa de que falta configurar el SMTP.

## Configuración del correo (SMTP)

Edita `CIAlmaseg\App.config` (se copia a `dist\CIAlmaseg\CIAlmaseg.exe.config`):

```xml
<add key="CorreoSmtpHost" value="smtp.gmail.com" />
<add key="CorreoSmtpPuerto" value="587" />
<add key="CorreoSmtpUsuario" value="miguelzk232@gmail.com" />
<add key="CorreoSmtpClave" value="contraseña-de-aplicación" />
<add key="CorreoSmtpDesde" value="miguelzk232@gmail.com" />
<add key="CorreoAdmin" value="miguelzk232@gmail.com" />
```

Cada valor puede sobrescribirse con una variable de entorno (tiene prioridad):

| App.config | Variable de entorno |
| --- | --- |
| `CorreoSmtpHost` | `CIALMASEG_SMTP_HOST` |
| `CorreoSmtpPuerto` | `CIALMASEG_SMTP_PUERTO` |
| `CorreoSmtpUsuario` | `CIALMASEG_SMTP_USUARIO` |
| `CorreoSmtpClave` | `CIALMASEG_SMTP_CLAVE` |
| `CorreoSmtpDesde` | `CIALMASEG_SMTP_DESDE` |
| `CorreoAdmin` | `CIALMASEG_CORREO_ADMIN` |

Con Gmail usa una **contraseña de aplicación** (no tu contraseña normal) y con
Outlook/Hotmail la opción SMTP. El envío usa SSL en el puerto indicado.

## Scripts disponibles

| Script | Descripción |
| --- | --- |
| `scripts\start.ps1` | Prepara la base, compila si hace falta y abre la aplicación. Usa `-SkipApp` para no abrirla. |
| `scripts\init-db.ps1` | Inicia LocalDB, crea la base si no existe y aplica migraciones. |
| `scripts\build-app.ps1` | Restaura los paquetes NuGet, compila la solución y copia el resultado a `dist\CIAlmaseg`. |
| `scripts\restore-packages.ps1` | Descarga QuestPDF y sus dependencias a `packages\` si faltan. |
| `scripts\run-app.ps1` | Abre el ejecutable ya compilado. |
| `scripts\stop.ps1` | Detiene LocalDB. Los datos se conservan. |
| `scripts\reset-db.ps1` | Elimina la base y vuelve a cargar los datos de demostración. Pierdes los cambios actuales; pide confirmación y acepta `-Force` para omitirla. |

## Base de datos

- Instancia: `(localdb)\MSSQLLocalDB`
- Base de datos: `Ci.Almaseg.Ferreteria.Final`
- Esquema: `tbl`
- Script principal: `database\Ci.Almaseg.Ferreteria.Final_Datos.sql`
- Migraciones: `database\migrations`

La cadena de conexión está en `CIAlmaseg\App.config`:

```text
Data Source=(LocalDB)\MSSQLLocalDB;Initial Catalog=Ci.Almaseg.Ferreteria.Final;Integrated Security=True;Encrypt=False;Connect Timeout=10
```

La autenticación usa la cuenta de Windows (`Integrated Security=True`), por eso no
hay usuario ni contraseña de SQL en el archivo.

### Usar otro servidor SQL

Puedes sobrescribir la conexión con la variable de entorno
`CIALMASEG_CONNECTION_STRING`:

```powershell
$env:CIALMASEG_CONNECTION_STRING = "Data Source=MI-SERVIDOR;Initial Catalog=Ci.Almaseg.Ferreteria.Final;User Id=usuario;Password=clave;TrustServerCertificate=True"
.\scripts\run-app.ps1
```

La variable tiene prioridad sobre `App.config` y sirve tanto para LocalDB como para
un SQL Server completo.

## Estructura del proyecto

```text
CIAlmaseg\
  CIAlmaseg\        Proyecto WinForms (.NET Framework 4.8)
  packages\         Paquetes NuGet (QuestPDF y dependencias)
  database\         Script de creación y datos + migraciones
  scripts\          Automatización local (LocalDB, compilación y ejecución)
  dist\             Salida compilada (se genera, no se versiona)
  iniciar.cmd       Lanzador de doble clic
  CIAlmaseg.slnx    Solución
```

## Solución de problemas

**No se encontró MSBuild.**
Instala Visual Studio con la carga de trabajo ".NET desktop development" o las
Build Tools de Visual Studio.

**"La instancia LocalDB no está disponible".**
Ejecuta:

```powershell
sqllocaldb start MSSQLLocalDB
.\scripts\init-db.ps1
```

**"La base de datos no existe".**
Ejecuta `.\scripts\init-db.ps1`. Si el problema continúa, revisa que `sqlcmd`
pueda conectarse con `sqlcmd -S "(localdb)\MSSQLLocalDB" -E -Q "SELECT 1"`.

**El login falla con una base creada anteriormente.**
La base antigua guardaba las contraseñas en texto plano. `init-db.ps1` aplica la
migración que las convierte a SHA-256. Si aun así falla, restaura los datos demo con
`.\scripts\reset-db.ps1`.

**Quiero empezar de cero.**
Ejecuta `.\scripts\reset-db.ps1` y confirma con `SI`. Esto elimina la base y vuelve
a cargar los datos de demostración, así que **borra todos los datos actuales,
incluidas las modificaciones que hayas hecho**.

**Errores inesperados de la aplicación.**
Revisa el archivo de log en `%LOCALAPPDATA%\CIAlmaseg\logs`.

## Alcance actual

- Funcional: inicio de sesión por roles (administrador y vendedor), panel
  administrativo, categorías, productos, proveedores, clientes, compras, ventas,
  reportes y catálogo.
- Facturas de venta en PDF; envío automático del informe de la venta al
  administrador y de la factura al cliente.
- Informes de ventas y compras en PDF con envío por correo al administrador.
- Rol VENDEDOR con módulos restringidos e informes solo de ventas.

## Notas

- No se usan librerías externas de interfaz. QuestPDF se usa solo para generar
  los PDF (licencia Community).
- Las contraseñas de demostración se guardan como SHA-256 sin sal. Para producción
  se recomienda usar un esquema con sal (PBKDF2, bcrypt o similar).
- El proyecto no requiere Docker.
