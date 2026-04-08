using System;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class MuerteService
    {
        public static ObservableCollection<MuerteModel> Muertes { get; } = new();

        // ✅ NO cargar automáticamente en el constructor estático
        // static MuerteService() { CargarMuertes(); }

        // ✅ Cargar muertes desde SQLite
        public static void CargarMuertes()
        {
            Muertes.Clear();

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
                            cantidad,
                            causa
                        FROM muertes 
                        ORDER BY fecha DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var muerte = new MuerteModel
                            {
                                // ✅ Usar nombres reales de columnas (minúsculas con guión bajo)
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = reader["fecha"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"] == DBNull.Value
                                    ? string.Empty
                                    : reader["lote"].ToString(),
                                Cantidad = reader["cantidad"] == DBNull.Value
                                    ? 0
                                    : Convert.ToInt32(reader["cantidad"]),
                                Causa = reader["causa"] == DBNull.Value
                                    ? string.Empty
                                    : reader["causa"].ToString()
                            };

                            
                            Muertes.Add(muerte);
                        }
                    }
                }
            }

            
        }

        // ✅ Guardar muerte (Insert o Update)
        public static void GuardarMuerte(MuerteModel muerte)
        {
            if (muerte == null)
            {
                throw new ArgumentNullException(nameof(muerte));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (muerte.Id > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                            UPDATE muertes SET 
                                fecha = @Fecha,
                                lote = @Lote,
                                cantidad = @Cantidad,
                                causa = @Causa
                            WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", muerte.Id);
                        cmd.Parameters.AddWithValue("@Fecha", muerte.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", muerte.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Cantidad", muerte.Cantidad);
                        cmd.Parameters.AddWithValue("@Causa", muerte.Causa ?? (object)DBNull.Value);

                        var rowsAffected = cmd.ExecuteNonQuery();
                        
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                            INSERT INTO muertes (fecha, lote, cantidad, causa)
                            VALUES (@Fecha, @Lote, @Cantidad, @Causa)";

                        cmd.Parameters.AddWithValue("@Fecha", muerte.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", muerte.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Cantidad", muerte.Cantidad);
                        cmd.Parameters.AddWithValue("@Causa", muerte.Causa ?? (object)DBNull.Value);

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener ID generado (SQLite usa last_insert_rowid())
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        muerte.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        // ✅ Eliminar muerte permanentemente
        public static void EliminarMuerte(int id)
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
                    cmd.CommandText = "DELETE FROM muertes WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró la muerte con ID={id}");
                    }
                }
            }
        }

        // ✅ NUEVO: Obtener total de muertes por lote
        public static int ObtenerTotalPorLote(string lote)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT COALESCE(SUM(cantidad), 0) 
                        FROM muertes 
                        WHERE lote = @Lote";

                    cmd.Parameters.AddWithValue("@Lote", lote);

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }

        // ✅ NUEVO: Obtener total de muertes por causa
        public static Dictionary<string, int> ObtenerMuertesPorCausa()
        {
            var diccionario = new Dictionary<string, int>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            COALESCE(causa, 'Sin especificar') AS causa,
                            SUM(cantidad) AS total
                        FROM muertes 
                        GROUP BY causa
                        ORDER BY total DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var causa = reader["causa"] == DBNull.Value
                                ? "Sin especificar"
                                : reader["causa"].ToString();
                            var total = reader["total"] == DBNull.Value
                                ? 0
                                : Convert.ToInt32(reader["total"]);

                            diccionario[causa] = total;
                        }
                    }
                }
            }

            
            return diccionario;
        }

        // ✅ NUEVO: Obtener muertes por fecha
        public static ObservableCollection<MuerteModel> ObtenerPorFecha(DateTime fecha)
        {
            var lista = new ObservableCollection<MuerteModel>();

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
                            cantidad,
                            causa
                        FROM muertes 
                        WHERE date(fecha) = @Fecha
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Fecha", fecha.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var muerte = new MuerteModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Cantidad = Convert.ToInt32(reader["cantidad"]),
                                Causa = reader["causa"].ToString()
                            };

                            lista.Add(muerte);
                        }
                    }
                }
            }

            return lista;
        }

        // ✅ NUEVO: Obtener suma total de muertes
        public static int ObtenerTotalMuertes()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad), 0) FROM muertes";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }
    }
}