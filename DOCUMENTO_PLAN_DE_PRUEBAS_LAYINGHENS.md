# DOCUMENTO PLAN DE PRUEBAS
## Sistema de Información: Laying Hens
**Versión:** 1.0.0  
**Fecha:** 26/07/2026  
**Programa:** Análisis y Desarrollo de Software (ADSO) - SENA CGDSS  

---

## Tabla de Contenido
1. **Introducción**
2. **Alcance**
3. **Definiciones, siglas y abreviaturas**
4. **Responsables e involucrados**
5. **Plan De Pruebas**
   - 5.1 Módulo 1: Autenticación y Control de Acceso (RBAC)
   - 5.2 Módulo 2: Panel Principal (Dashboard / KPIs / OxyPlot)
   - 5.3 Módulo 3: Gestión de Galpones y Lotes Productivos
   - 5.4 Módulo 4: Producción de Huevos y Visión Artificial / OCR
   - 5.5 Módulo 5: Inventario de Alimentos y Consumos
   - 5.6 Módulo 6: Sanidad Avícola, Tratamientos y Mortalidad
   - 5.7 Módulo 7: Consultas, Reportes y Exportación (PDF / Excel)
   - 5.8 Módulo 8: Administración de Usuarios y Perfiles
6. **Casos De Prueba Detallados**
   - 6.1 Módulo 1: Autenticación y Control de Acceso (CP01 - CP05)
   - 6.2 Módulo 2: Panel Principal (CP06 - CP08)
   - 6.3 Módulo 3: Gestión de Galpones y Lotes (CP09 - CP11)
   - 6.4 Módulo 4: Producción y Visión Artificial / OCR (CP12 - CP16)
   - 6.5 Módulo 5: Alimentos y Consumos (CP17 - CP19)
   - 6.6 Módulo 6: Sanidad y Mortalidad (CP20 - CP22)
   - 6.7 Módulo 7: Reportes y Exportación PDF/Excel (CP23 - CP25)
   - 6.8 Módulo 8: Administración de Usuarios (CP26 - CP28)

---

# 1. Introducción

El presente documento constituye el **Plan y Protocolo de Casos de Prueba** para el sistema de información avícola **Laying Hens**, desarrollado bajo la arquitectura nativa de escritorio **C# WPF (.NET 8.0)**, persistencia relacional local en **SQLite**, visualización gráfica interactiva mediante **OxyPlot**, motor de exportación de informes en **PDF (QuestPDF)** y **Excel (ClosedXML)**, y microservicio de visión por computador y reconocimiento óptico de caracteres (OCR) en **Python 3 / OpenCV / Tesseract**.

El propósito fundamental de este documento es definir la estrategia de aseguramiento de calidad (QA), estableciendo las condiciones, pasos operativos, datos de entrada, respuestas esperadas, validaciones del sistema y veredictos de ejecución para cada funcionalidad clave de la aplicación.

---

# 2. Alcance

El alcance de este Plan de Pruebas abarca la validación integral funcional, técnica y de interfaz de usuario para la versión 1.0.0 del sistema **Laying Hens**. 

Las pruebas contemplan los siguientes componentes del proyecto:
1. **Seguridad y Control de Acceso:** Login, verificación de contraseñas, roles (Administrador, Aprendiz, Visitante) e ingreso en modo lectura.
2. **Dashboard Visual:** Consolidación de KPIs en tiempo real, renderizado de gráficos OxyPlot de 7 días y distribución de huevos por categoría NTC 1240.
3. **Administración de Galpones y Lotes:** Alta, edición, filtrado y cierre de ciclo de lotes productivos.
4. **Producción de Huevos y Visión Artificial:** Registro manual, disparadores SQL automatizados (Triggers), streaming de video HTTP, lectura OCR de báscula digital y calibración persistente en `roi_config.json`.
5. **Inventario de Alimentos:** Abastecimiento en almacén, registros de consumo diario por lote y alertas por bajo stock.
6. **Sanidad Avícola y Mortalidad:** Registro de muertes por causas observadas, recálculo de censo de aves vivas y prescripciones veterinarias.
7. **Módulo de Reportes:** Filtros dinámicos por rango de fechas y generación estructurada en PDF y Excel.
8. **Gestión de Usuarios:** Operaciones CRUD sobre cuentas de acceso y restablecimiento administrativo de claves.

---

# 3. Definiciones, siglas y abreviaturas

