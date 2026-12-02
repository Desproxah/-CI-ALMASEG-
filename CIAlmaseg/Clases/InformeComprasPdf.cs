using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace CIAlmaseg.Clases
{
    /* Genera el informe de compras en PDF (KPIs, detalle por proveedor y
       listado de compras) para el período indicado.
       Se guarda en %LOCALAPPDATA%\CIAlmaseg\informes\ y devuelve la ruta. */
    public static class InformeComprasPdf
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

        public static string Generar(DateTime inicio, DateTime fin)
        {
            QuestPDF.Settings.License = QuestPDF.Infrastructure.LicenseType.Community;

            DataTable resumen;
            DataTable porProveedor;
            DataTable listado;

            using (SqlConnection conexion = new Conexion().AbrirConexion())
            {
                resumen = ConsultarResumen(conexion, inicio, fin);
                porProveedor = ConsultarPorProveedor(conexion, inicio, fin);
                listado = ConsultarListado(conexion, inicio, fin);
            }

            decimal totalComprado = resumen.Rows.Count > 0
                ? Convert.ToDecimal(resumen.Rows[0]["total"])
                : 0;
            int cantidadCompras = resumen.Rows.Count > 0
                ? Convert.ToInt32(resumen.Rows[0]["cantidad"])
                : 0;
            string mejorProveedor = resumen.Rows.Count > 0 &&
                resumen.Rows[0]["mejor"] != DBNull.Value
                ? resumen.Rows[0]["mejor"].ToString()
                : "Sin compras en el período";

            Directory.CreateDirectory(CarpetaInformes);
            string ruta = Path.Combine(
                CarpetaInformes,
                "informe-compras_" + inicio.ToString("yyyy-MM-dd") + "_" +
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
                                titulo.Item().Text("INFORME DE COMPRAS").FontSize(13).Bold().FontColor("#FFFFFF");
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

                        columna.Item().Text("Período consultado: " +
                            inicio.ToString("dd/MM/yyyy") + " al " + fin.ToString("dd/MM/yyyy"))
                            .FontSize(9).FontColor(ColorSuave);

                        /* KPIs */
                        columna.Item().Row(fila =>
                        {
                            Kpi(fila.RelativeItem(), "TOTAL COMPRADO",
                                Tema.FormatearMoneda(totalComprado));
                            fila.RelativeItem().PaddingLeft(8);
                            Kpi(fila.RelativeItem(), "CANTIDAD DE COMPRAS",
                                cantidadCompras.ToString("N0"));
                            fila.RelativeItem().PaddingLeft(8);
                            Kpi(fila.RelativeItem(), "MEJOR PROVEEDOR", mejorProveedor);
                        });

                        /* Detalle por proveedor */
                        columna.Item().Text("COMPRAS POR PROVEEDOR").FontSize(9).Bold()
                            .FontColor(ColorMarca);

                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(columnas =>
                            {
                                columnas.RelativeColumn(3);
                                columnas.RelativeColumn(1);
                                columnas.RelativeColumn(2);
                            });

                            tabla.Header(encabezado =>
                            {
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("Proveedor").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8).AlignCenter()
                                    .Text("Compras").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8).AlignRight()
                                    .Text("Total").FontSize(9).Bold().FontColor("#FFFFFF");
                            });

                            bool alterna = false;

                            foreach (DataRow item in porProveedor.Rows)
                            {
                                string fondo = alterna ? ColorFila : "#FFFFFF";
                                alterna = !alterna;

                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(item["proveedor"].ToString()).FontSize(9.5F);
                                tabla.Cell().Background(fondo).Padding(8).AlignCenter()
                                    .Text(Convert.ToInt32(item["compras"]).ToString("N0"))
                                    .FontSize(9.5F);
                                tabla.Cell().Background(fondo).Padding(8).AlignRight()
                                    .Text(Tema.FormatearMoneda(Convert.ToDecimal(item["total"])))
                                    .FontSize(9.5F);
                            }

                            if (porProveedor.Rows.Count == 0)
                            {
                                tabla.Cell().ColumnSpan(3).Padding(8)
                                    .Text("No hay compras registradas en el período.")
                                    .FontSize(9.5F).FontColor(ColorSuave);
                            }
                        });

                        /* Listado de compras */
                        columna.Item().Text("DETALLE DE COMPRAS").FontSize(9).Bold()
                            .FontColor(ColorMarca);

                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(columnas =>
                            {
                                columnas.RelativeColumn(1);
                                columnas.RelativeColumn(2);
                                columnas.RelativeColumn(3);
                                columnas.RelativeColumn(2);
                                columnas.RelativeColumn(2);
                            });

                            tabla.Header(encabezado =>
                            {
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("N°").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("Fecha").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("Proveedor").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8)
                                    .Text("Estado").FontSize(9).Bold().FontColor("#FFFFFF");
                                encabezado.Cell().Background(ColorMarca).Padding(8).AlignRight()
                                    .Text("Total").FontSize(9).Bold().FontColor("#FFFFFF");
                            });

                            bool alterna = false;

                            foreach (DataRow item in listado.Rows)
                            {
                                string fondo = alterna ? ColorFila : "#FFFFFF";
                                alterna = !alterna;

                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(Convert.ToInt32(item["compra"]).ToString("D5"))
                                    .FontSize(9F);
                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(Convert.ToDateTime(item["fecha"]).ToString("dd/MM/yyyy"))
                                    .FontSize(9F);
                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(item["proveedor"].ToString()).FontSize(9F);
                                tabla.Cell().Background(fondo).Padding(8)
                                    .Text(item["estado"].ToString()).FontSize(9F);
                                tabla.Cell().Background(fondo).Padding(8).AlignRight()
                                    .Text(Tema.FormatearMoneda(Convert.ToDecimal(item["total"])))
                                    .FontSize(9F);
                            }

                            if (listado.Rows.Count == 0)
                            {
                                tabla.Cell().ColumnSpan(5).Padding(8)
                                    .Text("No hay compras registradas en el período.")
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

        private static DataTable ConsultarResumen(SqlConnection conexion,
            DateTime inicio, DateTime fin)
        {
            const string consulta = @"
SELECT ISNULL(SUM(c.total), 0) AS total,
       COUNT(c.id_compra) AS cantidad,
       (SELECT TOP (1) p2.razon_social
        FROM tbl.compra c2
        INNER JOIN tbl.proveedor p2 ON p2.id_proveedor = c2.id_proveedor
        WHERE c2.fecha >= @inicio
          AND c2.fecha < DATEADD(DAY, 1, @fin)
        GROUP BY p2.razon_social
        ORDER BY SUM(c2.total) DESC) AS mejor
FROM tbl.compra c
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin);";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        private static DataTable ConsultarPorProveedor(SqlConnection conexion,
            DateTime inicio, DateTime fin)
        {
            const string consulta = @"
SELECT TOP (10) p.razon_social AS proveedor,
       COUNT(c.id_compra) AS compras,
       SUM(c.total) AS total
FROM tbl.compra c
INNER JOIN tbl.proveedor p ON p.id_proveedor = c.id_proveedor
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)
GROUP BY p.razon_social
ORDER BY SUM(c.total) DESC;";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }

        private static DataTable ConsultarListado(SqlConnection conexion,
            DateTime inicio, DateTime fin)
        {
            const string consulta = @"
SELECT TOP (50) c.id_compra AS compra,
       c.fecha,
       p.razon_social AS proveedor,
       c.estado,
       c.total
FROM tbl.compra c
INNER JOIN tbl.proveedor p ON p.id_proveedor = c.id_proveedor
WHERE c.fecha >= @inicio
  AND c.fecha < DATEADD(DAY, 1, @fin)
ORDER BY c.fecha DESC, c.id_compra DESC;";

            SqlCommand comando = new SqlCommand(consulta, conexion);
            comando.Parameters.AddWithValue("@inicio", inicio);
            comando.Parameters.AddWithValue("@fin", fin);

            SqlDataAdapter adaptador = new SqlDataAdapter(comando);
            DataTable tabla = new DataTable();
            adaptador.Fill(tabla);
            return tabla;
        }
    }
}
