using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using System.Windows.Forms.DataVisualization.Charting;
using CIAlmaseg.Clases;

namespace CIAlmaseg
{
    public partial class FrmReportes : Form
    {
        private static readonly string[] Meses =
        {
            "Ene", "Feb", "Mar", "Abr", "May", "Jun",
            "Jul", "Ago", "Sep", "Oct", "Nov", "Dic"
        };

        public FrmReportes()
        {
            InitializeComponent();
            Tema.AutoAplicar(this);

            btnConsultar.Click += btnConsultar_Click;
            cmbTipoInforme.SelectedIndexChanged += cmbTipoInforme_SelectedIndexChanged;

            Tema.EstilizarBoton(btnConsultar, TipoBoton.Primario);
            Tema.EstilizarBoton(btnExportarPdf, TipoBoton.Secundario);
            Tema.EstilizarBoton(btnEnviarInforme, TipoBoton.Primario);
            Tema.EstilizarBoton(btnCerrar, TipoBoton.Secundario);

            ConfigurarGrafico(chtVentasMes);
            ConfigurarGrafico(chtVentasEmpleado);

            dtpFechaInicio.Value = new DateTime(DateTime.Today.Year, 1, 1);
            dtpFechaFin.Value = DateTime.Today;

            CargarEmpleados();

            /* El vendedor solo consulta informes de ventas; el
               selector de Compras es exclusivo del administrador. */
            if (SesionActual.EsVendedor && cmbTipoInforme.Items.Count > 1)
            {
                cmbTipoInforme.Items.RemoveAt(1);
            }

            cmbTipoInforme.SelectedIndex = 0;
            AplicarEtiquetas();
            Consultar();
        }

        private bool EsCompras
        {
            get { return cmbTipoInforme.SelectedIndex == 1; }
        }

        private void cmbTipoInforme_SelectedIndexChanged(object sender, EventArgs e)
        {
            AplicarEtiquetas();
            Consultar();
        }

        /* Ajusta los títulos y las etiquetas según el tipo de informe. */
        private void AplicarEtiquetas()
        {
            bool compras = EsCompras;

            lblTitulo.Text = compras ? "Reportes de compras" : "Reportes de ventas";
            this.Text = compras
                ? "CI Almaseg - Reportes de compras"
                : "CI Almaseg - Reportes de ventas";
            label1.Text = compras ? "Total comprado" : "Total vendido";
            label5.Text = compras ? " Compras realizadas" : " Ventas realizadas";
            label3.Text = compras
                ? "Proveedor con mayores compras"
                : "Empleado con mayores ventas";
            lblVentasMes.Text = compras ? "Compras por mes" : "Ventas por mes";
            lblVentasEmpleado.Text = compras
                ? "Compras por proveedor"
                : "Ventas por empleado";
            lblEmpleado.Enabled = !compras;
            cmbEmpleado.Enabled = !compras;
        }

        private void ConfigurarGrafico(Chart grafico)
        {
            grafico.BackColor = Tema.Blanco;
            grafico.BorderlineColor = Tema.Borde;
            grafico.BorderlineDashStyle = ChartDashStyle.Solid;
            grafico.Palette = ChartColorPalette.None;

            ChartArea area = grafico.ChartAreas[0];
            area.BackColor = Tema.Blanco;
            area.AxisX.LabelStyle.Font = Tema.Fuente(8.5F);
            area.AxisY.LabelStyle.Font = Tema.Fuente(8.5F);
            area.AxisX.LabelStyle.ForeColor = Tema.TextoSuave;
            area.AxisY.LabelStyle.ForeColor = Tema.TextoSuave;
            area.AxisX.MajorGrid.LineColor = Color.Transparent;
            area.AxisY.MajorGrid.LineColor = Tema.Borde;
            area.AxisX.LineColor = Tema.Borde;
            area.AxisY.LineColor = Tema.Borde;
            area.AxisX.Interval = 1;

            Series serie = grafico.Series[0];
            serie.ChartType = SeriesChartType.Column;
            serie.Color = Tema.Azul;
            serie.IsValueShownAsLabel = true;
            serie["PointWidth"] = "0.65";
            serie.Font = Tema.Fuente(8.5F);
            serie.LabelFormat = "N0";
        }

