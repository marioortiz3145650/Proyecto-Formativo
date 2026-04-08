using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class TratamientoService
    {
        public static ObservableCollection<Tratamiento> Tratamientos { get; } = new();

        // ✅ Cargar tratamientos desde SQLite
        public static void CargarTratamientos()
        {
            Tratamientos.Clear();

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
                            galpon,
                            nombre,
                            estado,
                            descripcion
                        FROM tratamientos 
                        ORDER BY fecha DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var t = new Tratamiento
                            {
                                // ✅ Usar nombres reales de columnas (minúsculas con guión bajo)
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = reader["fecha"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"] == DBNull.Value
                                    ? string.Empty
                                    : reader["lote"].ToString(),
                                Galpon = reader["galpon"] == DBNull.Value
                                    ? string.Empty
                                    : reader["galpon"].ToString(),
                                Nombre = reader["nombre"] == DBNull.Value
                                    ? string.Empty
                                    : reader["nombre"].ToString(),
                                Estado = reader["estado"] == DBNull.Value
                                    ? string.Empty
                                    : reader["estado"].ToString(),
                                Descripcion = reader["descripcion"] == DBNull.Value
                                    ? string.Empty
                                    : reader["descripcion"].ToString()
                            };

                            
                            Tratamientos.Add(t);
                        }
                    }
                }
            }

            
        }

        // ✅ Guardar tratamiento (Insert o Update)
        public static void GuardarTratamiento(Tratamiento t)
        {
            if (t == null)
            {
                throw new ArgumentNullException(nameof(t));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (t.Id > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                            UPDATE tratamientos SET 
                                fecha = @Fecha,
                                lote = @Lote,
                                galpon = @Galpon,
                                nombre = @Nombre,
                                estado = @Estado,
                                descripcion = @Descripcion
                            WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", t.Id);
                        cmd.Parameters.AddWithValue("@Fecha", t.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", t.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Galpon", t.Galpon ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Nombre", t.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Estado", t.Estado ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Descripcion", (object?)t.Descripcion ?? DBNull.Value);

                        var rowsAffected = cmd.ExecuteNonQuery();
                        
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                            INSERT INTO tratamientos (fecha, lote, galpon, nombre, estado, descripcion)
                            VALUES (@Fecha, @Lote, @Galpon, @Nombre, @Estado, @Descripcion)";

                        cmd.Parameters.AddWithValue("@Fecha", t.Fecha.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@Lote", t.Lote ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Galpon", t.Galpon ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Nombre", t.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Estado", t.Estado ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Descripcion", (object?)t.Descripcion ?? DBNull.Value);

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener ID generado
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        t.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        // ✅ Obtener estadísticas de tratamientos
        public static (int total, int aplicados, int pendientes) ObtenerEstadisticas()
        {
            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    int total, aplicados, pendientes;

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM tratamientos";
                        total = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM tratamientos WHERE estado = 'Aplicado'";
                        aplicados = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM tratamientos WHERE estado = 'Pendiente'";
                        pendientes = Convert.ToInt32(cmd.ExecuteScalar());
                    }

                    
                    return (total, aplicados, pendientes);
                }
            }
            catch (Exception ex)
            {
                
                return (0, 0, 0);
            }
        }

        // ✅ Obtener tratamientos pendientes ordenados por fecha
        public static ObservableCollection<Tratamiento> ObtenerPendientesProximos(int limite = 5)
        {
            var pendientes = new ObservableCollection<Tratamiento>();

            try
            {
                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        // ✅ SIN AS - Usar nombres reales
                        cmd.CommandText = @"
                            SELECT 
                                id,
                                fecha,
                                lote,
                                galpon,
                                nombre,
                                estado,
                                descripcion
                            FROM tratamientos 
                            WHERE estado = 'Pendiente'
                            ORDER BY fecha ASC
                            LIMIT @Limite";

                        cmd.Parameters.AddWithValue("@Limite", limite);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var t = new Tratamiento
                                {
                                    Id = Convert.ToInt32(reader["id"]),
                                    Fecha = reader["fecha"] == DBNull.Value
                                        ? DateTime.Today
                                        : Convert.ToDateTime(reader["fecha"]),
                                    Lote = reader["lote"] == DBNull.Value
                                        ? string.Empty
                                        : reader["lote"].ToString(),
                                    Galpon = reader["galpon"] == DBNull.Value
                                        ? string.Empty
                                        : reader["galpon"].ToString(),
                                    Nombre = reader["nombre"] == DBNull.Value
                                        ? string.Empty
                                        : reader["nombre"].ToString(),
                                    Estado = reader["estado"] == DBNull.Value
                                        ? string.Empty
                                        : reader["estado"].ToString(),
                                    Descripcion = reader["descripcion"] == DBNull.Value
                                        ? string.Empty
                                        : reader["descripcion"].ToString()
                                };

                                pendientes.Add(t);
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"⚠️ Error en pendientes: {ex.Message}");
            }

            return pendientes;
        }

        // ✅ Eliminar tratamiento permanentemente
        public static void EliminarTratamiento(int id)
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
                    cmd.CommandText = "DELETE FROM tratamientos WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();
                   

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el tratamiento con ID={id}");
                    }
                }
            }
        }

        // ✅ NUEVO: Obtener tratamientos por galpón
        public static ObservableCollection<Tratamiento> ObtenerPorGalpon(string galpon)
        {
            var lista = new ObservableCollection<Tratamiento>();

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
                            galpon,
                            nombre,
                            estado,
                            descripcion
                        FROM tratamientos 
                        WHERE galpon = @Galpon
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Galpon", galpon);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var t = new Tratamiento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Galpon = reader["galpon"].ToString(),
                                Nombre = reader["nombre"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Descripcion = reader["descripcion"].ToString()
                            };

                            lista.Add(t);
                        }
                    }
                }
            }

            return lista;
        }

        // ✅ NUEVO: Obtener tratamientos por estado
        public static ObservableCollection<Tratamiento> ObtenerPorEstado(string estado)
        {
            var lista = new ObservableCollection<Tratamiento>();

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
                            galpon,
                            nombre,
                            estado,
                            descripcion
                        FROM tratamientos 
                        WHERE estado = @Estado
                        ORDER BY fecha DESC";

                    cmd.Parameters.AddWithValue("@Estado", estado);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var t = new Tratamiento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"].ToString(),
                                Galpon = reader["galpon"].ToString(),
                                Nombre = reader["nombre"].ToString(),
                                Estado = reader["estado"].ToString(),
                                Descripcion = reader["descripcion"].ToString()
                            };

                            lista.Add(t);
                        }
                    }
                }
            }

            return lista;
        }
    }
}