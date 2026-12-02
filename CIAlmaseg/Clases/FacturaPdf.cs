using System;
using System.Data;
using System.Data.SqlClient;
using System.IO;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CIAlmaseg.Clases
{
    /* Genera la factura de venta en PDF con QuestPDF.
       Se guarda en %LOCALAPPDATA%\CIAlmaseg\facturas\VENTA-000123.pdf
       y devuelve la ruta del archivo. */
    public static class FacturaPdf
    {
        private const string ColorMarca = "#0E2A47";
        private const string ColorAcento = "#F59E0B";
        private const string ColorTexto = "#0F172A";
        private const string ColorSuave = "#64748B";
        private const string ColorBorde = "#E2E8F0";
        private const string ColorFila = "#F8FAFC";

        public static string CarpetaFacturas
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "CIAlmaseg",
                    "facturas");
            }
        }

        public static string RutaDe(int idVenta)
        {
            return Path.Combine(CarpetaFacturas, "VENTA-" + idVenta.ToString("D5") + ".pdf");
        }

        /* Correo del cliente de la venta (vacío si no tiene registrado). */
        public static string CorreoDelCliente(int idVenta)
        {
            const string consulta = @"
SELECT ISNULL(c.correo, '')
FROM tbl.venta v
INNER JOIN tbl.cliente c ON c.id_cliente = v.id_cliente
WHERE v.id_venta = @venta;";

            using (SqlConnection conexion = new Conexion().AbrirConexion())
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.AddWithValue("@venta", idVenta);
                object resultado = comando.ExecuteScalar();
                return resultado == null || resultado == DBNull.Value
                    ? string.Empty
                    : resultado.ToString().Trim();
            }
        }

        public static string Generar(int idVenta)
        {
            QuestPDF.Settings.License = LicenseType.Community;

            DataTable cabecera = ConsultarCabecera(idVenta);
            DataTable detalle = ConsultarDetalle(idVenta);

            if (cabecera.Rows.Count == 0)
            {
                throw new InvalidOperationException("No existe la venta #" + idVenta + ".");
            }

            DataRow venta = cabecera.Rows[0];
            Directory.CreateDirectory(CarpetaFacturas);
            string ruta = RutaDe(idVenta);

            DateTime fecha = Convert.ToDateTime(venta["fecha"]);
            decimal total = Convert.ToDecimal(venta["total"]);
            string estado = venta["estado"].ToString();
            string cliente = venta["cliente"].ToString();
            string clienteDoc = venta["cliente_documento"].ToString();
            string clienteDireccion = NullATexto(venta["cliente_direccion"]);
            string clienteCiudad = NullATexto(venta["cliente_ciudad"]);
            string clienteCorreo = NullATexto(venta["cliente_correo"]);
            string empleado = venta["empleado"].ToString();
            string observacion = NullATexto(venta["observacion"]);
            string numero = idVenta.ToString("D5");

            Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(1.6f, Unit.Centimetre);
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
                                titulo.Item().Text("FACTURA DE VENTA").FontSize(13).Bold().FontColor("#FFFFFF");
                                titulo.Item().Text("N.º " + numero).FontSize(10).FontColor("#CBD5E1");
                            });
                        });

                        columna.Item().Background(ColorAcento).Height(4);
                    });

                    /* ---------- Contenido ---------- */
                    page.Content().PaddingVertical(18).Column(columna =>
                    {
                        columna.Spacing(14);

                        /* Datos generales */
                        columna.Item().Row(fila =>
                        {
                            fila.RelativeItem().Column(izquierda =>
                            {
                                izquierda.Item().Text("FACTURADO A").FontSize(8).Bold()
                                    .FontColor(ColorSuave);
                                izquierda.Item().Text(cliente).FontSize(12).Bold();
                                izquierda.Item().Text(clienteDoc).FontColor(ColorSuave);
                                if (clienteDireccion.Length > 0)
                                {
                                    izquierda.Item().Text(clienteDireccion).FontColor(ColorSuave);
                                }
                                if (clienteCiudad.Length > 0)
                                {
                                    izquierda.Item().Text(clienteCiudad).FontColor(ColorSuave);
                                }
                                if (clienteCorreo.Length > 0)
                                {
                                    izquierda.Item().Text(clienteCorreo).FontColor(ColorSuave);
                                }
                            });

                            fila.RelativeItem().AlignRight().Column(derecha =>
                            {
                                derecha.Item().Text("INFORMACIÓN DE LA VENTA").FontSize(8).Bold()
                                    .FontColor(ColorSuave);
                                derecha.Item().Text("Fecha: " + fecha.ToString("dd/MM/yyyy HH:mm"))
                                    .FontColor(ColorSuave);
                                derecha.Item().Text("Atendió: " + empleado).FontColor(ColorSuave);
                                derecha.Item().Text("Estado: " + estado).FontColor(ColorSuave);
                            });
                        });

                        /* Tabla de productos */
                        columna.Item().Table(tabla =>
                        {
                            tabla.ColumnsDefinition(columnas =>
                            {
                                columnas.RelativeColumn(1.4f);
                                columnas.RelativeColumn(3.4f);
                                columnas.RelativeColumn(1);
                                columnas.RelativeColumn(1.5f);
                                columnas.RelativeColumn(1.6f);
                            });

                            tabla.Header(encabezado =>
                            {
                                EncabezadoCelda(encabezado.Cell(), "Código");
                                EncabezadoCelda(encabezado.Cell(), "Producto");
                                EncabezadoCeldaDerecha(encabezado.Cell(), "Cant.");
                                EncabezadoCeldaDerecha(encabezado.Cell(), "P. unitario");
                                EncabezadoCeldaDerecha(encabezado.Cell(), "Subtotal");
                            });

                            bool alterna = false;

                            foreach (DataRow item in detalle.Rows)
                            {
                                string fondo = alterna ? ColorFila : "#FFFFFF";
                                alterna = !alterna;

                                CeldaTexto(tabla.Cell().Background(fondo), item["codigo"].ToString(), false);
                                CeldaTexto(tabla.Cell().Background(fondo), item["nombre"].ToString(), false);
                                CeldaDerecha(tabla.Cell().Background(fondo), Convert.ToInt32(item["cantidad"]).ToString("N0"));
                                CeldaDerecha(tabla.Cell().Background(fondo), Tema.FormatearMoneda(Convert.ToDecimal(item["precio_unitario"])));
                                CeldaDerecha(tabla.Cell().Background(fondo), Tema.FormatearMoneda(Convert.ToDecimal(item["subtotal"])), true);
                            }
                        });

                        /* Total y observación */
                        columna.Item().Row(fila =>
                        {
                            fila.RelativeItem().Column(izquierda =>
                            {
                                if (observacion.Length > 0)
                                {
                                    izquierda.Item().Text("OBSERVACIÓN").FontSize(8).Bold()
                                        .FontColor(ColorSuave);
                                    izquierda.Item().Text(observacion).FontColor(ColorSuave);
                                }
                            });

                            fila.AutoItem().Width(230).Border(1).BorderColor(ColorBorde)
                                .Background("#F4F6FA").Padding(12).Row(totalFila =>
                                {
                                    totalFila.RelativeItem().Text("TOTAL").Bold().FontSize(11);
                                    totalFila.AutoItem().Text(Tema.FormatearMoneda(total))
                                        .Bold().FontSize(14).FontColor(ColorMarca);
                                });
                        });
                    });

                    /* ---------- Pie ---------- */
                    page.Footer().PaddingTop(10).Column(columna =>
                    {
                        columna.Item().LineHorizontal(0.5f).LineColor(ColorBorde);
                        columna.Item().PaddingTop(8).Row(fila =>
                        {
                            fila.RelativeItem().Text("Gracias por su compra en CI Almaseg.")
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

        private static string NullATexto(object valor)
        {
            return valor == null || valor == DBNull.Value ? string.Empty : valor.ToString();
        }

        private static void EncabezadoCelda(QuestPDF.Infrastructure.IContainer celda, string texto)
        {
            celda.Background(ColorMarca).Padding(8).Text(texto)
                .FontSize(9).Bold().FontColor("#FFFFFF");
        }

        private static void EncabezadoCeldaDerecha(QuestPDF.Infrastructure.IContainer celda, string texto)
        {
            celda.Background(ColorMarca).Padding(8).AlignRight().Text(texto)
                .FontSize(9).Bold().FontColor("#FFFFFF");
        }

        private static void CeldaTexto(QuestPDF.Infrastructure.IContainer celda, string texto, bool negrita)
        {
            var descriptor = celda.Padding(8).Text(texto).FontSize(9.5F);
            if (negrita)
            {
                descriptor.Bold();
            }
        }

        private static void CeldaDerecha(QuestPDF.Infrastructure.IContainer celda, string texto, bool negrita = false)
        {
            var descriptor = celda.Padding(8).AlignRight().Text(texto).FontSize(9.5F);
            if (negrita)
            {
                descriptor.Bold();
            }
        }

        private static DataTable ConsultarCabecera(int idVenta)
        {
            const string consulta = @"
SELECT v.fecha,
       v.estado,
       v.total,
       v.observacion,
       c.nombre AS cliente,
       c.numero_documento AS cliente_documento,
       c.direccion AS cliente_direccion,
       c.ciudad AS cliente_ciudad,
       c.correo AS cliente_correo,
       e.nombre AS empleado
FROM tbl.venta v
INNER JOIN tbl.cliente c ON c.id_cliente = v.id_cliente
INNER JOIN tbl.empleado e ON e.id_empleado = v.id_empleado
WHERE v.id_venta = @venta;";

            using (SqlConnection conexion = new Conexion().AbrirConexion())
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.AddWithValue("@venta", idVenta);
                SqlDataAdapter adaptador = new SqlDataAdapter(comando);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }

        private static DataTable ConsultarDetalle(int idVenta)
        {
            const string consulta = @"
SELECT p.codigo,
       p.nombre,
       d.cantidad,
       d.precio_unitario,
       d.subtotal
FROM tbl.detalle_venta d
INNER JOIN tbl.producto p ON p.id_producto = d.id_producto
WHERE d.id_venta = @venta
ORDER BY p.nombre;";

            using (SqlConnection conexion = new Conexion().AbrirConexion())
            using (SqlCommand comando = new SqlCommand(consulta, conexion))
            {
                comando.Parameters.AddWithValue("@venta", idVenta);
                SqlDataAdapter adaptador = new SqlDataAdapter(comando);
                DataTable tabla = new DataTable();
                adaptador.Fill(tabla);
                return tabla;
            }
        }
    }
}
