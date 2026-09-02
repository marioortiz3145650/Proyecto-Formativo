-- ========================================
-- LAYING HENS - Base de Datos SQLite
-- ========================================
-- Este script crea todas las tablas y triggers
-- para el sistema de gestión avícola
-- ========================================

-- ========================================
-- 1. TABLA: USUARIOS
-- ========================================
CREATE TABLE IF NOT EXISTS usuarios (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre TEXT NOT NULL,
    nombre_usuario TEXT UNIQUE NOT NULL,
    password TEXT NOT NULL,
    rol TEXT DEFAULT 'Usuario',
    email TEXT,
    fecha_registro TEXT DEFAULT (datetime('now'))
);

-- ========================================
-- 2. TABLA: LOTES
-- ========================================
CREATE TABLE IF NOT EXISTS lotes (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    galpon TEXT NOT NULL,
    total_gallinas INTEGER DEFAULT 0,
    edad_inicial INTEGER DEFAULT 0,
    raza TEXT,
    fecha_inicio TEXT DEFAULT (date('now')),
    fecha_fin TEXT,
    activo INTEGER DEFAULT 1
);

-- ========================================
-- 3. TABLA: PRODUCCION
-- ========================================
CREATE TABLE IF NOT EXISTS produccion (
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
);

-- ✅ TRIGGER: Calcular automáticamente cantidad_huevos al INSERTAR
CREATE TRIGGER IF NOT EXISTS calcular_cantidad_huevos_insert
AFTER INSERT ON produccion
FOR EACH ROW
BEGIN
    UPDATE produccion 
    SET cantidad_huevos = NEW.jumbo + NEW.aaa + NEW.aa + NEW.a + NEW.b + NEW.c
    WHERE id = NEW.id;
END;

-- ✅ TRIGGER: Calcular automáticamente cantidad_huevos al ACTUALIZAR
CREATE TRIGGER IF NOT EXISTS calcular_cantidad_huevos_update
AFTER UPDATE ON produccion
FOR EACH ROW
BEGIN
    UPDATE produccion 
    SET cantidad_huevos = NEW.jumbo + NEW.aaa + NEW.aa + NEW.a + NEW.b + NEW.c
    WHERE id = NEW.id;
END;

-- ========================================
-- 4. TABLA: MUERTES
-- ========================================
CREATE TABLE IF NOT EXISTS muertes (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha TEXT DEFAULT (date('now')),
    lote TEXT,
    cantidad INTEGER DEFAULT 0,
    causa TEXT
);

-- ========================================
-- 5. TABLA: ALIMENTOS
-- ========================================
CREATE TABLE IF NOT EXISTS alimentos (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    nombre TEXT NOT NULL,
    cantidad_kg REAL DEFAULT 0,
    precio_kg REAL DEFAULT 0,
    fecha_registro TEXT DEFAULT (date('now'))
);

-- ========================================
-- 6. TABLA: CONSUMOS
-- ========================================
CREATE TABLE IF NOT EXISTS consumos (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha TEXT DEFAULT (date('now')),
    lote TEXT,
    alimento TEXT,
    cantidad_kg REAL DEFAULT 0
);

-- ========================================
-- 7. TABLA: TRATAMIENTOS
-- ========================================
CREATE TABLE IF NOT EXISTS tratamientos (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    fecha TEXT DEFAULT (date('now')),
    lote TEXT,
    galpon TEXT,
    nombre TEXT NOT NULL,
    estado TEXT DEFAULT 'Pendiente',
    descripcion TEXT
);

-- ========================================
-- DATOS INICIALES (USUARIOS POR DEFECTO)
-- ========================================

-- ✅ Usuario Administrador (Contraseña por defecto: 1234 -> SHA256)
INSERT OR IGNORE INTO usuarios (nombre, nombre_usuario, password, rol, email)
VALUES ('Administrador', 'admin', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'Administrador', 'admin@empresa.com');

-- ✅ Usuario Aprendiz (Contraseña por defecto: 1234 -> SHA256)
INSERT OR IGNORE INTO usuarios (nombre, nombre_usuario, password, rol, email)
VALUES ('Aprendiz', 'aprendiz', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'Aprendiz', 'aprendiz@empresa.com');

-- ✅ Usuario Visitante (Contraseña por defecto: 1234 -> SHA256)
INSERT OR IGNORE INTO usuarios (nombre, nombre_usuario, password, rol, email)
VALUES ('Visitante', 'visitante', '03ac674216f3e15c761ee1a5e255f067953623c8b388b4459e13f978d7c846f4', 'Visitante', 'visitante@empresa.com');

-- ========================================
-- SCRIPT PARA ACTUALIZAR DATOS EXISTENTES
-- ========================================
-- Ejecutar esto SOLO si ya tienes datos en produccion
-- con cantidad_huevos = 0

-- UPDATE produccion 
-- SET cantidad_huevos = (jumbo + aaa + aa + a + b + c)
-- WHERE cantidad_huevos = 0;

-- ========================================
-- FIN DEL SCRIPT
-- ========================================