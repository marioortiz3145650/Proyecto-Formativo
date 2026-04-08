using System;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class ConsumoService
    {
        public static ObservableCollection<ConsumoModel> Consumos { get; } = new();

        // ✅ Cargar consumos desde SQLite
        public static void CargarConsumos()
        {
            Consumos.Clear();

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
                            alimento,
                            cantidad_kg
                        FROM consumos 
                        ORDER BY fecha DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var consumo = new ConsumoModel
                            {
                                // ✅ Usar nombres reales de columnas (minúsculas con guión bajo)
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = reader["fecha"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"] == DBNull.Value
                                    ? string.Empty
                                    : reader["lote"].ToString(),
                                Alimento = reader["alimento"] == DBNull.Value
                                    ? string.Empty
                                    : reader["alimento"].ToString(),
                                CantidadKg = reader["cantidad_kg"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(reader["cantidad_kg"])
                            };

                            
                            Consumos.Add(consumo);
                        }
                    }
                }
            }

            
        }

        // ✅ Guardar consumo (Insert o Update)
        public static void GuardarConsumo(ConsumoModel consumo)
        {
            if (consumo == null)
            {
                throw new ArgumentNullException(nameof(consumo));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (consumo.Id > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                            UPDATE consumos SET 
                                fecha = @Fecha,
                                lote = @Lote,
                                alimento = @Alimento,
                                cantidad_kg = @CantidadKg
                            WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", consumo.Id);
                        cmd.Parameters.AddWithValue("@Fecha", consumo.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", consumo.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Alimento", consumo.Alimento ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@CantidadKg", consumo.CantidadKg);

                        var rowsAffected = cmd.ExecuteNonQuery();
                        
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                            INSERT INTO consumos (fecha, lote, alimento, cantidad_kg)
                            VALUES (@Fecha, @Lote, @Alimento, @CantidadKg)";

                        cmd.Parameters.AddWithValue("@Fecha", consumo.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", consumo.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Alimento", consumo.Alimento ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@CantidadKg", consumo.CantidadKg);

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener ID generado
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        consumo.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        // ✅ Eliminar consumo permanentemente
        public static void EliminarConsumo(int id)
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
                    cmd.CommandText = "DELETE FROM consumos WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el consumo con ID={id}");
                    }
                }
            }
        }

        // ✅ NUEVO: Obtener consumos por fecha
        public static ObservableCollection<ConsumoModel> ObtenerPorFecha(DateTime fecha)
        {
            var lista = new ObservableCollection<ConsumoModel>();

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
                            alimento,
                            cantidad_kg
                        FROM consumos 
                        WHERE date(fecha) = @Fecha
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Fecha", fecha.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var consumo = new ConsumoModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Alimento = reader["alimento"].ToString(),
                                CantidadKg = Convert.ToDouble(reader["cantidad_kg"])
                            };

                            lista.Add(consumo);
                        }
                    }
                }
            }

            return lista;
        }

        // ✅ NUEVO: Obtener consumos por lote
        public static ObservableCollection<ConsumoModel> ObtenerPorLote(string lote)
        {
            var lista = new ObservableCollection<ConsumoModel>();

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
                            alimento,
                            cantidad_kg
                        FROM consumos 
                        WHERE lote = @Lote
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Lote", lote);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var consumo = new ConsumoModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Alimento = reader["alimento"].ToString(),
                                CantidadKg = Convert.ToDouble(reader["cantidad_kg"])
                            };

                            lista.Add(consumo);
                        }
                    }
                }
            }

            return lista;
        }

        // ✅ NUEVO: Obtener total kg consumidos en un período
        public static double ObtenerTotalKgConsumidos(DateTime? fechaInicio = null, DateTime? fechaFin = null)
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
                        SELECT COALESCE(SUM(cantidad_kg), 0) 
                        FROM consumos 
                        {whereClause}";

                    return Convert.ToDouble(cmd.ExecuteScalar());
                }
            }
        }

        // ✅ NUEVO: Obtener consumos agrupados por alimento
        public static Dictionary<string, double> ObtenerConsumoPorAlimento(DateTime? fechaInicio = null, DateTime? fechaFin = null)
        {
            var diccionario = new Dictionary<string, double>();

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
                            alimento,
                            SUM(cantidad_kg) AS total
                        FROM consumos 
                        {whereClause}
                        GROUP BY alimento
                        ORDER BY total DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var alimento = reader["alimento"] == DBNull.Value
                                ? string.Empty
                                : reader["alimento"].ToString();
                            var total = reader["total"] == DBNull.Value
                                ? 0
                                : Convert.ToDouble(reader["total"]);

                            diccionario[alimento] = total;
                        }
                    }
                }
            }

            
            return diccionario;
        }
    }
}