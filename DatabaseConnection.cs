using Microsoft.Data.Sqlite;
using System;
using System.Data;
using System.IO;
using System.Diagnostics;

namespace login
{
    public static class DatabaseConnection
    {
        // ✅ Ruta: AppData para producción, BaseDirectory para desarrollo
        public static string DbPath =>
#if DEBUG
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "laying_hens.db");
#else
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "layingHens",
                "laying_hens.db");
#endif

        private static string ConnectionString => $"Data Source={DbPath};Foreign Keys=true;";

        // ✅ Constructor estático: inicializa automáticamente
        static DatabaseConnection()
        {
            
            EnsureDatabaseExists();
        }

        // ✅ Verificar/crear base de datos
        private static void EnsureDatabaseExists()
        {
            string folder = Path.GetDirectoryName(DbPath);

            if (!string.IsNullOrEmpty(folder) && !Directory.Exists(folder))
            {
                Directory.CreateDirectory(folder);
            }

            if (!File.Exists(DbPath))
            {
                CreateEmptyDatabase();
            }

            ApplyMigrations();
        }

        // ✅ Migraciones automáticas de esquema para bases de datos existentes
        private static void ApplyMigrations()
        {
            try
            {
                using (var conn = new SqliteConnection($"Data Source={DbPath}"))
                {
                    conn.Open();
                    using (var cmd = conn.CreateCommand())
                    {
                        // Verificar si produccion.usuario_id existe
                        cmd.CommandText = "PRAGMA table_info(produccion);";
                        bool hasUsuarioId = false;
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                string name = reader["name"]?.ToString() ?? "";
                                if (name.Equals("usuario_id", StringComparison.OrdinalIgnoreCase))
                                {
                                    hasUsuarioId = true;
                                    break;
                                }
                            }
                        }

                        if (!hasUsuarioId)
                        {
                            cmd.CommandText = "ALTER TABLE produccion ADD COLUMN usuario_id INTEGER;";
                            cmd.ExecuteNonQuery();
                            Debug.WriteLine("[DB MIGRATION] Columna usuario_id agregada exitosamente a la tabla produccion.");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[DB MIGRATION ERROR] {ex.Message}");
            }
        }

        // ✅ Crear base de datos con tablas desde SQL
        private static void CreateEmptyDatabase()
        {
            try
            {
                using (var conn = new SqliteConnection($"Data Source={DbPath}"))
                {
                    conn.Open();
                    

                    // Configurar PRAGMAs
                    using (var cmd = conn.CreateCommand())
                    {
                        cmd.CommandText = "PRAGMA journal_mode = WAL;";
                        cmd.ExecuteNonQuery();
                        cmd.CommandText = "PRAGMA foreign_keys = ON;";
                        cmd.ExecuteNonQuery();
                    }

                    // Buscar y ejecutar script SQL
                    string[] possiblePaths = {
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "create_tables.sql"),
                        Path.Combine(Environment.CurrentDirectory, "create_tables.sql"),
                        Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQL", "create_tables.sql"),
                        Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.FullName ?? "", "create_tables.sql")
                    };

                    string sqlPath = null;
                    foreach (var path in possiblePaths)
                    {
                        if (File.Exists(path))
                        {
                            sqlPath = path;
                            
                            break;
                        }
                    }

                    if (!string.IsNullOrEmpty(sqlPath))
                    {
                        ExecuteSqlFile(conn, sqlPath);
                    }
                    else
                    {
                        
                        CreateMinimalTables(conn);
                    }

                    conn.Close();
                    
                }
            }
            catch (Exception ex)
            {
               
                throw;
            }
        }

        // ✅ Ejecutar archivo SQL completo
        private static void ExecuteSqlFile(SqliteConnection conn, string sqlPath)
        {
            var sql = File.ReadAllText(sqlPath);

            // Separar statements por ";" pero preservar contenido dentro de triggers
            var statements = SplitSqlStatements(sql);

            int executed = 0;
            using (var cmd = conn.CreateCommand())
            {
                foreach (var statement in statements)
                {
                    if (!string.IsNullOrWhiteSpace(statement))
                    {
                        cmd.CommandText = statement.Trim();
                        cmd.ExecuteNonQuery();
                        executed++;
                    }
                }
            }
            
        }

        // ✅ Separar statements SQL correctamente (respeta triggers)
        private static string[] SplitSqlStatements(string sql)
        {
            var statements = new System.Collections.Generic.List<string>();
            var current = new System.Text.StringBuilder();
            bool inTrigger = false;
            int triggerDepth = 0;

            foreach (var line in sql.Split('\n'))
            {
                var trimmed = line.Trim();

                // Detectar inicio/fin de triggers
                if (trimmed.StartsWith("CREATE TRIGGER", StringComparison.OrdinalIgnoreCase))
                {
                    inTrigger = true;
                    triggerDepth = 1;
                }

                if (inTrigger)
                {
                    current.AppendLine(line);

                    // Contar BEGIN/END para triggers anidados
                    if (trimmed.StartsWith("BEGIN", StringComparison.OrdinalIgnoreCase)) triggerDepth++;
                    if (trimmed.StartsWith("END", StringComparison.OrdinalIgnoreCase)) triggerDepth--;

                    if (triggerDepth == 0 && trimmed.EndsWith(";"))
                    {
                        inTrigger = false;
                        statements.Add(current.ToString());
                        current.Clear();
                    }
                }
                else if (trimmed.EndsWith(";"))
                {
                    current.AppendLine(line);
                    statements.Add(current.ToString());
                    current.Clear();
                }
                else
                {
                    current.AppendLine(line);
                }
            }

            // Agregar último statement si no termina en ;
            if (current.Length > 0)
            {
                statements.Add(current.ToString());
            }

            return statements.ToArray();
        }

        // ✅ Crear tablas mínimas si no hay script SQL
        private static void CreateMinimalTables(SqliteConnection conn)
        {
            string[] tables = {
                @"CREATE TABLE IF NOT EXISTS usuarios (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    nombre TEXT NOT NULL,
                    nombre_usuario TEXT UNIQUE NOT NULL,
                    password TEXT NOT NULL,
                    rol TEXT DEFAULT 'Usuario',
                    email TEXT,
                    fecha_registro TEXT DEFAULT (datetime('now'))
                );",

                @"CREATE TABLE IF NOT EXISTS lotes (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    galpon TEXT NOT NULL,
                    total_gallinas INTEGER DEFAULT 0,
                    edad_inicial INTEGER DEFAULT 0,
                    raza TEXT,
                    fecha_inicio TEXT DEFAULT (date('now')),
                    fecha_fin TEXT,
                    activo INTEGER DEFAULT 1
                );",

                @"CREATE TABLE IF NOT EXISTS produccion (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    fecha TEXT DEFAULT (date('now')),
                    lote TEXT,
                    jumbo INTEGER DEFAULT 0,
                    aaa INTEGER DEFAULT 0,
                    aa INTEGER DEFAULT 0,
                    a INTEGER DEFAULT 0,
                    b INTEGER DEFAULT 0,
                    c INTEGER DEFAULT 0,
                    cantidad_huevos INTEGER DEFAULT 0,
                    usuario_id INTEGER
                );",

                @"CREATE TABLE IF NOT EXISTS muertes (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    fecha TEXT DEFAULT (date('now')),
                    lote TEXT,
                    cantidad INTEGER DEFAULT 0,
                    causa TEXT
                );",

                @"CREATE TABLE IF NOT EXISTS alimentos (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    nombre TEXT NOT NULL,
                    cantidad_kg REAL DEFAULT 0,
                    precio_kg REAL DEFAULT 0,
                    fecha_registro TEXT DEFAULT (date('now'))
                );",

                @"CREATE TABLE IF NOT EXISTS consumos (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    fecha TEXT DEFAULT (date('now')),
                    lote TEXT,
                    alimento TEXT,
                    cantidad_kg REAL DEFAULT 0
                );",

                @"CREATE TABLE IF NOT EXISTS tratamientos (
                    id INTEGER PRIMARY KEY AUTOINCREMENT,
                    fecha TEXT DEFAULT (date('now')),
                    lote TEXT,
                    galpon TEXT,
                    nombre TEXT NOT NULL,
                    estado TEXT DEFAULT 'Pendiente',
                    descripcion TEXT
                );"
            };

            using (var cmd = conn.CreateCommand())
            {
                foreach (var sql in tables)
                {
                    cmd.CommandText = sql;
                    cmd.ExecuteNonQuery();
                }
            }
            
        }

        // ✅ Obtener conexión lista para usar
        public static SqliteConnection GetConnection()
        {
            var conn = new SqliteConnection(ConnectionString);
            conn.Open();

            // Verificar configuración
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "PRAGMA journal_mode;";
                var mode = cmd.ExecuteScalar();
                
            }

            return conn;
        }

        // ✅ Helpers
        public static bool DatabaseExists() => File.Exists(DbPath);
        public static string GetDatabasePath() => DbPath;

        public static void OpenDatabaseFolder()
        {
            
                string folder = Path.GetDirectoryName(DbPath);
                if (!string.IsNullOrEmpty(folder))
                {
                    Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
                }
            
        }
        // ✅ Método público para inicializar desde archivo SQL (compatible con código existente)
        public static void InitializeDatabase()
        {
            

                string[] possiblePaths = {
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "create_tables.sql"),
                    Path.Combine(Environment.CurrentDirectory, "create_tables.sql"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "SQL", "create_tables.sql"),
                    Path.Combine(Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory)?.FullName ?? "", "create_tables.sql")
                };

                string sqlPath = null;
                foreach (var path in possiblePaths)
                {
                    if (File.Exists(path))
                    {
                        sqlPath = path;
                        
                        break;
                    }
                }

                if (string.IsNullOrEmpty(sqlPath))
                {
                    
                    return;
                }

                using (var conn = GetConnection())
                {
                    ExecuteSqlFile(conn, sqlPath);
                }
            
        }
    }
}