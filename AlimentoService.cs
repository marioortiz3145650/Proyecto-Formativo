using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class AlimentoService
    {
        public static ObservableCollection<Alimento> Alimentos { get; } = new();

        
        public static void CargarAlimentos()
        {
            Alimentos.Clear();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ SIN AS - Usar nombres reales de columnas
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
                                // ✅ Usar nombres reales de columnas (minúsculas con guión bajo)
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"] == DBNull.Value
                                    ? string.Empty
                                    : reader["nombre"].ToString(),
                                CantidadKg = reader["cantidad_kg"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(reader["cantidad_kg"]),
                                PrecioKg = reader["precio_kg"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(reader["precio_kg"]),
                                Fecha = reader["fecha_registro"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha_registro"])
                            };

                            
                            Alimentos.Add(alimento);
                        }
                    }
                }
            }

            
        }

        
        public static void GuardarAlimento(Alimento alimento)
        {
            if (alimento == null)
            {
                throw new ArgumentNullException(nameof(alimento));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    if (alimento.Id > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                            UPDATE alimentos SET 
                                nombre = @Nombre,
                                cantidad_kg = @CantidadKg,
                                precio_kg = @PrecioKg,
                                fecha_registro = @Fecha
                            WHERE id = @Id";

                        cmd.Parameters.AddWithValue("@Id", alimento.Id);
                        cmd.Parameters.AddWithValue("@Nombre", alimento.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@CantidadKg", alimento.CantidadKg);
                        cmd.Parameters.AddWithValue("@PrecioKg", alimento.PrecioKg);
                        cmd.Parameters.AddWithValue("@Fecha", alimento.Fecha.ToString("yyyy-MM-dd"));

                        var rowsAffected = cmd.ExecuteNonQuery();
                        
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                            INSERT INTO alimentos (nombre, cantidad_kg, precio_kg, fecha_registro)
                            VALUES (@Nombre, @CantidadKg, @PrecioKg, @Fecha)";

                        cmd.Parameters.AddWithValue("@Nombre", alimento.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@CantidadKg", alimento.CantidadKg);
                        cmd.Parameters.AddWithValue("@PrecioKg", alimento.PrecioKg);
                        cmd.Parameters.AddWithValue("@Fecha", alimento.Fecha.ToString("yyyy-MM-dd"));

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener ID generado
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        alimento.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        
        public static void EliminarAlimento(int id)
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
                    cmd.CommandText = "DELETE FROM alimentos WHERE id = @Id";
                    cmd.Parameters.AddWithValue("@Id", id);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el alimento con ID={id}");
                    }
                }
            }
        }

        
        public static List<Alimento> ObtenerListaAlimentos()
        {
            var lista = new List<Alimento>();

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
                            precio_kg
                        FROM alimentos 
                        ORDER BY nombre";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Alimento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"] == DBNull.Value
                                    ? string.Empty
                                    : reader["nombre"].ToString(),
                                CantidadKg = reader["cantidad_kg"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(reader["cantidad_kg"]),
                                PrecioKg = reader["precio_kg"] == DBNull.Value
                                    ? 0
                                    : Convert.ToDouble(reader["precio_kg"])
                            });
                        }
                    }
                }
            }

            
            return lista;
        }

        
        public static Alimento? ObtenerPorNombre(string nombre)
        {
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
                        WHERE nombre = @Nombre
                        LIMIT 1";

                    cmd.Parameters.AddWithValue("@Nombre", nombre);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Alimento
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"].ToString(),
                                CantidadKg = Convert.ToDouble(reader["cantidad_kg"]),
                                PrecioKg = Convert.ToDouble(reader["precio_kg"]),
                                Fecha = reader["fecha_registro"] == DBNull.Value
                                    ? DateTime.Today
                                    : Convert.ToDateTime(reader["fecha_registro"])
                            };
                        }
                    }
                }
            }

            return null;
        }

        
        public static void ActualizarStock(string nombreAlimento, double cantidadRestar)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ Verificar stock actual primero
                    cmd.CommandText = "SELECT cantidad_kg FROM alimentos WHERE nombre = @Nombre";
                    cmd.Parameters.AddWithValue("@Nombre", nombreAlimento);

                    var result = cmd.ExecuteScalar();
                    var stockActual = result == DBNull.Value ? 0 : Convert.ToDouble(result);

                    // ✅ Validar que haya stock suficiente
                    if (stockActual < cantidadRestar)
                    {
                        throw new Exception($"⚠️ Stock insuficiente. Disponible: {stockActual} kg, Solicitado: {cantidadRestar} kg");
                    }

                    // ✅ Restar cantidad
                    cmd.CommandText = @"
                UPDATE alimentos 
                SET cantidad_kg = cantidad_kg - @Cantidad 
                WHERE nombre = @Nombre";

                    cmd.Parameters.Clear();
                    cmd.Parameters.AddWithValue("@Cantidad", cantidadRestar);
                    cmd.Parameters.AddWithValue("@Nombre", nombreAlimento);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    
                }
            }
        }

        
        public static double ObtenerStockActual(string nombreAlimento)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(cantidad_kg, 0) FROM alimentos WHERE nombre = @Nombre";
                    cmd.Parameters.AddWithValue("@Nombre", nombreAlimento);

                    var result = cmd.ExecuteScalar();
                    return result == DBNull.Value ? 0 : Convert.ToDouble(result);
                }
            }
        }

        
        public static double ObtenerTotalKgDisponibles()
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "SELECT COALESCE(SUM(cantidad_kg), 0) FROM alimentos";
                    return Convert.ToDouble(cmd.ExecuteScalar());
                }
            }
        }

        
        public static List<Alimento> ObtenerStockBajo(double minimoKg = 50.0)
        {
            var lista = new List<Alimento>();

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
                        WHERE cantidad_kg < @Minimo
                        ORDER BY cantidad_kg ASC";

                    cmd.Parameters.AddWithValue("@Minimo", minimoKg);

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
    }
}