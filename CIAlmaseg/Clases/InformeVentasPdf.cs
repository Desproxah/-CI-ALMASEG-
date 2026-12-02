using System;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace CIAlmaseg.Clases
{
    /* Genera el informe de ventas en PDF (KPIs, gráficas y detalle por
       empleado) para el período consultado en FrmReportes.
       Se guarda en %LOCALAPPDATA%\CIAlmaseg\informes\ y devuelve la ruta. */
    public static class InformeVentasPdf
    {
        private const string ColorMarca = "#0E2A47";
        private const string ColorAcento = "#F59E0B";
        private const string ColorTexto = "#0F172A";
        private const string ColorSuave = "#64748B";
        private const string ColorBorde = "#E2E8F0";
        private const string ColorFila = "#F8FAFC";

        public static string CarpetaInformes
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CIAlmaseg",
                    "informes");
            }
        }

        public static string Generar(DateTime inicio, DateTime fin, int idEmpleado,
            string filtroEmpleado, Image graficoMes, Image graficoEmpleado)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            DataTable resumen;
            DataTable porMes;
            DataTable porEmpleado;

            using (SqlConnection conexion = new Conexion().AbrirConexion())
            {
                resumen = ConsultarResumen(conexion, inicio, fin, idEmpleado);
                porMes = ConsultarPorMes(conexion, inicio, fin, idEmpleado);
                porEmpleado = ConsultarPorEmpleado(conexion, inicio, fin, idEmpleado);
            }

            decimal totalVendido = resumen.Rows.Count > 0
                ? Convert.ToDecimal(resumen.Rows[0]["total"])
                : 0;
            int cantidadVentas = resumen.Rows.Count > 0
                ? Convert.ToInt32(resumen.Rows[0]["cantidad"])
                : 0;
            string mejorEmpleado = resumen.Rows.Count > 0 &&
                resumen.Rows[0]["mejor"] != DBNull.Value
                ? resumen.Rows[0]["mejor"].ToString()
                : "Sin ventas en el período";

            byte[] imagenMes = AImagenPng(graficoMes);
            byte[] imagenEmpleado = AImagenPng(graficoEmpleado);

            Directory.CreateDirectory(CarpetaInformes);
            string ruta = Path.Combine(
                CarpetaInformes,
                "informe-ventas_" + inicio.ToString("yyyy-MM-dd") + "_" +
                fin.ToString("yyyy-MM-dd") + ".pdf");

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.6f, QuestPDF.Infrastructure.Unit.Centimetre);
                    page.DefaultTextStyle(texto => texto
                        .FontSize(10)
                        .FontColor(ColorTexto));

                    /* ---------- Encabezado ---------- */
                    page.Header().Column(columna =>
                    {
                        columna.Item().Background(ColorMarca).Padding(16).Row(fila =>
                        {
                            fila.RelativeItem().Column(marca =>
                            {
                                marca.Item().Text("CI ALMASEG").FontSize(22).Bold().FontColor("#FFFFFF");
                                marca.Item().Text("FERRETERÍA & SUMINISTROS").FontSize(8.5F)
                                    .FontColor("#F59E0B");
                            });

                            fila.AutoItem().AlignRight().Column(titulo =>
                            {
                                titulo.Item().Text("INFORME DE VENTAS").FontSize(13).Bold().FontColor("#FFFFFF");
                                titulo.Item().Text(
                                    inicio.ToString("dd/MM/yyyy") + "  -  " + fin.ToString("dd/MM/yyyy"))
                                    .FontSize(10).FontColor("#CBD5E1");
                            });
                        });

                        columna.Item().Background(ColorAcento).Height(4);
                    });

                    /* ---------- Contenido ---------- */
                    page.Content().PaddingVertical(18).Column(columna =>
                    {
                        columna.Spacing(14);

                        /* Filtro aplicado */
                        columna.Item().Text("Período consultado: " +
                            inicio.ToString("dd/MM/yyyy") + " al " + fin.ToString("dd/MM/yyyy") +
                            "  ·  " + filtroEmpleado)
                            .FontSize(9).FontColor(ColorSuave);

                        /* KPIs */
                        columna.Item().Row(fila =>
                        {
                            Kpi(fila.RelativeItem(), "TOTAL VENDIDO",
                                Tema.FormatearMoneda(totalVendido));
                            fila.RelativeItem().PaddingLeft(8);
                            Kpi(fila.RelativeItem(), "CANTIDAD DE VENTAS",
                                cantidadVentas.ToString("N0"));
                            fila.RelativeItem().PaddingLeft(8);
                            Kpi(fila.RelativeItem(), "MEJOR VENDEDOR", mejorEmpleado);
                        });

                        /* Gráfica por mes */
                        if (imagenMes != null)
                        {
                            columna.Item().Text("VENTAS POR MES").FontSize(9).Bold()
                                .FontColor(ColorMarca);
                            columna.Item().Border(1).BorderColor(ColorBorde).Padding(8)
                                .Image(imagenMes).FitArea();
                        }

                        /* Gráfica por empleado */
                        if (imagenEmpleado != null)
                        {
                            columna.Item().Text("VENTAS POR VENDEDOR").FontSize(9).Bold()
                                .FontColor(ColorMarca);
                            columna.Item().Border(1).BorderColor(ColorBorde).Padding(8)
                                .Image(imagenEmpleado).FitArea();
                        }

                        /* Detalle por empleado */
                        columna.Item().Text("DETALLE POR VENDEDOR").FontSize(9).Bold()
                            .FontColor(ColorMarca);

                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(columnas =>
                            {
                                columnas.RelativeColumn(3);
                                columnas.RelativeColumn(2);
                            });

                            tabla.Header(encabezado =>
                            {
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("Vendedor").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8).AlignRight()
                                    .Text("Total vendido").FontSize(9).Bold().FontColor("#FFFFFF");
                            });

                            bool alterna = false;

                            foreach (DataRow item in porEmpleado.Rows)
                            {
                                string fondo = alterna ? ColorFila : "#FFFFFF";
                                alterna = !alterna;

                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(item["nombre"].ToString()).FontSize(9.5F);
                                tabla.Cell().Background(fondo).Padding(8).AlignRight()
                                    .Text(Tema.FormatearMoneda(Convert.ToDecimal(item["total"])))
                                    .FontSize(9.5F);
                            }

                            if (porEmpleado.Rows.Count == 0)
                            {
                                tabla.Cell().ColumnSpan(2).Padding(8)
                                    .Text("No hay ventas completadas en el período.")
                                    .FontSize(9.5F).FontColor(ColorSuave);
                            }
                        });
                    });

                    /* ---------- Pie ---------- */
                    page.Footer().PaddingTop(10).Column(columna =>
                    {
                        columna.Item().LineHorizontal(0.5f).LineColor(ColorBorde);
                        columna.Item().PaddingTop(8).Row(fila =>
                        {
                            fila.RelativeItem().Text("Informe generado por CI Almaseg.")
                                .FontSize(8.5F).FontColor(ColorSuave);
                            fila.AutoItem().AlignRight().Text(texto =>
                            {
                                texto.DefaultTextStyle(estilo => estilo
                                    .FontSize(8.5F)
                                    .FontColor(ColorSuave));
                                texto.Span("Generado " +
                                    DateTime.Now.ToString("dd/MM/yyyy HH:mm") +
                                    "  ·  Página ");
                                texto.CurrentPageNumber();
                                texto.Span(" de ");
                                texto.TotalPages();
                            });
                        });
                    });
                });
            }).GeneratePdf(ruta);

            return ruta;
        }

        private static void Kpi(QuestPDF.Infrastructure.IContainer contenedor,
            string titulo, string valor)
        {
            contenedor.Border(1).BorderColor(ColorBorde).Background("#F4F6FA")
                .Padding(10).Column(columna =>
                {
                    columna.Item().Text(titulo).FontSize(7.5F).Bold().FontColor(ColorSuave);
                    columna.Item().Text(valor).FontSize(12).Bold().FontColor(ColorMarca);
                });
        }

        private static byte[] AImagenPng(Image imagen)
        {
            if (imagen == null)
            {
                return null;
            }

            using (MemoryStream flujo = new MemoryStream())
            {
                imagen.Save(flujo, ImageFormat.Png);
                return flujo.ToArray();
            }
        }

        private static DataTable ConsultarResumen(SqlConnection conexion,
            DateTime inicio, DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT ISNULL(SUM(v.total), 0) AS total,
       COUNT(v.id_venta) AS cantidad,
       (SELECT TOP (1) e2.nombre
        FROM tbl.venta v2
        INNER JOIN tbl.empleado e2 ON e2.id_empleado = v2.id_empleado
        WHERE v2.estado = 'COMPLETADA'
          AND v2.fecha >= @inicio
          AND v2.fecha < DATEADD(DAY, 1, @fin)" + filtro.Replace("v.id_empleado", "v2.id_empleado") + @"
        GROUP BY e2.nombre
        ORDER BY SUM(v2.total) DESC) AS mejor
FROM tbl.venta v
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtro + ";";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        private static DataTable ConsultarPorMes(SqlConnection conexion,
            DateTime inicio, DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT YEAR(v.fecha) AS anio,
       MONTH(v.fecha) AS numero_mes,
       SUM(v.total) AS total
FROM tbl.venta v
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtro + @"
GROUP BY YEAR(v.fecha), MONTH(v.fecha)
ORDER BY YEAR(v.fecha), MONTH(v.fecha);";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        private static DataTable ConsultarPorEmpleado(SqlConnection conexion,
            DateTime inicio, DateTime fin, int idEmpleado)
        {
            string filtro = idEmpleado > 0
                ? " AND v.id_empleado = @empleado"
                : string.Empty;

            string consulta = @"
SELECT TOP (10) e.nombre,
       SUM(v.total) AS total
FROM tbl.venta v
INNER JOIN tbl.empleado e ON e.id_empleado = v.id_empleado
WHERE v.estado = 'COMPLETADA'
  AND v.fecha >= @inicio
  AND v.fecha < DATEADD(DAY, 1, @fin)" + filtro + @"
GROUP BY e.nombre
ORDER BY SUM(v.total) DESC;";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            if (idEmpleado > 0)
            {
                comando.Parameters.AddWithValue("@empleado", idEmpleado);
            }

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }
    }
}