        private void CargarEmpleados()
        {
            try
            {
                using (SqlConnection conexion = new Conexion().AbrirConexion())
                {
                    string consulta = @"
SELECT id_empleado, nombre
FROM tbl.empleado
WHERE estado = 1
ORDER BY nombre;";

                    SqlDataAdapter adaptador = new SqlDataAdapter(consulta, conexion);
                    DataTable tabla = new DataTable();
                    adaptador.Fill(tabla);

                    DataRow todos = tabla.NewRow();
                    todos["id_empleado"] = 0;
                    todos["nombre"] = "Todos los empleados";
                    tabla.Rows.InsertAt(todos, 0);

                    cmbEmpleado.DataSource = tabla;
                    cmbEmpleado.DisplayMember = "nombre";
                    cmbEmpleado.ValueMember = "id_empleado";
                    cmbEmpleado.SelectedIndex = 0;
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    "No fue posible cargar los empleados:\n\n" + error.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void btnConsultar_Click(object sender, EventArgs e)
        {
            Consultar();
        }

        private void Consultar()
        {
            if (dtpFechaFin.Value.Date < dtpFechaInicio.Value.Date)
            {
                MessageBox.Show("La fecha final debe ser mayor o igual a la inicial.");
                return;
            }

            DateTime inicio = dtpFechaInicio.Value.Date;
            DateTime fin = dtpFechaFin.Value.Date;
            int idEmpleado = cmbEmpleado.SelectedValue == null
                ? 0
                : Convert.ToInt32(cmbEmpleado.SelectedValue);

            try
            {
                using (SqlConnection conexion = new Conexion().AbrirConexion())
                {
                    if (EsCompras)
                    {
                        ConsultarResumenCompras(conexion, inicio, fin, idEmpleado);
                        ConsultarComprasPorMes(conexion, inicio, fin, idEmpleado);
                        ConsultarComprasPorProveedor(conexion, inicio, fin, idEmpleado);
                    }
                    else
                    {
                        ConsultarResumen(conexion, inicio, fin, idEmpleado);
                        ConsultarVentasPorMes(conexion, inicio, fin, idEmpleado);
                        ConsultarVentasPorEmpleado(conexion, inicio, fin, idEmpleado);
                    }
                }
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    "No fue posible consultar los reportes:\n\n" + error.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private void ConsultarResumen(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtroEmpleado = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT ISNULL(SUM(v.total), 0) AS total,
       COUNT(v.id_venta) AS cantidad
FROM tbl.venta v
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtroEmpleado + ";";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                if (lector.Read())
                {
                    lblTotalVendido.Text = Tema.FormatearMoneda(
                        Convert.ToDecimal(lector["total"]));
                    lblCantidadVentas.Text = Convert.ToInt32(lector["cantidad"])
                        .ToString("N0");
                }
            }

            string consultaMejor = @"
SELECT TOP (1)
       e.nombre,
       SUM(v.total) AS total
FROM tbl.venta v
INNER JOIN tbl.empleado e ON e.id_empleado = v.id_empleado
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtroEmpleado + @"
GROUP BY e.nombre
ORDER BY SUM(v.total) DESC;";

            SqlCommand comandoMejor = new SqlCommand(consultaMejor, conexion);
            comandoMejor.Parameters.AddWithValue("@inicio", inicio);
            comandoMejor.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comandoMejor.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            object mejor = comandoMejor.ExecuteScalar();

            lblMejorEmpleado.Text = mejor == null || mejor == DBNull.Value
                ? "Sin ventas en el período"
                : mejor.ToString();
        }

        private void ConsultarVentasPorMes(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtroEmpleado = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT YEAR(v.fecha) AS anio,
       MONTH(v.fecha) AS numero_mes,
       SUM(v.total) AS total
FROM tbl.venta v
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtroEmpleado + @"
GROUP BY YEAR(v.fecha), MONTH(v.fecha)
ORDER BY YEAR(v.fecha), MONTH(v.fecha);";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            Series serie = chtVentasMes.Series[0];
            serie.Points.Clear();

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    int anio = Convert.ToInt32(lector["anio"]);
                    int numeroMes = Convert.ToInt32(lector["numero_mes"]);
                    decimal total = Convert.ToDecimal(lector["total"]);

                    string etiqueta = Meses[numeroMes - 1];

                    if (inicio.Year != fin.Year || anio != inicio.Year)
                    {
                        etiqueta += " " + anio.ToString().Substring(2);
                    }

                    serie.Points.AddXY(etiqueta, total);
                }
            }
        }

        private void ConsultarVentasPorEmpleado(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtroEmpleado = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT TOP (10)
       e.nombre,
       SUM(v.total) AS total
FROM tbl.venta v
INNER JOIN tbl.empleado e ON e.id_empleado = v.id_empleado
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtroEmpleado + @"
GROUP BY e.nombre
ORDER BY SUM(v.total) DESC;";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            Series serie = chtVentasEmpleado.Series[0];
            serie.Points.Clear();

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    string nombre = lector["nombre"].ToString();
                    decimal total = Convert.ToDecimal(lector["total"]);

                    DataPoint punto = new DataPoint();
                    punto.SetValueXY(nombre, total);
                    punto.Color = Tema.Marino;
                    serie.Points.Add(punto);
                }
            }
        }