* **WPF:** Windows Presentation Foundation (Tecnología de interfaz gráfica en C# / .NET 8).
* **SQLite:** Motor de base de datos relacional ligero local (`laying_hens.db`).
* **OCR (Optical Character Recognition):** Reconocimiento óptico de caracteres para lectura digital de báscula vía Tesseract / EasyOCR.
* **ROI (Region of Interest):** Región de Interés en transmisión de cámara para encuadre de báscula/huevo.
* **NTC 1240:** Norma Técnica Colombiana para clasificación comercial de huevos por peso (Jumbo, AAA, AA, A, B, C).
* **RBAC:** Role-Based Access Control (Control de acceso basado en roles).
* **CP:** Caso de Prueba.
* **CU:** Caso de Uso.

---

# 4. Responsables e involucrados

| Nombre | Tipo | Rol |
| :--- | :--- | :--- |
| **Mario Fernando Ortiz Parra** | Responsable | Probador Lead / Desarrollador Backend C# & Python |
| **Juan José Rosero Anacona** | Responsable | Probador UI / Desarrollador WPF & BD SQLite |
| **Maikol Andrey Ramírez Claros** | Responsable | Probador de Integración y Reportes (PDF/Excel) |
| **Janier Ballesteros** | Involucrado | Instructor Evaluador SENA |
| **Administrador de Unidad Avícola** | Involucrado | Usuario Final / Aceptación |

---

# 5. Plan De Pruebas

## 5.1 Módulo 1: Autenticación y Control de Acceso (RBAC)
**Descripción:** Verifica la validación de credenciales, la emisión de sesión en memoria (`Session.UsuarioActual`), la restricción de privilegios según el rol asignado y el modo lectura para visitantes.

### 5.1.1 Casos de prueba planeados para el Módulo 1:
* **CP01:** Inicio de Sesión Exitoso con Credenciales Válidas (Administrador)
* **CP02:** Validación de Credenciales Incorrectas y Mensaje de Alerta
* **CP03:** Ingreso Directo en Modo Visitante (Solo Lectura)
* **CP04:** Restricción de Funciones Administrativas para Rol Aprendiz y Visitante
* **CP05:** Cierre de Sesión Seguro (Logout)

## 5.2 Módulo 2: Panel Principal (Dashboard / KPIs / OxyPlot)
**Descripción:** Evalúa la consolidación de métricas desde SQLite, actualización dinámica de indicadores (gallinas vivas, huevos, consumo, mortalidad) y el renderizado gráfico de 7 días con OxyPlot.

### 5.2.1 Casos de prueba planeados para el Módulo 2:
* **CP06:** Carga Dinámica de KPIs de Rendimiento desde SQLite
* **CP07:** Renderizado del Gráfico de Líneas de Producción de 7 Días (OxyPlot)
* **CP08:** Visualización de Gráfico de Barras por Categoría Commercial NTC 1240

## 5.3 Módulo 3: Gestión de Galpones y Lotes Productivos
**Descripción:** Comprueba la creación de lotes, asignación a galpones físicos, registro de raza, edad en semanas y cambio de estado a inactivo tras finalización de ciclo.

### 5.3.1 Casos de prueba planeados para el Módulo 3:
* **CP09:** Registro Exitoso de Nuevo Lote Productivo
* **CP10:** Validación de Campos Obligatorios en Registro de Lotes
* **CP11:** Cierre de Ciclo de Lote (Cambio de Estado Activo a Inactivo)

## 5.4 Módulo 4: Producción de Huevos y Visión Artificial / OCR
**Descripción:** Comprueba el ingreso manual de recolección diaria, ejecución de triggers de sumatoria en SQLite, conexión al microservicio Python en `localhost:5000`, lectura OCR de báscula digital, clasificación NTC 1240 y calibración persistente en `roi_config.json`.

### 5.4.1 Casos de prueba planeados para el Módulo 4:
* **CP12:** Registro Manual de Producción Diaria por Lote
* **CP13:** Recálculo Automático del Total de Huevos mediante Trigger SQLite
* **CP14:** Conexión y Streaming de Cámara en Tiempo Real (`ClasificarIAWindow`)
* **CP15:** Clasificación Automatizada por Pesaje OCR en Báscula Digital
* **CP16:** Guardado y Persistencia de Parámetros de Calibración ROI (`roi_config.json`)

## 5.5 Módulo 5: Inventario de Alimentos y Consumos
**Descripción:** Comprueba la catalogación de insumos alimenticios, registro de precios, abastecimientos y la deducción automática por salidas/consumos por lote.

### 5.5.1 Casos de prueba planeados para el Módulo 5:
* **CP17:** Registro de Reabastecimiento de Alimento Concentrado
* **CP18:** Registro de Consumo Diario de Alimento Asignado a Lote
* **CP19:** Validación de Stock Mínimo y Prevención de Saldo Negativo

## 5.6 Módulo 6: Sanidad Avícola, Tratamientos y Mortalidad
**Descripción:** Revisa el reporte de bajas de aves por galpón, actualización del censo de gallinas vivas y la prescripción/seguimiento de tratamientos sanitarios.

### 5.6.1 Casos de prueba planeados para el Módulo 6:
* **CP20:** Reporte Diario de Muertes por Lote y Causa Observada
* **CP21:** Actualización y Descuento Automático en el Censo de Aves Vivas
* **CP22:** Registro de Tratamiento Veterinario / Esquema de Vacunación

## 5.7 Módulo 7: Consultas, Reportes y Exportación (PDF / Excel)
**Descripción:** Evalúa el filtrado de registros por fechas/lote y la generación directa de archivos PDF mediante QuestPDF y hojas de cálculo Excel con ClosedXML.

### 5.7.1 Casos de prueba planeados para el Módulo 7:
* **CP23:** Consulta y Filtrado Parametrizado de Datos por Rango de Fechas
* **CP24:** Exportación Nativa de Informe a Formato PDF (QuestPDF)
* **CP25:** Exportación Nativa de Informe a Hoja de Cálculo Excel (ClosedXML)

## 5.8 Módulo 8: Administración de Usuarios y Perfiles
**Descripción:** Evalúa la gestión de cuentas de usuario, asignación de roles, modificación de perfiles y restablecimiento de contraseña.

### 5.8.1 Casos de prueba planeados para el Módulo 8:
* **CP26:** Creación de Cuenta de Usuario con Rol Específico
* **CP27:** Restablecimiento Administrativo de Contraseña de Usuario
* **CP28:** Eliminación Permanente de Usuario en el Sistema

---

# 6. Casos De Prueba Detallados

---

### 6.1 Módulo 1: Autenticación y Control de Acceso (RBAC)

#### 6.1.1 CU1. Autenticación - Prueba Nº 1 (CP01: Inicio de Sesión Exitoso)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP01                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Autenticación y Control de Acceso
CASO DE USO: CU01 - Iniciar Sesión                  
Descripción del caso de prueba: Validar el ingreso exitoso al sistema de un usuario con rol Administrador ingresando credenciales correctas.

CASO DE PRUEBA
Precondiciones: 
1. El usuario debe estar previamente registrado en la tabla 'usuarios' de SQLite.
2. La aplicación WPF debe estar ejecutándose en la pantalla Login (MainWindow.xaml).

Pasos de la prueba:
1. Ingresar 'admin' en el campo de texto Usuario (txtUsuario).
2. Ingresar '1234' en el campo Contraseña (txtPassword).
3. Hacer clic en el botón 'Iniciar Sesión' (btnLogin) o presionar la tecla Enter.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR      TIPO ESCENARIO                                                SI  NO
txtUsuario      admin      Válido               El sistema autentica al usuario,         X          Autenticación exitosa. Se
txtPassword     1234       Válido               almacena en Session.UsuarioActual,                 carga MenuPrincipalWindow
                                                cierra el Login y abre la ventana                  con permisos de Admin.
                                                MenuPrincipalWindow en el Dashboard.

Post condiciones: La sesión del Administrador queda activa en el sistema.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Operación fluida.                 Probador: Mario Fernando Ortiz Parra
```

#### 6.1.2 CU1. Autenticación - Prueba Nº 2 (CP02: Validar Credenciales Incorrectas)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP02                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Autenticación y Control de Acceso
CASO DE USO: CU01 - Iniciar Sesión                  
Descripción del caso de prueba: Verificar que el sistema bloquee el acceso al ingresar un usuario o contraseña erróneos.

CASO DE PRUEBA
Precondiciones: La aplicación debe estar abierta en MainWindow.xaml.

Pasos de la prueba:
1. Ingresar 'admin' en el campo Usuario.
2. Ingresar 'clave_erronea' en el campo Contraseña.
3. Pulsar el botón 'Iniciar Sesión'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
txtUsuario      admin          Válido           El sistema rechaza la autenticación,     X          Muestra mensaje en rojo:
txtPassword     clave_erronea  Inválido         muestra el mensaje "❌ Usuario o                    "❌ Usuario o contraseña
                                                contraseña incorrectos" y limpia                    incorrectos" y enfoca
                                                el campo de contraseña.                             txtPassword.

Post condiciones: La pantalla Login permanece activa y no se inicia sesión.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Mensaje de error claro.          Probador: Juan José Rosero Anacona
```

#### 6.1.3 CU1. Autenticación - Prueba Nº 3 (CP03: Ingreso Directo como Visitante)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP03                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Autenticación y Control de Acceso
CASO DE USO: CU01 - Iniciar Sesión                  
Descripción del caso de prueba: Verificar el acceso rápido en modo lectura mediante el botón 'Ingresar como Visitante'.

CASO DE PRUEBA
Precondiciones: Pantalla MainWindow.xaml desplegada.

Pasos de la prueba:
1. Hacer clic directo en el botón '👁️ Ingresar como Visitante' (btnVisitante).

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
btnVisitante    Click          Válido           Inicia sesión automatizada con rol      X          Abre MenuPrincipalWindow
                                                'Visitante', activa el Banner de                    con Banner de Solo Lectura
                                                Solo Lectura y deshabilita botones                  visible.
                                                de edición.

Post condiciones: Aplicación en modo lectura activo.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Excelente para inspección rápida. Probador: Maikol Andrey Ramírez Claros
```

#### 6.1.4 CU1. Autenticación - Prueba Nº 4 (CP04: Restricción de Privilegios Aprendiz)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP04                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Autenticación y Control de Acceso
CASO DE USO: CU02 - Control de Acceso (RBAC)         
Descripción del caso de prueba: Comprobar que el usuario con rol 'Aprendiz' no tenga visibilidad del módulo de Usuarios ni botones de eliminación.

CASO DE PRUEBA
Precondiciones: Usuario 'aprendiz' registrado con clave '1234'.

Pasos de la prueba:
1. Iniciar sesión con usuario 'aprendiz' y clave '1234'.
2. Verificar el menú lateral (Sidebar).
3. Navegar al módulo de Producción y Lotes.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR      TIPO ESCENARIO                                                SI  NO
txtUsuario      aprendiz   Válido               El botón '👤 Usuarios' debe              X          Oculta botón 'Usuarios' y
txtPassword     1234       Válido               ocultarse del menú lateral y los                    ejecuta OcultarBotonesAccion()
                                                botones de eliminar/editar en                       en vistas operativas.
                                                vistas deben desaparecer.

Post condiciones: Aprendiz opera solo en modo registro/lectura sin gestión administrativa.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: RBAC aplicado correctamente en UI. Probador: Mario Fernando Ortiz Parra
```

#### 6.1.5 CU1. Autenticación - Prueba Nº 5 (CP05: Cierre de Sesión Seguro)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP05                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Autenticación y Control de Acceso
CASO DE USO: CU03 - Cerrar Sesión                    
Descripción del caso de prueba: Verificar la destrucción de la sesión en memoria y el retorno a la ventana Login.

CASO DE PRUEBA
Precondiciones: Usuario con sesión activa en MenuPrincipalWindow.

Pasos de la prueba:
1. Hacer clic en el botón '🚪 Cerrar Sesión' (BtnCerrarSesion) en la barra lateral.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnCerrarSesion Click          Válido           Limpia Session.UsuarioActual = null,     X          Cierra la ventana principal
                                                cierra el MenuPrincipalWindow y                     y despliega nuevamente el
                                                abre de nuevo MainWindow.xaml.                      MainWindow.xaml.

Post condiciones: Sesión destruida correctamente.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Retorno limpio a Login.           Probador: Juan José Rosero Anacona
```

---

### 6.2 Módulo 2: Panel Principal (Dashboard / KPIs / OxyPlot)

#### 6.2.1 CU2. Dashboard - Prueba Nº 1 (CP06: Carga Dinámica de KPIs desde SQLite)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP06                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Panel Principal (Dashboard)
CASO DE USO: CU04 - Visualizar Dashboard            
Descripción del caso de prueba: Validar la correcta lectura y consolidación de métricas de la base de datos en las tarjetas KPI.

CASO DE PRUEBA
Precondiciones: Existencia de datos registrados en lotes, produccion, consumos y muertes.

Pasos de la prueba:
1. Navegar al módulo '🏠 Dashboard'.
2. Verificar las tarjetas de conteo.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
DashboardView   Carga          Válido           Carga sumatorias de SQLite:              X          Tarjetas actualizadas:
                                                - Total Gallinas en lotes activos.                  - Total Gallinas: 1500
                                                - Producción del día.                               - Producción Hoy: 1250
                                                - Tasa de Mortalidad %.                             - Tasa Mortalidad: 0.8%

Post condiciones: KPIs reflejan el estado exacto de SQLite.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Consultas en DashboardService rápidas. Probador: Maikol Andrey Ramírez Claros
```

#### 6.2.2 CU2. Dashboard - Prueba Nº 2 (CP07: Renderizado de Gráfico OxyPlot 7 Días)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP07                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Panel Principal (Dashboard)
CASO DE USO: CU04 - Visualizar Dashboard            
Descripción del caso de prueba: Verificar la generación gráfica de la curva de postura de los últimos 7 días con OxyPlot.

CASO DE PRUEBA
Precondiciones: Módulo Dashboard cargado.

Pasos de la prueba:
1. Inspeccionar el área del gráfico de producción semanal (`plotProduccion`).

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
ObtenerProduccionUltimos7Dias Válido            Renderiza un gráfico de líneas con      X          Gráfico OxyPlot dibujado
                                                eje X (días) y eje Y (cantidad de                   con curva de postura fluida.
                                                huevos).

Post condiciones: Componente visual OxyPlot renderizado.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Alta calidad gráfica vectorial.  Probador: Mario Fernando Ortiz Parra
```

#### 6.2.3 CU2. Dashboard - Prueba Nº 3 (CP08: Visualización Distribución NTC 1240)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP08                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Panel Principal (Dashboard)
CASO DE USO: CU04 - Visualizar Dashboard            
Descripción del caso de prueba: Verificar la distribución proporcional de huevos recolectados en el día por categorías comerciales NTC 1240.

CASO DE PRUEBA
Precondiciones: Registros de producción cargados en la fecha actual.

Pasos de la prueba:
1. Consultar gráfico de barras / distribución por categorías en Dashboard.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
ObtenerDistribucionPorTipo Válido               Agrupa los conteos de Jumbo, AAA,       X          Muestra barras proporcionales
                                                AA, A, B, C y dibuja las barras                     con los totales exactos.
                                                proporcionales.

Post condiciones: Métrica de distribución mostrada correctamente.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Datos consolidados al instante.  Probador: Juan José Rosero Anacona
```

---

### 6.3 Módulo 3: Gestión de Galpones y Lotes

#### 6.3.1 CU3. Lotes - Prueba Nº 1 (CP09: Registro Exitoso de Nuevo Lote)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP09                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Lotes y Galpones
CASO DE USO: CU05 - Registrar Lote                  
Descripción del caso de prueba: Validar la creación e inserción en base de datos de un lote productivo.

CASO DE PRUEBA
Precondiciones: Estar autenticado como Administrador o Aprendiz en la vista `LotesView.xaml`.

Pasos de la prueba:
1. Hacer clic en '➕ Registrar Nuevo Lote'.
2. Seleccionar Galpón: 'Galpón 01'.
3. Ingresar Cantidad Aves: '500'.
4. Ingresar Edad Inicial: '18'.
5. Seleccionar Raza: 'Lohmann Brown'.
6. Pulsar 'Guardar'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Galpon          Galpón 01      Válido           Inserta el registro en la tabla          X          Lote insertado con éxito.
TotalGallinas   500            Válido           'lotes' en SQLite con activo=1 y                    Se actualiza el DataGrid
EdadInicial     18             Válido           refresca la lista.                                  automáticamente.
Raza            Lohmann Brown  Válido

Post condiciones: Lote activo disponible para producción y consumos.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Inserción correcta en SQLite.     Probador: Maikol Andrey Ramírez Claros
```

#### 6.3.2 CU3. Lotes - Prueba Nº 2 (CP10: Validación de Campos Obligatorios)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP10                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Lotes y Galpones
CASO DE USO: CU05 - Registrar Lote                  
Descripción del caso de prueba: Verificar que el sistema impida guardar lotes con cantidad de aves igual o menor a cero.

CASO DE PRUEBA
Precondiciones: Abrir modal de Registro de Lotes (`RegistroLoteWindow.xaml`).

Pasos de la prueba:
1. Seleccionar Galpón: 'Galpón 02'.
2. Ingresar Cantidad Aves: '0'.
3. Pulsar 'Guardar'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
TotalGallinas   0              Inválido         Muestra un mensaje de advertencia:       X          Muestra alerta: "⚠️ Ingrese
                                                "⚠️ Ingrese una cantidad de aves                    una cantidad de aves válida".
                                                válida mayor a cero" y cancela la                   No guarda en BD.
                                                inserción.

Post condiciones: La base de datos no sufre alteraciones.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Validación de entradas correcta. Probador: Mario Fernando Ortiz Parra
```

#### 6.3.3 CU3. Lotes - Prueba Nº 3 (CP11: Cierre de Ciclo de Lote)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP11                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Lotes y Galpones
CASO DE USO: CU06 - Dar de Baja / Cerrar Lote        
Descripción del caso de prueba: Verificar el cambio de estado de un lote activo a inactivo al finalizar su ciclo productivo.

CASO DE PRUEBA
Precondiciones: Lote ID 1 en estado Activo (activo=1).

Pasos de la prueba:
1. Seleccionar el Lote ID 1 en la lista.
2. Hacer clic en 'Finalizar Ciclo Lote'.
3. Confirmar la operación.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnFinalizar    Click          Válido           Ejecuta UPDATE en SQLite asignando       X          Lote actualizado a activo=0
                                                activo = 0 y establece fecha_fin =                  y marcado como 'Inactivo'.
                                                date('now').

Post condiciones: El lote pasa a histórico inactivo.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Transacción relacional correcta. Probador: Juan José Rosero Anacona
```

---

### 6.4 Módulo 4: Producción de Huevos y Visión Artificial / OCR

#### 6.4.1 CU4. Producción - Prueba Nº 1 (CP12: Registro Manual Diarios de Huevos)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP12                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Producción y Visión Artificial
CASO DE USO: CU07 - Registrar Producción Manual    
Descripción del caso de prueba: Validar el ingreso manual del desglose de recolección diaria por categorías NTC 1240.

CASO DE PRUEBA
Precondiciones: Existencia de lotes activos.

Pasos de la prueba:
1. Abrir formulario de registro manual (`RegistrarProduccionWindow.xaml`).
2. Seleccionar Lote: '001 - Galpón 01'.
3. Ingresar: Jumbo=10, AAA=50, AA=100, A=80, B=20, C=5.
4. Pulsar 'Guardar Registro'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Jumbo           10             Válido           Inserta la fila en la tabla produccion   X          Registro guardado. Suma
AAA             50             Válido           y refresca el listado histórico.                    calculada automáticamente.
AA              100            Válido
A               80             Válido

Post condiciones: Registro insertado correctamente en SQLite.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Captura de datos veloz.          Probador: Maikol Andrey Ramírez Claros
```

#### 6.4.2 CU4. Producción - Prueba Nº 2 (CP13: Sumatoria Automática por Trigger SQLite)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP13                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Producción y Visión Artificial
CASO DE USO: CU07 - Registrar Producción Manual    
Descripción del caso de prueba: Verificar la ejecución automática del Trigger `calcular_cantidad_huevos_insert` en la base de datos.

CASO DE PRUEBA
Precondiciones: Inserción de producción efectuada con 10, 50, 100, 80, 20, 5 en las 6 categorías.

Pasos de la prueba:
1. Consultar en SQLite la columna `cantidad_huevos` del registro insertado en el CP12.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Trigger SQL     AFTER INSERT   Válido           El Trigger calcula automáticamente:     X          La columna `cantidad_huevos`
                                                10+50+100+80+20+5 = 265 y actualiza                 almacena exactamente 265.
                                                la columna `cantidad_huevos`.

Post condiciones: Integridad de datos calculada por el motor de base de datos.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Desempeño óptimo de Triggers SQL. Probador: Mario Fernando Ortiz Parra
```

#### 6.4.3 CU4. Producción - Prueba Nº 3 (CP14: Conexión y Streaming de Video en Vivo)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP14                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Producción y Visión Artificial
CASO DE USO: CU08 - Clasificación IA / Báscula     
Descripción del caso de prueba: Verificar la conexión HTTP entre la ventana WPF `ClasificarIAWindow` y el servidor Python (`localhost:5000`).

CASO DE PRUEBA
Precondiciones: Ejecución del microservicio `weight_detector.py`.

Pasos de la prueba:
1. Abrir la ventana '🤖 Clasificación por IA'.
2. Hacer clic en '▶️ Iniciar Cámara'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnIniciar      Click          Válido           Conecta con http://127.0.0.1:5000/feed   X          Transmite video en directo
                                                y muestra el flujo de video en el                   en el control `imgCamara` a
                                                control WPF `imgCamara`.                            30 FPS.

Post condiciones: Streaming de visión por computador activo.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Integración C#/Python fluida.    Probador: Juan José Rosero Anacona
```

#### 6.4.4 CU4. Producción - Prueba Nº 4 (CP15: Clasificación Automatizada por OCR Báscula)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP15                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Producción y Visión Artificial
CASO DE USO: CU08 - Clasificación IA / Báscula     
Descripción del caso de prueba: Probar la detección de gramos en báscula digital vía OCR y su clasificación automática NTC 1240.

CASO DE PRUEBA
Precondiciones: Transmisión de video activa y huevo de 63.5g sobre la báscula.

Pasos de la prueba:
1. Colocar un huevo de 63.5g en la zona de pesaje.
2. Observar la lectura en pantalla y presionar la Tecla Espacio o clic en 'Registrar Huevo'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Báscula OCR     63.5g          Válido           El OCR lee '63.5g', clasifica            X          Muestra Toast: "Registro
                                                automáticamente como categoría 'AA'                  exitoso de huevo AA", e
                                                e incrementa el contador de AA.                     incrementa txtAA.

Post condiciones: Huevo clasificado y sumado a la categoría AA.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Lectura OCR precisa e instantánea. Probador: Mario Fernando Ortiz Parra
```

#### 6.4.5 CU4. Producción - Prueba Nº 5 (CP16: Persistencia de Calibración ROI)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP16                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Producción y Visión Artificial
CASO DE USO: CU08 - Clasificación IA / Báscula     
Descripción del caso de prueba: Validar la modificación y persistencia del encuadre ROI en el archivo `roi_config.json`.

CASO DE PRUEBA
Precondiciones: Ventana `ClasificarIAWindow` abierta.

Pasos de la prueba:
1. Usar los botones de ajuste para mover la caja ROI: X=250, Y=370, W=160, H=80.
2. Hacer clic en '💾 Guardar Calibración'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnGuardar      Click          Válido           Envía POST a /update_config en Python    X          Guarda coordenadas en
                                                y sobrescribe el archivo JSON                       `roi_config.json` y confirma
                                                local `roi_config.json`.                            con mensaje de éxito.

Post condiciones: Nuevas coordenadas guardadas permanentemente.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Persistencia JSON correcta.      Probador: Maikol Andrey Ramírez Claros
```

---

### 6.5 Módulo 5: Alimentos y Consumos

#### 6.5.1 CU5. Alimentos - Prueba Nº 1 (CP17: Reabastecimiento de Alimento)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP17                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Alimentos e Inventario
CASO DE USO: CU09 - Reabastecer Alimento            
Descripción del caso de prueba: Validar el ingreso de compras de alimento concentrado incrementando el stock disponible.

CASO DE PRUEBA
Precondiciones: Estar en la vista `AlimentoView.xaml`.

Pasos de la prueba:
1. Hacer clic en '➕ Agregar Alimento'.
2. Nombre: 'Concentrado Postura Fase 1'.
3. Cantidad (Kg): '1000'.
4. Precio por Kg: '2500'.
5. Guardar.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Nombre          Postura F1     Válido           Inserta el alimento en la tabla          X          Alimento insertado.
CantidadKg      1000           Válido           alimentos y actualiza el stock                      Stock incrementado en 1000 kg.
PrecioKg        2500           Válido           disponible.

Post condiciones: Stock disponible de alimento incrementado.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Actualización de inventario ok.  Probador: Juan José Rosero Anacona
```

#### 6.5.2 CU5. Alimentos - Prueba Nº 2 (CP18: Registro de Consumo por Lote)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP18                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Alimentos e Inventario
CASO DE USO: CU10 - Registrar Consumo               
Descripción del caso de prueba: Probar el descuento de alimento por consumo diario suministrado a un lote.

CASO DE PRUEBA
Precondiciones: Existencia de stock de alimento y lote activo.

Pasos de la prueba:
1. Hacer clic en '🍽️ Registrar Consumo'.
2. Seleccionar Lote: '001 - Galpón 01'.
3. Seleccionar Alimento: 'Concentrado Postura Fase 1'.
4. Cantidad (Kg): '120'.
5. Guardar.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Lote            001            Válido           Inserta el registro en consumos y        X          Consumo registrado y stock
Alimento        Postura F1     Válido           descuenta 120 kg del inventario de                  de alimento reducido a 880 kg.
CantidadKg      120            Válido           alimentos.

Post condiciones: Trazabilidad de consumo registrada y stock descontado.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Descuento en tiempo real.        Probador: Mario Fernando Ortiz Parra
```

#### 6.5.3 CU5. Alimentos - Prueba Nº 3 (CP19: Prevención de Saldos Negativos)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP19                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Alimentos e Inventario
CASO DE USO: CU10 - Registrar Consumo               
Descripción del caso de prueba: Validar que el sistema impida registrar salidas de alimento superiores a la existencia en almacén.

CASO DE PRUEBA
Precondiciones: Stock actual de alimento = 880 kg.

Pasos de la prueba:
1. Intentar registrar un consumo de '1500 kg' para el alimento 'Concentrado Postura Fase 1'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
CantidadKg      1500           Excedente        El sistema detecta que 1500 > 880,       X          Lanza alerta: "⚠️ Stock
                                                bloquea la transacción y muestra                    insuficiente para realizar la
                                                alerta de insumo insuficiente.                      salida" y cancela operacion.

Post condiciones: El inventario no sufre inconsistencias.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Validación de negocio correcta.  Probador: Maikol Andrey Ramírez Claros
```

---

### 6.6 Módulo 6: Sanidad y Mortalidad

#### 6.6.1 CU6. Salud - Prueba Nº 1 (CP20: Reporte Diario de Muertes)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP20                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Salud y Mortalidad
CASO DE USO: CU11 - Reportar Mortalidad             
Descripción del caso de prueba: Registrar la baja de aves especificando la causa observada.

CASO DE PRUEBA
Precondiciones: Estar en la vista `MuertesView.xaml`.

Pasos de la prueba:
1. Hacer clic en '➕ Registrar Muerte'.
2. Seleccionar Lote: '001 - Galpón 01'.
3. Cantidad: '3'.
4. Causa: 'Causa Física / Asfixia'.
5. Guardar.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Lote            001            Válido           Inserta la fila en la tabla muertes      X          Muerte registrada en BD.
Cantidad        3              Válido           con la fecha del día y la causa.                    Aparece en el DataGrid.
Causa           Asfixia        Válido

Post condiciones: Registro sanitario guardado.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Registro de bajas correcto.      Probador: Juan José Rosero Anacona
```

#### 6.6.2 CU6. Salud - Prueba Nº 2 (CP21: Recálculo de Censo de Aves Vivas)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP21                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Salud y Mortalidad
CASO DE USO: CU11 - Reportar Mortalidad             
Descripción del caso de prueba: Comprobar que las muertes reportadas descuenten automáticamente del total de aves del lote.

CASO DE PRUEBA
Precondiciones: Lote 001 con 500 gallinas iniciales y 3 muertes reportadas en CP20.

Pasos de la prueba:
1. Consultar el censo de gallinas del Lote 001 en el Dashboard o vista de Lotes.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Censo Aves      Consulta       Válido           Calcula (Total Inicial - Suma Muertes): X          El censo muestra 497 gallinas
                                                500 - 3 = 497 gallinas vivas.                       vivas activas.

Post condiciones: Censo avícola actualizado.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Trazabilidad exacta.             Probador: Mario Fernando Ortiz Parra
```

#### 6.6.3 CU6. Salud - Prueba Nº 3 (CP22: Registro de Tratamiento Veterinario)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP22                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Salud y Mortalidad
CASO DE USO: CU12 - Registrar Tratamiento Veterinario
Descripción del caso de prueba: Prescribir un plan de vacunación o medicamento a un galpón.

CASO DE PRUEBA
Precondiciones: Vista `SaludView.xaml` activa.

Pasos de la prueba:
1. Pulsar '➕ Nuevo Tratamiento'.
2. Lote: '001'. Galpón: 'Galpón 01'.
3. Tratamiento: 'Vacuna Newcastle'.
4. Estado: 'Pendiente'.
5. Descripción: 'Aplicación en agua de bebida'.
6. Guardar.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
Nombre          Newcastle      Válido           Inserta el registro en la tabla          X          Tratamiento creado con estado
Estado          Pendiente      Válido           tratamientos y lo visualiza en la                   'Pendiente'.
Descripcion     Agua bebida    Válido           tarjeta de seguimiento sanitario.

Post condiciones: Hoja de vida veterinaria actualizada.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Control sanitario completo.      Probador: Maikol Andrey Ramírez Claros
```

---

### 6.7 Módulo 7: Reportes y Exportación PDF/Excel

#### 6.7.1 CU7. Reportes - Prueba Nº 1 (CP23: Filtrado Parametrizado por Fechas)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP23                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Consultas, Reportes y Exportación
CASO DE USO: CU13 - Consultar y Exportar Reportes  
Descripción del caso de prueba: Filtrar registros de producción y consumos especificando fecha desde y hasta.

CASO DE PRUEBA
Precondiciones: Estar en la vista `InventarioView.xaml`.

Pasos de la prueba:
1. Seleccionar Fecha Desde: '01/07/2026'.
2. Seleccionar Fecha Hasta: '26/07/2026'.
3. Hacer clic en '🔍 Consultar / Filtrar'.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
dpDesde         01/07/2026     Válido           Ejecuta las consultas en                 X          Filtra la lista mostrando
dpHasta         26/07/2026     Válido           InventarioService restringiendo las                 únicamente las transacciones del
                                                fechas al rango seleccionado.                       periodo seleccionado.

Post condiciones: Datos filtrados listos para exportar.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Filtrado SQL instantáneo.        Probador: Juan José Rosero Anacona
```

#### 6.7.2 CU7. Reportes - Prueba Nº 2 (CP24: Exportación Nativa a PDF con QuestPDF)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP24                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Consultas, Reportes y Exportación
CASO DE USO: CU13 - Consultar y Exportar Reportes  
Descripción del caso de prueba: Verificar la compilación y generación de un documento PDF estructurado.

CASO DE PRUEBA
Precondiciones: Registros filtrados en pantalla.

Pasos de la prueba:
1. Hacer clic en el botón '📄 Exportar PDF'.
2. Seleccionar ruta de guardado: `Reporte_Produccion.pdf`.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnExportarPDF  Click          Válido           Compila el reporte usando la librería    X          Genera el archivo PDF con
                                                QuestPDF, incluye encabezados,                      diseño profesional y lanza
                                                tablas formateadas y totales.                       confirmación de guardado.

Post condiciones: Archivo PDF válido generado en disco.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Alta calidad tipográfica PDF.   Probador: Mario Fernando Ortiz Parra
```

#### 6.7.3 CU7. Reportes - Prueba Nº 3 (CP25: Exportación a Excel con ClosedXML)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP25                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Consultas, Reportes y Exportación
CASO DE USO: CU13 - Consultar y Exportar Reportes  
Descripción del caso de prueba: Generar una hoja de cálculo ejecutable en Excel (.xlsx) mediante ClosedXML.

CASO DE PRUEBA
Precondiciones: Vista de reportes activa.

Pasos de la prueba:
1. Hacer clic en '📊 Exportar Excel'.
2. Guardar como `Consolidado_Avicola.xlsx`.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnExportarXLS  Click          Válido           Genera un libro de Excel con ClosedXML   X          Crea el archivo .xlsx con
                                                estructurando columnas, encabezados                 formato contable compatible con
                                                y formatos numéricos.                               Microsoft Excel.

Post condiciones: Archivo Excel generado correctamente.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Compatible con Excel / Calc.    Probador: Maikol Andrey Ramírez Claros
```

---

### 6.8 Módulo 8: Administración de Usuarios

#### 6.8.1 CU8. Usuarios - Prueba Nº 1 (CP26: Registro de Nuevo Usuario)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP26                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Usuarios y Perfiles
CASO DE USO: CU14 - Administrar Usuarios           
Descripción del caso de prueba: Crear una nueva cuenta de acceso con asignación de rol.

CASO DE PRUEBA
Precondiciones: Iniciar sesión como Administrador en `UsuariosView.xaml`.

Pasos de la prueba:
1. Pulsar '➕ Nuevo Usuario'.
2. Nombre: 'Carlos Pérez'.
3. Usuario: 'cperez'.
4. Contraseña: '5678'.
5. Rol: 'Aprendiz'.
6. Email: 'cperez@layinghens.com'.
7. Guardar.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
nombre_usuario  cperez         Válido           Inserta el usuario en la tabla           X          Usuario creado con éxito y
rol             Aprendiz       Válido           'usuarios' de SQLite y actualiza la                 mostrado en el catálogo de
                                                lista de usuarios.                                  usuarios.

Post condiciones: Nueva cuenta habilitada para iniciar sesión.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Creación relacional correcta.    Probador: Juan José Rosero Anacona
```

#### 6.8.2 CU8. Usuarios - Prueba Nº 2 (CP27: Restablecimiento de Contraseña)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP27                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Usuarios y Perfiles
CASO DE USO: CU14 - Administrar Usuarios           
Descripción del caso de prueba: Permitir al Administrador cambiar la clave de acceso de un usuario.

CASO DE PRUEBA
Precondiciones: Seleccionar el usuario 'cperez'.

Pasos de la prueba:
1. Hacer clic en '✏️ Editar Usuario' o 'Cambiar Contraseña'.
2. Ingresar Nueva Contraseña: 'newpass2026'.
3. Guardar Cambios.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
password        newpass2026    Válido           Ejecuta UPDATE usuarios SET password =   X          Contraseña actualizada en BD.
                                                'newpass2026' WHERE nombre_usuario                  El usuario 'cperez' ya puede
                                                = 'cperez'.                                         ingresar con su nueva clave.

Post condiciones: Contraseña del usuario modificada.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Cambio inmediato.                 Probador: Mario Fernando Ortiz Parra
```

#### 6.8.3 CU8. Usuarios - Prueba Nº 3 (CP28: Eliminación Permanente de Usuario)
```
INFORMACIÓN GLOBAL DEL CASO DE PRUEBA
CASO DE PRUEBA No.: CP28                            VERSIÓN DE EJECUCIÓN: 1.0.0
FECHA EJECUCIÓN: 26/07/2026                         MODULO DEL SISTEMA: Gestión de Usuarios y Perfiles
CASO DE USO: CU14 - Administrar Usuarios           
Descripción del caso de prueba: Validar la eliminación permanente de una cuenta de usuario.

CASO DE PRUEBA
Precondiciones: Usuario 'cperez' seleccionado.

Pasos de la prueba:
1. Hacer clic en el botón '🗑️ Eliminar Usuario'.
2. Confirmar en el cuadro de diálogo emergente.

DATOS DE ENTRADA                                RESPUESTA ESPERADA DE LA APLICACIÓN     COINCIDE    RESPUESTA DEL SISTEMA
CAMPO           VALOR          TIPO ESCENARIO                                            SI  NO
BtnEliminar     Click          Válido           Ejecuta DELETE FROM usuarios WHERE       X          Usuario eliminado de SQLite
                                                nombre_usuario = 'cperez' y remueve                 y removido del DataGrid.
                                                el registro de la interfaz.

Post condiciones: Cuenta removida de la base de datos.

RESULTADOS DE LA PRUEBA
Defectos y desviaciones: N/A                     Veredicto: EXITOSO
Observaciones: Eliminación segura.              Probador: Maikol Andrey Ramírez Claros
```
