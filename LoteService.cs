using System;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class LoteService
    {
        public static ObservableCollection<LoteModel> Lotes { get; } = new();

        // ✅ NUEVO: Método para recargar lotes desde la base de datos (FORZAR REFRESCO)
        public static void RecargarLotesDesdeBD()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("🔄 Recargando lotes desde BD...");

                var lotesTemp = new ObservableCollection<LoteModel>();

                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = @"
                            SELECT 
                                id,
                                galpon,
                                total_gallinas,
                                edad_inicial,
                                raza,
                                fecha_inicio,
                                fecha_fin,
                                activo
                            FROM lotes 
                            ORDER BY id ASC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var lote = new LoteModel
                                {
                                    Id = Convert.ToInt32(reader["id"]),
                                    Galpon = reader["galpon"] == DBNull.Value ? string.Empty : reader["galpon"].ToString(),
                                    TotalGallinas = reader["total_gallinas"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total_gallinas"]),
                                    EdadInicial = reader["edad_inicial"] == DBNull.Value ? 0 : Convert.ToInt32(reader["edad_inicial"]),
                                    Raza = reader["raza"] == DBNull.Value ? string.Empty : reader["raza"].ToString(),
                                    FechaInicio = reader["fecha_inicio"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_inicio"]),
                                    FechaFin = reader["fecha_fin"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_fin"]),
                                    Activo = reader["activo"] == DBNull.Value ? false : Convert.ToInt32(reader["activo"]) == 1
                                };

                                lotesTemp.Add(lote);
                            }
                        }
                    }
                }

                // ✅ Reemplazar la colección existente
                Lotes.Clear();
                foreach (var lote in lotesTemp)
                {
                    Lotes.Add(lote);
                }

                System.Diagnostics.Debug.WriteLine($"✅ Lotes recargados: {Lotes.Count}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error recargando lotes: {ex.Message}");
                throw;
            }
        }

        // ✅ Cargar TODOS los lotes (activos e inactivos) - ORDENADOS POR ID
        public static void CargarTodosLosLotes()
        {
            Lotes.Clear();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT 
                    id,
                    galpon,
                    total_gallinas,
                    edad_inicial,
                    raza,
                    fecha_inicio,
                    fecha_fin,
                    activo
                FROM lotes 
                ORDER BY id ASC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var lote = new LoteModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Galpon = reader["galpon"] == DBNull.Value ? string.Empty : reader["galpon"].ToString(),
                                TotalGallinas = reader["total_gallinas"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total_gallinas"]),
                                EdadInicial = reader["edad_inicial"] == DBNull.Value ? 0 : Convert.ToInt32(reader["edad_inicial"]),
                                Raza = reader["raza"] == DBNull.Value ? string.Empty : reader["raza"].ToString(),
                                FechaInicio = reader["fecha_inicio"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_inicio"]),
                                FechaFin = reader["fecha_fin"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_fin"]),
                                Activo = reader["activo"] == DBNull.Value ? false : Convert.ToInt32(reader["activo"]) == 1
                            };

                            Lotes.Add(lote);
                        }
                    }
                }
            }
        }

        // ✅ Cargar SOLO lotes ACTIVOS - ORDENADOS POR ID
        public static void CargarLotes()
        {
            Lotes.Clear();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT 
                    id,
                    galpon,
                    total_gallinas,
                    edad_inicial,
                    raza,
                    fecha_inicio,
                    fecha_fin,
                    activo
                FROM lotes 
                WHERE activo = 1
                ORDER BY id ASC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var lote = new LoteModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Galpon = reader["galpon"] == DBNull.Value ? string.Empty : reader["galpon"].ToString(),
                                TotalGallinas = reader["total_gallinas"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total_gallinas"]),
                                EdadInicial = reader["edad_inicial"] == DBNull.Value ? 0 : Convert.ToInt32(reader["edad_inicial"]),
                                Raza = reader["raza"] == DBNull.Value ? string.Empty : reader["raza"].ToString(),
                                FechaInicio = reader["fecha_inicio"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_inicio"]),
                                FechaFin = reader["fecha_fin"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_fin"]),
                                Activo = reader["activo"] == DBNull.Value ? false : Convert.ToInt32(reader["activo"]) == 1
                            };

                            Lotes.Add(lote);
                        }
                    }
                }
            }
        }

        // ✅ Guardar lote (Insert o Update) - SIN id_lote
        public static void GuardarLote(LoteModel lote)
        {
            if (lote == null)
            {
                throw new ArgumentNullException(nameof(lote));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (lote.Id > 0)
                    {
                        cmd.CommandText = @"
                            UPDATE lotes SET 
                                galpon = @Galpon,
                                total_gallinas = @TotalGallinas,
                                edad_inicial = @EdadInicial,
                                raza = @Raza,
                                fecha_inicio = @FechaInicio,
                                fecha_fin = @FechaFin,
                                activo = @Activo
                            WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", lote.Id);
                        cmd.Parameters.AddWithValue("@Galpon", lote.Galpon ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@TotalGallinas", lote.TotalGallinas);
                        cmd.Parameters.AddWithValue("@EdadInicial", lote.EdadInicial);
                        cmd.Parameters.AddWithValue("@Raza", lote.Raza ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@FechaInicio", lote.FechaInicio.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@FechaFin", (object?)lote.FechaFin?.ToString("yyyy-MM-dd") ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Activo", lote.Activo ? 1 : 0);

                        cmd.ExecuteNonQuery();
                    }
                    else
                    {
                        cmd.CommandText = @"
                            INSERT INTO lotes (galpon, total_gallinas, edad_inicial, raza, fecha_inicio, fecha_fin, activo)
                            VALUES (@Galpon, @TotalGallinas, @EdadInicial, @Raza, @FechaInicio, @FechaFin, @Activo)";

                        cmd.Parameters.AddWithValue("@Galpon", lote.Galpon ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@TotalGallinas", lote.TotalGallinas);
                        cmd.Parameters.AddWithValue("@EdadInicial", lote.EdadInicial);
                        cmd.Parameters.AddWithValue("@Raza", lote.Raza ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@FechaInicio", lote.FechaInicio.ToString("yyyy-MM-dd"));
                        cmd.Parameters.AddWithValue("@FechaFin", (object?)lote.FechaFin?.ToString("yyyy-MM-dd") ?? DBNull.Value);
                        cmd.Parameters.AddWithValue("@Activo", lote.Activo ? 1 : 0);

                        cmd.ExecuteNonQuery();

                        cmd.CommandText = "SELECT last_insert_rowid()";
                        lote.Id = Convert.ToInt32(cmd.ExecuteScalar());
                    }
                }
            }
        }

        // ✅ Actualizar solo el estado activo/inactivo
        public static void ActualizarEstadoLote(int id, bool activo)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE lotes SET activo = @Activo WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Activo", activo ? 1 : 0);
                    cmd.Parameters.AddWithValue("@Id", id);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ✅ Eliminar lote permanentemente
        public static void EliminarLotePermanentemente(int id)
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
                    cmd.CommandText = "DELETE FROM lotes WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el lote con ID={id}");
                    }
                }
            }
        }

        // ✅ Obtener el próximo ID disponible
        public static int ObtenerProximoId()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(MAX(id), 0) + 1 FROM lotes";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 1 : Convert.ToInt32(result);
                }
            }
        }

        // ✅ Descontar gallinas de un lote (por muerte)
        public static void DescontarGallinas(int idLote, int cantidad)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT total_gallinas FROM lotes WHERE id = @IdLote";
                    cmd.Parameters.AddWithValue("@IdLote", idLote);

                    var result = cmd.ExecuteScalar();
                    var totalActual = result == DBNull.Value ? 0 : Convert.ToInt32(result);

                    if (totalActual < cantidad)
                    {
                        throw new Exception($"⚠️ No hay suficientes gallinas en el lote. Disponibles: {totalActual}, Solicitadas: {cantidad}");
                    }

                    cmd.CommandText = @"
                UPDATE lotes 
                SET total_gallinas = total_gallinas - @Cantidad 
                WHERE id = @IdLote";

                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@Cantidad", cantidad);
                    cmd.Parameters.AddWithValue("@IdLote", idLote);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ✅ Agregar gallinas a un lote (para cuando se elimina muerte)
        public static void AgregarGallinas(int idLote, int cantidad)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                UPDATE lotes 
                SET total_gallinas = total_gallinas + @Cantidad 
                WHERE id = @IdLote";

                    cmd.Parameters.AddWithValue("@Cantidad", cantidad);
                    cmd.Parameters.AddWithValue("@IdLote", idLote);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        // ✅ Obtener total de gallinas de un lote específico
        public static int ObtenerTotalGallinasPorLote(int idLote)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(total_gallinas, 0) FROM lotes WHERE id = @IdLote";
                    cmd.Parameters.AddWithValue("@IdLote", idLote);

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }
    }
}