        /* ===================== COMPRAS ===================== */

        private void ConsultarResumenCompras(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND c.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT ISNULL(SUM(c.total), 0) AS total,
       COUNT(c.id_compra) AS cantidad
FROM tbl.compra c
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)" + filtro + ";";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                if (lector.Read())
                {
                    lblTotalVendido.Text = Tema.FormatearMoneda(
                        Convert.ToDecimal(lector["total"]));
                    lblCantidadVentas.Text = Convert.ToInt32(lector["cantidad"])
                        .ToString("N0");
                }
            }

            string consultaMejor = @"
SELECT TOP (1)
       p.razon_social
FROM tbl.compra c
INNER JOIN tbl.proveedor p ON p.id_proveedor = c.id_proveedor
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)" + filtro + @"
GROUP BY p.razon_social
ORDER BY SUM(c.total) DESC;";

            SqlCommand comandoMejor = new SqlCommand(consultaMejor, conexion);
            comandoMejor.Parameters.AddWithValue("@inicio", inicio);
            comandoMejor.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comandoMejor.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            object mejor = comandoMejor.ExecuteScalar();

            lblMejorEmpleado.Text = mejor == null || mejor == DBNull.Value
                ? "Sin compras en el período"
                : mejor.ToString();
        }

        private void ConsultarComprasPorMes(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND c.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT YEAR(c.fecha) AS anio,
       MONTH(c.fecha) AS numero_mes,
       SUM(c.total) AS total
FROM tbl.compra c
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)" + filtro + @"
GROUP BY YEAR(c.fecha), MONTH(c.fecha)
ORDER BY YEAR(c.fecha), MONTH(c.fecha);";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            Series serie = chtVentasMes.Series[0];
            serie.Points.Clear();

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    int anio = Convert.ToInt32(lector["anio"]);
                    int numeroMes = Convert.ToInt32(lector["numero_mes"]);
                    decimal total = Convert.ToDecimal(lector["total"]);

                    string etiqueta = Meses[numeroMes - 1];

                    if (inicio.Year != fin.Year || anio != inicio.Year)
                    {
                        etiqueta += " " + anio.ToString().Substring(2);
                    }

                    serie.Points.AddXY(etiqueta, total);
                }
            }
        }

        private void ConsultarComprasPorProveedor(SqlConnection conexion, DateTime inicio,
            DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND c.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT TOP (10)
       p.razon_social AS nombre,
       SUM(c.total) AS total
FROM tbl.compra c
INNER JOIN tbl.proveedor p ON p.id_proveedor = c.id_proveedor
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)" + filtro + @"
GROUP BY p.razon_social
ORDER BY SUM(c.total) DESC;";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            Series serie = chtVentasEmpleado.Series[0];
            serie.Points.Clear();

            using (SqlDataReader lector = comando.ExecuteReader())
            {
                while (lector.Read())
                {
                    string nombre = lector["nombre"].ToString();
                    decimal total = Convert.ToDecimal(lector["total"]);

                    DataPoint punto = new DataPoint();
                    punto.SetValueXY(nombre, total);
                    punto.Color = Tema.Ambar;
                    serie.Points.Add(punto);
                }
            }
        }

        private void btnCerrar_Click(object sender, EventArgs e)
        {
            this.Close();
        }

        /* ===================== INFORME EN PDF ===================== */

        private void btnExportarPdf_Click(object sender, EventArgs e)
        {
            GenerarInforme(false);
        }

        private void btnEnviarInforme_Click(object sender, EventArgs e)
        {
            GenerarInforme(true);
        }

        /* Genera el informe de ventas en PDF (con las gráficas actuales)
           y, si se pide, lo envía por correo al administrador. */
        private void GenerarInforme(bool enviarPorCorreo)
        {
            if (dtpFechaFin.Value.Date < dtpFechaInicio.Value.Date)
            {
                MessageBox.Show("La fecha final debe ser mayor o igual a la inicial.");
                return;
            }

            try
            {
                DateTime inicio = dtpFechaInicio.Value.Date;
                DateTime fin = dtpFechaFin.Value.Date;
                int idEmpleado = cmbEmpleado.SelectedValue == null
                    ? 0
                    : Convert.ToInt32(cmbEmpleado.SelectedValue);
                string filtroEmpleado = cmbTipoInforme.SelectedIndex == 1
                    ? "Todas las compras"
                    : cmbEmpleado.Text;
                bool compras = EsCompras;

                string ruta;
                string asunto;
                string cuerpo;

                if (compras)
                {
                    ruta = InformeComprasPdf.Generar(inicio, fin);
                    asunto = "Informe de compras " + inicio.ToString("dd/MM/yyyy") +
                        " - " + fin.ToString("dd/MM/yyyy") + " · CI Almaseg";
                    cuerpo = CuerpoInformeHtml(inicio, fin, filtroEmpleado, true);
                }
                else
                {
                    using (Image graficoMes = GraficoAImagen(chtVentasMes))
                    using (Image graficoEmpleado = GraficoAImagen(chtVentasEmpleado))
                    {
                        ruta = InformeVentasPdf.Generar(
                            inicio, fin, idEmpleado, filtroEmpleado,
                            graficoMes, graficoEmpleado);
                    }

                    asunto = "Informe de ventas " + inicio.ToString("dd/MM/yyyy") +
                        " - " + fin.ToString("dd/MM/yyyy") + " · CI Almaseg";
                    cuerpo = CuerpoInformeHtml(inicio, fin, filtroEmpleado, false);
                }

                if (!enviarPorCorreo)
                {
                    System.Diagnostics.Process.Start(ruta);
                    return;
                }

                if (!CorreoService.EstaConfigurado)
                {
                    MessageBox.Show(
                        "Informe generado en:\n" + ruta + "\n\n" +
                        CorreoService.MensajeSinConfigurar,
                        "CI Almaseg",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                CorreoService.Enviar(
                    asunto,
                    cuerpo,
                    ruta,
                    CorreoService.CorreoAdmin);

                MessageBox.Show(
                    "Informe generado y enviado por correo al administrador." +
                    "\n\nArchivo: " + ruta,
                    "CI Almaseg",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (InvalidOperationException error)
            {
                MessageBox.Show(error.Message, "CI Almaseg",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception error)
            {
                MessageBox.Show(
                    "No fue posible generar o enviar el informe:\n\n" + error.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        /* Copia segura de la gráfica a una imagen PNG. */
        private static Image GraficoAImagen(Chart grafico)
        {
            using (MemoryStream flujo = new MemoryStream())
            {
                grafico.SaveImage(flujo, ImageFormat.Png);
                flujo.Position = 0;

                using (Image original = Image.FromStream(flujo))
                {
                    return new Bitmap(original);
                }
            }
        }

        private static string CuerpoInformeHtml(DateTime inicio, DateTime fin,
            string filtroEmpleado, bool compras)
        {
            string tipo = compras ? "compras" : "ventas";
            string detalle = compras
                ? "Adjuntamos el informe de compras del "
                : "Adjuntamos el informe de ventas del ";

            return
                "<div style=\"font-family:Segoe UI,Arial,sans-serif;color:#0F172A;\">" +
                "<div style=\"background:#0E2A47;color:#FFFFFF;padding:16px;\">" +
                "<span style=\"font-size:20px;font-weight:bold;\">CI ALMASEG</span><br/>" +
                "<span style=\"color:#F59E0B;font-size:12px;\">FERRETERÍA &amp; SUMINISTROS</span>" +
                "</div>" +
                "<p style=\"font-size:14px;\">Hola,</p>" +
                "<p style=\"font-size:14px;\">" + detalle +
                "<strong>" + inicio.ToString("dd/MM/yyyy") + "</strong> al <strong>" +
                fin.ToString("dd/MM/yyyy") + "</strong> (" + filtroEmpleado + ").</p>" +
                "<p style=\"font-size:13px;color:#64748B;\">Este mensaje de " + tipo +
                " fue generado automáticamente por la aplicación. " +
                "Responder a este correo no es monitoreado.</p>" +
                "</div>";
        }
    }
}
