using System;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class ProduccionService
    {
        public static ObservableCollection<ProduccionModel> Produccion { get; } = new();

        // ✅ Cargar producción desde SQLite
        public static void CargarProduccion()
        {
            Produccion.Clear();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SIN AS - Usar nombres reales de columnas
                    cmd.CommandText = @"
                        SELECT 
                            id,
                            fecha,
                            lote,
                            jumbo,
                            aaa,
                            aa,
                            a,
                            b,
                            c,
                            cantidad_huevos
                        FROM produccion 
                        ORDER BY fecha DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var prod = new ProduccionModel
                            {
                                // ✅ Usar nombres reales de columnas (minúsculas con guión bajo)
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = reader["fecha"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"] == DBNull.Value
                                    ? string.Empty
                                    : reader["lote"].ToString(),
                                Jumbo = reader["jumbo"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["jumbo"]),
                                AAA = reader["aaa"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["aaa"]),
                                AA = reader["aa"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["aa"]),
                                A = reader["a"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["a"]),
                                B = reader["b"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["b"]),
                                C = reader["c"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["c"]),
                                TotalHuevos = reader["cantidad_huevos"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["cantidad_huevos"])
                            };

                            
                            Produccion.Add(prod);
                        }
                    }
                }
            }

            
        }


        public static void GuardarProduccion(ProduccionModel prod)
        {
            if (prod == null)
            {
                throw new ArgumentNullException(nameof(prod));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ CALCULAR cantidad_huevos automáticamente
                    prod.TotalHuevos = prod.Jumbo + prod.AAA + prod.AA + prod.A + prod.B + prod.C;

                    

                    if (prod.Id > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                    UPDATE produccion SET 
                        fecha = @Fecha,
                        lote = @Lote,
                        jumbo = @Jumbo,
                        aaa = @AAA,
                        aa = @AA,
                        a = @A,
                        b = @B,
                        c = @C,
                        cantidad_huevos = @CantidadHuevos
                    WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", prod.Id);
                        cmd.Parameters.AddWithValue("@Fecha", prod.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", prod.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Jumbo", prod.Jumbo);
                        cmd.Parameters.AddWithValue("@AAA", prod.AAA);
                        cmd.Parameters.AddWithValue("@AA", prod.AA);
                        cmd.Parameters.AddWithValue("@A", prod.A);
                        cmd.Parameters.AddWithValue("@B", prod.B);
                        cmd.Parameters.AddWithValue("@C", prod.C);
                        cmd.Parameters.AddWithValue("@CantidadHuevos", prod.TotalHuevos); // ✅ Usar el calculado

                        var rowsAffected = cmd.ExecuteNonQuery();
                        
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                    INSERT INTO produccion (fecha, lote, jumbo, aaa, aa, a, b, c, cantidad_huevos)
                    VALUES (@Fecha, @Lote, @Jumbo, @AAA, @AA, @A, @B, @C, @CantidadHuevos)";

                        cmd.Parameters.AddWithValue("@Fecha", prod.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", prod.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Jumbo", prod.Jumbo);
                        cmd.Parameters.AddWithValue("@AAA", prod.AAA);
                        cmd.Parameters.AddWithValue("@AA", prod.AA);
                        cmd.Parameters.AddWithValue("@A", prod.A);
                        cmd.Parameters.AddWithValue("@B", prod.B);
                        cmd.Parameters.AddWithValue("@C", prod.C);
                        cmd.Parameters.AddWithValue("@CantidadHuevos", prod.TotalHuevos); // ✅ Usar el calculado

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener ID generado
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        prod.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        // ✅ ELIMINAR producción permanentemente
        public static void EliminarProduccion(int id)
        {
            if (id <= 0)
            {
                throw new ArgumentException($"ID inválido: {id}");
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM produccion WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el registro con ID={id}");
                    }
                }
            }
        }

        // ✅ Obtener producción por fecha (para filtros)
        public static ObservableCollection<ProduccionModel> ObtenerPorFecha(DateTime fecha)
        {
            var lista = new ObservableCollection<ProduccionModel>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            id,
                            fecha,
                            lote,
                            jumbo,
                            aaa,
                            aa,
                            a,
                            b,
                            c,
                            cantidad_huevos
                        FROM produccion 
                        WHERE date(fecha) = @Fecha
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Fecha", fecha.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var prod = new ProduccionModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Jumbo = Convert.ToInt32(reader["jumbo"]),
                                AAA = Convert.ToInt32(reader["aaa"]),
                                AA = Convert.ToInt32(reader["aa"]),
                                A = Convert.ToInt32(reader["a"]),
                                B = Convert.ToInt32(reader["b"]),
                                C = Convert.ToInt32(reader["c"]),
                                TotalHuevos = Convert.ToInt32(reader["cantidad_huevos"])
                            };

                            lista.Add(prod);
                        }
                    }
                }
            }

            return lista;
        }

        // ✅ Obtener total de huevos por categoría (para Dashboard)
        public static (int jumbo, int aaa, int aa, int a, int b, int c, int total) ObtenerTotalesPorCategoria(DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    string whereClause = "";
                    if (fechaInicio.HasValue && fechaFin.HasValue)
                    {
                        whereClause = "WHERE date(fecha) BETWEEN @FechaInicio AND @FechaFin";
                        cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Value.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@FechaFin", fechaFin.Value.ToString("yyyy-MM-dd"));
                    }
                    else if (fechaInicio.HasValue)
                    {
                        whereClause = "WHERE date(fecha) = @FechaInicio";
                        cmd.Parameters.AddWithValue("@FechaInicio", fechaInicio.Value.ToString("yyyy-MM-dd"));
                    }

                    cmd.CommandText = $@"
                        SELECT 
                            COALESCE(SUM(jumbo), 0) AS jumbo,
                            COALESCE(SUM(aaa), 0) AS aaa,
                            COALESCE(SUM(aa), 0) AS aa,
                            COALESCE(SUM(a), 0) AS a,
                            COALESCE(SUM(b), 0) AS b,
                            COALESCE(SUM(c), 0) AS c,
                            COALESCE(SUM(cantidad_huevos), 0) AS total
                        FROM produccion 
                        {whereClause}";

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return (
                                Convert.ToInt32(reader["jumbo"]),
                                Convert.ToInt32(reader["aaa"]),
                                Convert.ToInt32(reader["aa"]),
                                Convert.ToInt32(reader["a"]),
                                Convert.ToInt32(reader["b"]),
                                Convert.ToInt32(reader["c"]),
                                Convert.ToInt32(reader["total"])
                            );
                        }
                    }
                }
            }

            return (0, 0, 0, 0, 0, 0, 0);
        }
    }
}