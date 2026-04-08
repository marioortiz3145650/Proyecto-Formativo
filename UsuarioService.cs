using System;
using System.Collections.ObjectModel;
using Microsoft.Data.Sqlite;

namespace login
{
    public static class UsuarioService
    {
        public static ObservableCollection<Usuario> Usuarios { get; } = new();

        // ✅ NO cargar automáticamente en el constructor estático
        // static UsuarioService() { CargarUsuarios(); }

        // ✅ Cargar usuarios desde SQLite
        public static void CargarUsuarios()
        {
            Usuarios.Clear();

            try
            {
                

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
                                nombre_usuario,
                                password,
                                rol,
                                email,
                                fecha_registro
                            FROM usuarios 
                            ORDER BY id";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var usuario = new Usuario
                                {
                                    // ✅ Usar nombres reales + DBNull check
                                    Id = Convert.ToInt32(reader["id"]),
                                    Nombre = reader["nombre"] == DBNull.Value
                                        ? string.Empty
                                        : reader["nombre"].ToString(),
                                    NombreUsuario = reader["nombre_usuario"] == DBNull.Value
                                        ? string.Empty
                                        : reader["nombre_usuario"].ToString(),
                                    Password = reader["password"] == DBNull.Value
                                        ? string.Empty
                                        : reader["password"].ToString(),
                                    Rol = reader["rol"] == DBNull.Value
                                        ? string.Empty
                                        : reader["rol"].ToString(),
                                    Email = reader["email"] == DBNull.Value
                                        ? string.Empty
                                        : reader["email"].ToString(),
                                    Fecha = reader["fecha_registro"] == DBNull.Value
                                        ? DateTime.Today
                                        : Convert.ToDateTime(reader["fecha_registro"])
                                };

                                
                                Usuarios.Add(usuario);
                            }
                        }
                    }
                }

                
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ Error en CargarUsuarios: {ex.Message}");
                
            }
        }

        // ✅ Guardar usuario (Insert o Update)
        public static void GuardarUsuario(Usuario usuario)
        {
            if (usuario == null)
            {
                throw new ArgumentNullException(nameof(usuario));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    // ✅ Verificar si el usuario ya existe
                    cmd.CommandText = "SELECT COUNT(*) FROM usuarios WHERE nombre_usuario = @NombreUsuario";
                    cmd.Parameters.AddWithValue("@NombreUsuario", usuario.NombreUsuario);
                    var existe = Convert.ToInt32(cmd.ExecuteScalar());

                    if (existe > 0)
                    {
                        // ✅ UPDATE
                        cmd.CommandText = @"
                            UPDATE usuarios SET 
                                nombre = @Nombre,
                                email = @Email,
                                password = @Password,
                                rol = @Rol
                            WHERE nombre_usuario = @NombreUsuario";

                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@Nombre", usuario.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Email", usuario.Email ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Password", usuario.Password ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Rol", usuario.Rol ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@NombreUsuario", usuario.NombreUsuario ?? (object)DBNull.Value);

                        var rowsAffected = cmd.ExecuteNonQuery();
                        

                        if (rowsAffected == 0)
                        {
                            throw new Exception($"⚠️ No se encontró el usuario '{usuario.NombreUsuario}'");
                        }
                    }
                    else
                    {
                        // ✅ INSERT
                        cmd.CommandText = @"
                            INSERT INTO usuarios (nombre, nombre_usuario, password, rol, email, fecha_registro)
                            VALUES (@Nombre, @NombreUsuario, @Password, @Rol, @Email, datetime('now'))";

                        cmd.Parameters.Clear();
                        cmd.Parameters.AddWithValue("@Nombre", usuario.Nombre ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@NombreUsuario", usuario.NombreUsuario ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Password", usuario.Password ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Rol", usuario.Rol ?? (object)DBNull.Value);
                        cmd.Parameters.AddWithValue("@Email", usuario.Email ?? (object)DBNull.Value);

                        cmd.ExecuteNonQuery();

                        // ✅ Obtener el ID generado
                        cmd.CommandText = "SELECT last_insert_rowid()";
                        usuario.Id = Convert.ToInt32(cmd.ExecuteScalar());

                        
                    }
                }
            }
        }

        // ✅ Actualizar solo contraseña
        public static void ActualizarPassword(string nombreUsuario, string nuevaPassword)
        {
            if (string.IsNullOrEmpty(nombreUsuario))
            {
                throw new ArgumentException("El nombre de usuario no puede estar vacío", nameof(nombreUsuario));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "UPDATE usuarios SET password = @Password WHERE nombre_usuario = @Usuario";
                    cmd.Parameters.AddWithValue("@Password", nuevaPassword ?? (object)DBNull.Value);
                    cmd.Parameters.AddWithValue("@Usuario", nombreUsuario);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el usuario '{nombreUsuario}'");
                    }
                }
            }
        }

        // ✅ Eliminar usuario permanentemente
        public static void EliminarUsuario(string nombreUsuario)
        {
            if (string.IsNullOrEmpty(nombreUsuario))
            {
                throw new ArgumentException("El nombre de usuario no puede estar vacío", nameof(nombreUsuario));
            }

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = "DELETE FROM usuarios WHERE nombre_usuario = @Usuario";
                    cmd.Parameters.AddWithValue("@Usuario", nombreUsuario);

                    var rowsAffected = cmd.ExecuteNonQuery();
                    

                    if (rowsAffected == 0)
                    {
                        throw new Exception($"⚠️ No se encontró el usuario '{nombreUsuario}'");
                    }
                }
            }
        }

        // ✅ Validar login - VERSIÓN SQLite
        public static Usuario? ValidarLogin(string usuario, string password)
        {
            try
            {
                

                using (var conn = DatabaseConnection.GetConnection())
                {
                    conn.Open();

                    // ✅ Verificar cuántos usuarios hay
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT COUNT(*) FROM usuarios";
                        var total = cmd.ExecuteScalar();
                        
                    }

                    // ✅ Intentar login
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "SELECT id, nombre, nombre_usuario, password, rol, email, fecha_registro FROM usuarios WHERE nombre_usuario = @Usuario AND password = @Password";
                        cmd.Parameters.AddWithValue("@Usuario", usuario);
                        cmd.Parameters.AddWithValue("@Password", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                

                                return new Usuario
                                {
                                    Id = Convert.ToInt32(reader["id"]),
                                    Nombre = reader["nombre"] == DBNull.Value ? string.Empty : reader["nombre"].ToString(),
                                    NombreUsuario = reader["nombre_usuario"] == DBNull.Value ? string.Empty : reader["nombre_usuario"].ToString(),
                                    Password = reader["password"] == DBNull.Value ? string.Empty : reader["password"].ToString(),
                                    Rol = reader["rol"] == DBNull.Value ? string.Empty : reader["rol"].ToString(),
                                    Email = reader["email"] == DBNull.Value ? string.Empty : reader["email"].ToString(),
                                    Fecha = reader["fecha_registro"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_registro"])
                                };
                            }
                        }
                    }

                    
                    return null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"❌ EXCEPTION en ValidarLogin: {ex.Message}");
                
                return null;
            }
        }

        // ✅ Verificar si un nombre de usuario ya existe
        public static bool ExisteNombreUsuario(string nombreUsuario, string? excluirUsuario = null)
        {
            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    var sql = "SELECT COUNT(*) FROM usuarios WHERE nombre_usuario = @Usuario";

                    if (!string.IsNullOrEmpty(excluirUsuario))
                    {
                        sql += " AND nombre_usuario != @Excluir";
                        cmd.Parameters.AddWithValue("@Excluir", excluirUsuario);
                    }

                    cmd.CommandText = sql;
                    cmd.Parameters.AddWithValue("@Usuario", nombreUsuario);

                    var count = Convert.ToInt32(cmd.ExecuteScalar());
                    return count > 0;
                }
            }
        }

        // ✅ NUEVO: Obtener usuario por nombre de usuario
        public static Usuario? ObtenerPorNombreUsuario(string nombreUsuario)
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
                            nombre_usuario,
                            password,
                            rol,
                            email,
                            fecha_registro
                        FROM usuarios 
                        WHERE nombre_usuario = @Usuario
                        LIMIT 1";

                    cmd.Parameters.AddWithValue("@Usuario", nombreUsuario);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            return new Usuario
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"] == DBNull.Value ? string.Empty : reader["nombre"].ToString(),
                                NombreUsuario = reader["nombre_usuario"] == DBNull.Value ? string.Empty : reader["nombre_usuario"].ToString(),
                                Password = reader["password"] == DBNull.Value ? string.Empty : reader["password"].ToString(),
                                Rol = reader["rol"] == DBNull.Value ? string.Empty : reader["rol"].ToString(),
                                Email = reader["email"] == DBNull.Value ? string.Empty : reader["email"].ToString(),
                                Fecha = reader["fecha_registro"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_registro"])
                            };
                        }
                    }
                }
            }

            return null;
        }

        // ✅ NUEVO: Obtener usuarios por rol
        public static ObservableCollection<Usuario> ObtenerPorRol(string rol)
        {
            var lista = new ObservableCollection<Usuario>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            id,
                            nombre,
                            nombre_usuario,
                            password,
                            rol,
                            email,
                            fecha_registro
                        FROM usuarios 
                        WHERE rol = @Rol
                        ORDER BY nombre_usuario";

                    cmd.Parameters.AddWithValue("@Rol", rol);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            lista.Add(new Usuario
                            {
                                Id = Convert.ToInt32(reader["id"]),
                                Nombre = reader["nombre"] == DBNull.Value ? string.Empty : reader["nombre"].ToString(),
                                NombreUsuario = reader["nombre_usuario"] == DBNull.Value ? string.Empty : reader["nombre_usuario"].ToString(),
                                Password = reader["password"] == DBNull.Value ? string.Empty : reader["password"].ToString(),
                                Rol = reader["rol"] == DBNull.Value ? string.Empty : reader["rol"].ToString(),
                                Email = reader["email"] == DBNull.Value ? string.Empty : reader["email"].ToString(),
                                Fecha = reader["fecha_registro"] == DBNull.Value ? DateTime.Today : Convert.ToDateTime(reader["fecha_registro"])
                            });
                        }
                    }
                }
            }

            
            return lista;
        }

        // ✅ NUEVO: Obtener conteo de usuarios por rol
        public static Dictionary<string, int> ObtenerUsuariosPorRol()
        {
            var diccionario = new Dictionary<string, int>();

            using (var conn = DatabaseConnection.GetConnection())
            {
                conn.Open();

                using (var cmd = conn.CreateCommand())
                {
                    cmd.CommandText = @"
                        SELECT 
                            COALESCE(rol, 'Sin rol') AS rol,
                            COUNT(*) AS total
                        FROM usuarios 
                        GROUP BY rol
                        ORDER BY total DESC";

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var rol = reader["rol"] == DBNull.Value ? "Sin rol" : reader["rol"].ToString();
                            var total = reader["total"] == DBNull.Value ? 0 : Convert.ToInt32(reader["total"]);
                            diccionario[rol] = total;
                        }
                    }
                }
            }

            return diccionario;
        }
    }
}