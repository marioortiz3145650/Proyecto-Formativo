using System;
using System.Collections.Generic;
using Microsoft.Data.Sqlite;

namespace login
{
    public class InventarioService
    {
        // ✅ Total de gallinas en lotes activos
        public int ObtenerTotalGallinas()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SQLite: Usar 1 en lugar de true
                    cmd.CommandText = "SELECT COALESCE(SUM(total_gallinas), 0) FROM lotes WHERE activo = 1";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }

        // ✅ Total de huevos producidos (histórico)
        public int ObtenerTotalHuevos()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_huevos), 0) FROM produccion";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }

        // ✅ Alimento disponible en inventario
        public double ObtenerAlimentoDisponible()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_kg), 0) FROM alimentos";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToDouble(result);
                }
            }
        }

        // ✅ Lista de lotes activos - SIN AS, sin ::timestamp
        public List<LoteModel> ObtenerLotesActivos()
        {
            var lista = new List<LoteModel>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SQLite: Sin AS, sin ::timestamp, usar 1 en lugar de true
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
                        ORDER BY galpon";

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

                            lista.Add(lote);
                        }
                    }
                }
            }

            
            return lista;
        }

        // ✅ Lista de alimentos - SIN AS, sin ::timestamp
        public List<Alimento> ObtenerAlimentos()
        {
            var lista = new List<Alimento>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SQLite: Sin AS, sin ::timestamp, usar fecha_registro
                    cmd.CommandText = @"
                        SELECT 
                            id,
                            nombre,
                            cantidad_kg,
                            precio_kg,
                            fecha_registro
                        FROM alimentos 
                        ORDER BY nombre";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var alimento = new Alimento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"] == DBNull.Value ? string.Empty : reader["nombre"].ToString(),
                                CantidadKg = reader["cantidad_kg"] == DBNull.Value ? 0 : Convert.ToDouble(reader["cantidad_kg"]),
                                PrecioKg = reader["precio_kg"] == DBNull.Value ? 0 : Convert.ToDouble(reader["precio_kg"]),
                                Fecha = reader["fecha_registro"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_registro"])
                            };

                            lista.Add(alimento);
                        }
                    }
                }
            }

            
            return lista;
        }

        // ✅ Resumen rápido para dashboard
        public (int gallinas, int huevos, double alimento) ObtenerResumenRapido()
        {
            int gallinas, huevos;
            double alimento;

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(total_gallinas), 0) FROM lotes WHERE activo = 1";
                    var result = cmd.ExecuteScalar();
                    gallinas = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_huevos), 0) FROM produccion";
                    var result = cmd.ExecuteScalar();
                    huevos = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_kg), 0) FROM alimentos";
                    var result = cmd.ExecuteScalar();
                    alimento = result == DBNull.Value ? 0 : Convert.ToDouble(result);
                }
            }

            return (gallinas, huevos, alimento);
        }

        // ✅ NUEVO: Obtener valor total del inventario (precio × cantidad)
        public double ObtenerValorTotalInventario()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT COALESCE(SUM(cantidad_kg * precio_kg), 0) 
                        FROM alimentos";

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToDouble(result);
                }
            }
        }

        // ✅ NUEVO: Obtener alimentos próximos a vencer (en los próximos 30 días)
        public List<Alimento> ObtenerAlimentosPorVencer(int dias = 30)
        {
            var lista = new List<Alimento>();
            var fechaLimite = DateTime.Today.AddDays(dias);

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            id,
                            nombre,
                            cantidad_kg,
                            precio_kg,
                            fecha_registro
                        FROM alimentos 
                        WHERE date(fecha_registro) <= date(@FechaLimite)
                        ORDER BY fecha_registro ASC
                        LIMIT 10";

                    cmd.Parameters.AddWithValue("@FechaLimite", fechaLimite.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Alimento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"].ToString(),
                                CantidadKg = Convert.ToDouble(reader["cantidad_kg"]),
                                PrecioKg = Convert.ToDouble(reader["precio_kg"]),
                                Fecha = Convert.ToDateTime(reader["fecha_registro"])
                            });
                        }
                    }
                }
            }

            return lista;
        }


        // ✅ NUEVO: Obtener lotes con baja producción
        public List<LoteModel> ObtenerLotesBajaProduccion(int minimoHuevos = 100)
        {
            var lista = new List<LoteModel>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            l.id,
                            l.id_lote,
                            l.galpon,
                            l.total_gallinas,
                            l.edad_inicial,
                            l.raza,
                            l.fecha_inicio,
                            l.fecha_fin,
                            l.activo,
                            COALESCE(SUM(p.cantidad_huevos), 0) AS total_produccion
                        FROM lotes l
                        LEFT JOIN produccion p ON l.id_lote = p.lote
                        WHERE l.activo = 1
                        GROUP BY l.id
                        HAVING total_produccion < @Minimo
                        ORDER BY total_produccion ASC";

                    cmd.Parameters.AddWithValue("@Minimo", minimoHuevos);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new LoteModel
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Galpon = reader["galpon"].ToString(),
                                TotalGallinas = Convert.ToInt32(reader["total_gallinas"]),
                                EdadInicial = Convert.ToInt32(reader["edad_inicial"]),
                                Raza = reader["raza"].ToString(),
                                FechaInicio = Convert.ToDateTime(reader["fecha_inicio"]),
                                FechaFin = reader["fecha_fin"] == DBNull.Value ? null : Convert.ToDateTime(reader["fecha_fin"]),
                                Activo = Convert.ToInt32(reader["activo"]) == 1
                            });
                        }
                    }
                }
            }

            
            return lista;
        }
        // ✅ NUEVO: Verificar si la tabla produccion existe
        public bool TablaProduccionExiste()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                SELECT name FROM sqlite_master 
                WHERE type='table' AND name='produccion'";

                    var result = cmd.ExecuteScalar();
                    var existe = result != null;

                    
                    return existe;
                }
            }
        }

        // ✅ NUEVO: Obtener conteo de registros en produccion
        public int ObtenerCantidadRegistrosProduccion()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM produccion";

                    
                        var result = cmd.ExecuteScalar();
                        var count = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                        
                        return count;
                    
                     
                }
            }
        }

        // ✅ NUEVO: Verificar estructura de la tabla produccion
        public List<string> ObtenerColumnasProduccion()
        {
            var columnas = new List<string>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "PRAGMA table_info(produccion)";

                    try
                    {
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var nombreColumna = reader["name"].ToString();
                                columnas.Add(nombreColumna);
                                
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"❌ Error al obtener columnas: {ex.Message}");
                    }
                }
            }

            return columnas;
        }

        
        public int ObtenerTotalHuevosConDebug()
        {
            
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_huevos), 0) FROM produccion";

                    

                    try
                    {
                        var result = cmd.ExecuteScalar();
                        

                        var total = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                        

                        return total;
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"❌ Error en consulta: {ex.Message}");
                        
                        return 0;
                    }
                }
            }
        }

        // ========== ✅ MÉTODOS PARA REPORTES ==========

        public List<ReporteLoteDTO> ObtenerLotesActivosParaReporte(DateTime? desde, DateTime? hasta)
        {
            var lista = new List<ReporteLoteDTO>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    string sql = @"
                        SELECT 
                            galpon,
                            raza,
                            total_gallinas,
                            fecha_inicio,
                            CASE WHEN activo = 1 THEN 'Activo' ELSE 'Inactivo' END as estado
                        FROM lotes 
                        WHERE 1=1";

                    if (desde.HasValue)
                        sql += " AND date(fecha_inicio) >= date(@Desde)";

                    if (hasta.HasValue)
                        sql += " AND date(fecha_inicio) <= date(@Hasta)";

                    sql += " ORDER BY galpon";

                    cmd.CommandText = sql;

                    if (desde.HasValue)
                        cmd.Parameters.AddWithValue("@Desde", desde.Value.ToString("yyyy-MM-dd"));

                    if (hasta.HasValue)
                        cmd.Parameters.AddWithValue("@Hasta", hasta.Value.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new ReporteLoteDTO
                            {
                                Galpon = reader["galpon"].ToString(),
                                Raza = reader["raza"].ToString(),
                                TotalGallinas = Convert.ToInt32(reader["total_gallinas"]),
                                FechaInicio = Convert.ToDateTime(reader["fecha_inicio"]),
                                Estado = reader["estado"].ToString()
                            });
                        }
                    }
                }
            }

            return lista;
        }

        public List<ReporteConsumoAlimentoDTO> ObtenerConsumoAlimentoParaReporte(DateTime? desde, DateTime? hasta)
        {
            var lista = new List<ReporteConsumoAlimentoDTO>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ Verificar estructura real de tablas
                    string sql = @"
                SELECT 
                    a.nombre as nombre_alimento,
                    c.cantidad_kg,
                    c.fecha,
                    c.lote
                FROM consumos c
                LEFT JOIN alimentos a ON c.alimento = a.nombre
                WHERE 1=1";

                    if (desde.HasValue)
                        sql += " AND date(c.fecha) >= date(@Desde)";

                    if (hasta.HasValue)
                        sql += " AND date(c.fecha) <= date(@Hasta)";

                    sql += " ORDER BY c.fecha DESC";

                    cmd.CommandText = sql;

                    if (desde.HasValue)
                        cmd.Parameters.AddWithValue("@Desde", desde.Value.ToString("yyyy-MM-dd"));

                    if (hasta.HasValue)
                        cmd.Parameters.AddWithValue("@Hasta", hasta.Value.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new ReporteConsumoAlimentoDTO
                            {
                                Alimento = reader["nombre_alimento"] == DBNull.Value ? "N/A" : reader["nombre_alimento"].ToString(),
                                CantidadKg = reader["cantidad_kg"] == DBNull.Value ? 0 : Convert.ToDouble(reader["cantidad_kg"]),
                                FechaRegistro = Convert.ToDateTime(reader["fecha"]),
                                Lote = reader["lote"] == DBNull.Value ? "N/A" : reader["lote"].ToString()
                            });
                        }
                    }
                }
            }

            return lista;
        }

        public List<ReporteProduccionDTO> ObtenerProduccionPorLoteParaReporte(DateTime? desde, DateTime? hasta)
        {
            var lista = new List<ReporteProduccionDTO>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    string sql = @"
                SELECT 
                    p.lote,
                    p.fecha,
                    p.cantidad_huevos as huevos_buenos,
                    p.jumbo,
                    p.aaa,
                    p.aa,
                    p.a,
                    p.b,
                    p.c
                FROM produccion p
                WHERE 1=1";

                    if (desde.HasValue)
                        sql += " AND date(p.fecha) >= date(@Desde)";

                    if (hasta.HasValue)
                        sql += " AND date(p.fecha) <= date(@Hasta)";

                    sql += " ORDER BY p.fecha DESC, p.lote";

                    cmd.CommandText = sql;

                    if (desde.HasValue)
                        cmd.Parameters.AddWithValue("@Desde", desde.Value.ToString("yyyy-MM-dd"));

                    if (hasta.HasValue)
                        cmd.Parameters.AddWithValue("@Hasta", hasta.Value.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new ReporteProduccionDTO
                            {
                                Lote = reader["lote"].ToString(),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Huevos = Convert.ToInt32(reader["huevos_buenos"]),
                                Jumbo = reader["jumbo"] == DBNull.Value ? 0 : Convert.ToInt32(reader["jumbo"]),
                                AAA = reader["aaa"] == DBNull.Value ? 0 : Convert.ToInt32(reader["aaa"]),
                                AA = reader["aa"] == DBNull.Value ? 0 : Convert.ToInt32(reader["aa"]),
                                A = reader["a"] == DBNull.Value ? 0 : Convert.ToInt32(reader["a"]),
                                B = reader["b"] == DBNull.Value ? 0 : Convert.ToInt32(reader["b"]),
                                C = reader["c"] == DBNull.Value ? 0 : Convert.ToInt32(reader["c"])
                            });
                        }
                    }
                }
            }

            return lista;
        }

        public List<ReporteMortalidadDTO> ObtenerMortalidadParaReporte(DateTime? desde, DateTime? hasta)
        {
            var lista = new List<ReporteMortalidadDTO>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ Query CORREGIDO - con espacios adecuados
                    string sql = @"
                SELECT 
                    m.lote,
                    m.fecha,
                    m.cantidad,
                    m.causa
                FROM muertes m
                WHERE 1=1";

                    if (desde.HasValue)
                        sql += " AND date(m.fecha) >= date(@Desde)";

                    if (hasta.HasValue)
                        sql += " AND date(m.fecha) <= date(@Hasta)";

                    sql += " ORDER BY m.fecha DESC";

                    cmd.CommandText = sql;

                    if (desde.HasValue)
                        cmd.Parameters.AddWithValue("@Desde", desde.Value.ToString("yyyy-MM-dd"));

                    if (hasta.HasValue)
                        cmd.Parameters.AddWithValue("@Hasta", hasta.Value.ToString("yyyy-MM-dd"));

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new ReporteMortalidadDTO
                            {
                                Lote = reader["lote"].ToString(),
                                Fecha = Convert.ToDateTime(reader["fecha"]),
                                Cantidad = Convert.ToInt32(reader["cantidad"]),
                                Causa = reader["causa"] == DBNull.Value ? "" : reader["causa"].ToString()
                            });
                        }
                    }
                }
            }

            return lista;
        }
    }
}