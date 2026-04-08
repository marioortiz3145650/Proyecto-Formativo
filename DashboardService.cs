using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Data.Sqlite;

namespace login
{
    public class DashboardService
    {
        // ✅ Total de gallinas en lotes activos
        public int ObtenerTotalGallinas()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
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

        // ✅ Producción del día actual
        public int ObtenerProduccionHoy()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_huevos), 0) FROM produccion WHERE date(fecha) = date('now')";
                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }
            }
        }

        // ✅ Consumo total de alimento (histórico)
        public double ObtenerConsumoTotal()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_kg), 0) FROM consumos";
                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToDouble(result);
                }
            }
        }

        // ✅ Total de muertes registradas
        public int ObtenerTotalMuertes()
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

        // ✅ Cantidad de lotes activos
        public int ObtenerLotesActivos()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COUNT(*) FROM lotes WHERE activo = 1";
                    return Convert.ToInt32(cmd.ExecuteScalar());
                }
            }
        }

        // ✅ Tasa de mortalidad (porcentaje)
        public double ObtenerTasaMortalidad()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                int totalGallinas, totalMuertes;

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(total_gallinas), 0) FROM lotes WHERE activo = 1";
                    var result = cmd.ExecuteScalar();
                    totalGallinas = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad), 0) FROM muertes";
                    var result = cmd.ExecuteScalar();
                    totalMuertes = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                }

                if (totalGallinas == 0) return 0;
                return (totalMuertes / (double)totalGallinas) * 100;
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

        // ✅ Producción de los últimos 7 días (para gráfica de línea)
        public List<(string Fecha, int Cantidad)> ObtenerProduccionUltimos7Dias()
        {
            var datos = new List<(string, int)>();
            var hoy = DateTime.Today;

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                for (int i = 6; i >= 0; i--)
                {
                    var fecha = hoy.AddDays(-i);

                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COALESCE(SUM(cantidad_huevos), 0) FROM produccion WHERE date(fecha) = @Fecha";
                        cmd.Parameters.AddWithValue("@Fecha", fecha.ToString("yyyy-MM-dd"));

                        var result = cmd.ExecuteScalar();
                        var total = result == DBNull.Value ? 0 : Convert.ToInt32(result);
                        datos.Add((fecha.ToString("dd-MM"), total));
                    }
                }
            }

            
            return datos;
        }

        // ✅ Distribución de huevos por categoría (SOLO del día actual)
        public Dictionary<string, int> ObtenerDistribucionPorTipo()
        {
            var distribucion = new Dictionary<string, int>
            {
                { "Jumbo", 0 }, { "AAA", 0 }, { "AA", 0 }, { "A", 0 }, { "B", 0 }, { "C", 0 }
            };

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SQLite: Sin casts, sin information_schema
                    cmd.CommandText = @"
                        SELECT 
                            COALESCE(SUM(jumbo), 0) AS jumbo,
                            COALESCE(SUM(aaa), 0) AS aaa,
                            COALESCE(SUM(aa), 0) AS aa,
                            COALESCE(SUM(a), 0) AS a,
                            COALESCE(SUM(b), 0) AS b,
                            COALESCE(SUM(c), 0) AS c
                        FROM produccion
                        WHERE date(fecha) = date('now')";

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            distribucion["Jumbo"] = reader["jumbo"] == DBNull.Value ? 0 : Convert.ToInt32(reader["jumbo"]);
                            distribucion["AAA"] = reader["aaa"] == DBNull.Value ? 0 : Convert.ToInt32(reader["aaa"]);
                            distribucion["AA"] = reader["aa"] == DBNull.Value ? 0 : Convert.ToInt32(reader["aa"]);
                            distribucion["A"] = reader["a"] == DBNull.Value ? 0 : Convert.ToInt32(reader["a"]);
                            distribucion["B"] = reader["b"] == DBNull.Value ? 0 : Convert.ToInt32(reader["b"]);
                            distribucion["C"] = reader["c"] == DBNull.Value ? 0 : Convert.ToInt32(reader["c"]);
                        }
                    }
                }
            }

            

            return distribucion;
        }

        // ✅ NUEVO: Obtener resumen completo del dashboard (todos los KPIs en una llamada)
        public (int gallinas, int huevos, int produccionHoy, double consumo, int muertes, int lotes, double mortalidad, double alimento) ObtenerResumenCompleto()
        {
            return (
                gallinas: ObtenerTotalGallinas(),
                huevos: ObtenerTotalHuevos(),
                produccionHoy: ObtenerProduccionHoy(),
                consumo: ObtenerConsumoTotal(),
                muertes: ObtenerTotalMuertes(),
                lotes: ObtenerLotesActivos(),
                mortalidad: ObtenerTasaMortalidad(),
                alimento: ObtenerAlimentoDisponible()
            );
        }

        // ✅ NUEVO: Obtener producción por galpón (para gráfica adicional)
        public Dictionary<string, int> ObtenerProduccionPorGalpon()
        {
            var distribucion = new Dictionary<string, int>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            lote,
                            COALESCE(SUM(cantidad_huevos), 0) AS total
                        FROM produccion
                        WHERE date(fecha) = date('now')
                        GROUP BY lote
                        ORDER BY total DESC
                        LIMIT 5";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var galpon = reader["lote"] == DBNull.Value ? "Sin lote" : reader["lote"].ToString();
                            var total = reader["total"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total"]);
                            distribucion[galpon] = total;
                        }
                    }
                }
            }

            return distribucion;
        }

        // ✅ NUEVO: Obtener muertes por causa (para análisis)
        public Dictionary<string, int> ObtenerMuertesPorCausa()
        {
            var distribucion = new Dictionary<string, int>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            COALESCE(causa, 'Sin especificar') AS causa,
                            COALESCE(SUM(cantidad), 0) AS total
                        FROM muertes
                        GROUP BY causa
                        ORDER BY total DESC
                        LIMIT 5";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var causa = reader["causa"] == DBNull.Value ? "Sin especificar" : reader["causa"].ToString();
                            var total = reader["total"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total"]);
                            distribucion[causa] = total;
                        }
                    }
                }
            }

            return distribucion;
        }
    }
}