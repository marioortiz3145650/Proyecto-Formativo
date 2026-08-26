# Especificación de Requerimientos de Software (ERS)
## Proyecto: Laying Hens
**Versión:** 1.0.0  
**Fecha:** 26/07/2026  
**Programa:** Análisis y Desarrollo de Software (ADSO) - Centro de Gestión y Desarrollo Sostenible Surcolombiano (SENA)

---

## HISTORIAL DE REVISIÓN

| VERSIÓN | FECHA | ELABORACIÓN (Responsables) | REVISIÓN (Responsables) |
| :--- | :--- | :--- | :--- |
| **1.0.0** | 26/07/2026 | Juan José Rosero Anacona, Mario Fernando Ortiz Parra, Maikol Andrey Ramírez Claros | Janier Ballesteros (Instructor SENA) |

### CAMBIOS RESPECTO A LA VERSIÓN ANTERIOR
| VERSIÓN | MODIFICACIÓN RESPECTO VERSIÓN ANTERIOR |
| :--- | :--- |
| **1.0.0** | Versión inicial completa y alineada con la arquitectura de escritorio C# WPF (.NET 8), persistencia SQLite, motor de visión artificial Python/OpenCV y generación de reportes QuestPDF/ClosedXML. |

---

## Tabla de Contenido
1. **Introducción**  
   1.1 Propósito  
   1.2 Alcance  
   1.3 Definiciones, Acrónimos y Abreviaturas  
   1.4 Responsables e involucrados  
   1.5 Referencias (bibliografía o webgrafía)  
2. **Descripción general**  
   2.1 Perspectiva del producto  
     2.1.1 Interfaces del usuario  
     2.1.2 Mapa de Navegación  
   2.2 Características del producto  
     2.2.1 Funciones del producto (Módulos del Sistema)  
   2.3 Características del usuario  
     2.3.1 Administrador  
     2.3.2 Aprendiz  
     2.3.3 Visitante  
3. **Especificación de requisitos**  
   3.1 Requisitos funcionales (RF01 - RF40)  
     3.1.1 Clasificación de requisitos funcionales  
   3.2 Requisitos Técnicos (RT01 - RT10)  
     3.2.1 Clasificación de requisitos técnicos  
   3.3 Requisitos no funcionales (Usabilidad, Confiabilidad, Seguridad, Eficiencia, Portabilidad, Mantenibilidad, Soportabilidad)  
4. **Aspectos legales (normas o leyes)**  
5. **Restricciones del software**  
6. **Anexos**  

---

# 1. Introducción

El presente documento constituye la **Especificación de Requerimientos de Software (ERS)** para la plataforma integral **Laying Hens**, un sistema de información para escritorio desarrollado bajo el programa de formación **Análisis y Desarrollo de Software (ADSO - Ficha 3145650)** del Servicio Nacional de Aprendizaje (SENA).

La solución tecnológica reemplaza las libretas de campo y los registros físicos manuales en unidades de producción avícola por una plataforma digital centralizada de alta eficiencia. El sistema automatiza el control del ciclo productivo avícola, el inventario de lotes y galpones, el consumo diario de alimento concentrado, el seguimiento de la tasa de mortalidad, la administración de tratamientos veterinarios y la clasificación inteligente de huevos comerciales apoyada por visión artificial y lectura OCR de básculas digitales.

La arquitectura del sistema está basada en una aplicación nativa de escritorio en **C# (.NET 8.0 WPF)**, persistencia relacional local mediante **SQLite**, graficación interactiva con **OxyPlot**, generación estructurada de reportes en **PDF (QuestPDF)** y **Excel (ClosedXML)**, e integración cliente-servidor HTTP local con un subsistema de visión por computador en **Python 3 / OpenCV / Tesseract OCR**.

## 1.1 Propósito
El propósito fundamental de este documento es definir, formalizar y detallar rigurosamente los requisitos funcionales, técnicos y no funcionales que rigen el desarrollo y operación del sistema **Laying Hens**. Funciona como la guía técnica de referencia principal para la evaluación, auditoría académica del SENA, pruebas de calidad, mantenimiento y futuras extensiones del software.

## 1.2 Alcance
El sistema **Laying Hens** abarca la digitalización e integración total de las actividades técnico-operativas y administrativas de la granja avícola. Los componentes principales dentro del alcance son:
1. **Autenticación y Control de Acceso por Roles (RBAC):** Inicio de sesión seguro, control de permisos (Administrador, Aprendiz, Visitante), sesión persistente en memoria y modo lectura para visitantes.
2. **Tablero de Control Ejecutivo (Dashboard):** Visualización interactiva en tiempo real de indicadores clave de rendimiento (KPIs), producción acumulada, porcentaje de postura, censo de aves vivas, gráficos de tendencia de postura de 7 días (OxyPlot) y distribución por categorías NTC 1240.
3. **Gestión de Galpones y Lotes Productivos:** Catalogación de galpones físicos, creación, seguimiento de edad en semanas, raza de aves (ej. Lohmann Brown, Hy-Line) y cierre de lotes productivos.
4. **Registro de Producción y Clasificación por Visión Artificial / OCR:** Formulario para recolección manual e interfaz especializada con captura de video en vivo (`ClasificarIAWindow`), delimitación calibrable de ROI (Region of Interest), segmentación elíptica y lectura OCR en pantalla de báscula digital con clasificación comercial según la **NTC 1240** (Jumbo, AAA, AA, A, B, C).
5. **Gestión de Inventario de Alimentos y Consumos:** Administración de tipos de alimento concentrado, registro de stock en kilogramos, precio por kg, trazabilidad de salidas/consumos diarios asignados a lotes y alertas de bajo stock.
6. **Sanidad Avícola, Tratamientos y Control de Mortalidad:** Reporte diario de muertes por lote especificando causas, recálculo automático del censo de aves vivas y registro de tratamientos sanitarios, vacunaciones y medicaciones con control de estado.
7. **Módulo de Consultas, Reportes y Exportación (PDF / Excel):** Generación de informes consolidados con filtros por rango de fecha y lote, exportación nativa a PDF mediante QuestPDF y hojas de cálculo en Excel con ClosedXML.
8. **Administración de Usuarios y Perfiles:** Gestión de cuentas de usuario (CRUD), actualización de datos personales, cambio de contraseñas y auditoría de registro.

## 1.3 Definiciones, Acrónimos y Abreviaturas
* **ERS:** Especificación de Requerimientos de Software (estándar IEEE 830).
* **Laying Hens:** Sistema de información de escritorio para la gestión avícola de ponedoras.
* **SENA / CGDSS:** Servicio Nacional de Aprendizaje - Centro de Gestión y Desarrollo Sostenible Surcolombiano.
* **WPF:** Windows Presentation Foundation (Tecnología de interfaz gráfica en C# / .NET 8).
* **SQLite:** Motor de base de datos relacional ligero contenido en archivo local (`laying_hens.db`).
* **NTC 1240:** Norma Técnica Colombiana para la clasificación comercial de huevos de gallina por peso.
* **ROI (Region of Interest):** Región de Interés delimitada visualmente en el feed de la cámara para enfocar la lectura OCR o el análisis volumétrico.
* **OCR (Optical Character Recognition):** Reconocimiento óptico de caracteres para la lectura automática de los dígitos de la báscula digital mediante Tesseract / EasyOCR.
* **RBAC (Role-Based Access Control):** Control de acceso basado en roles.
* **OpenCV:** Librería de visión artificial de código abierto utilizada en el microservicio Python.

## 1.4 Responsables e involucrados

| Nombre | Tipo | Rol |
| :--- | :--- | :--- |
| **Mario Fernando Ortiz Parra** | Responsable | Aprendiz Desarrollador Lead (Backend C# / WPF / Python Visión) |
| **Juan José Rosero Anacona** | Responsable | Aprendiz Desarrollador (Frontend WPF / UI XAML / BD SQLite) |
| **Maikol Andrey Ramírez Claros** | Responsable | Aprendiz Desarrollador (Reportes PDF/Excel / Integración) |
| **Instructores SENA (Janier Ballesteros)** | Involucrados | Supervisión técnica, metodológica y pedagógica |
| **Administrador de la Unidad Avícola** | Involucrado | Cliente final / Usuario de la plataforma |

## 1.5 Referencias (bibliografía o webgrafía)
1. **Documentación Microsoft .NET 8 & WPF:** https://learn.microsoft.com/es-es/dotnet/desktop/wpf/
2. **Documentación SQLite & Microsoft.Data.Sqlite:** https://learn.microsoft.com/es-es/dotnet/standard/data/sqlite/
3. **OpenCvSharp4 & OpenCV Python Documentation:** https://opencv.org/
4. **ICONTEC NTC 1240:** Huevos frescos de gallina para consumo humano - Clasificación comercial.
5. **QuestPDF Documentation:** https://www.questpdf.com/
6. **OxyPlot Documentation:** https://oxyplot.github.io/

---

# 2. Descripción general

## 2.1 Perspectiva del producto
**Laying Hens** es un software de escritorio nativo desarrollado para el sistema operativo Microsoft Windows. Integra una interfaz rica y fluida en WPF con un motor de persistencia relacional SQLite y un microservicio en segundo plano de visión por computador basado en Python 3 (Flask + OpenCV + Tesseract).

```
+-------------------------------------------------------------------------+
|                        LAYING HENS - SISTEMA WPF                        |
|                                                                         |
|  +--------------------+   SQLite Connection   +----------------------+  |
|  | Interfaz WPF (C#)  | <-------------------> | DB (laying_hens.db)  |  |
|  +--------------------+                       +----------------------+  |
|           |                                                             |
|           | HTTP API (localhost:5000)                                   |
|           v                                                             |
|  +-------------------------------------------------------------------+  |
|  | Microservicio Python (weight_detector.py + OpenCV + OCR + Cam)   |  |
|  +-------------------------------------------------------------------+  |
+-------------------------------------------------------------------------+
```

### 2.1.1 Interfaces del usuario
1. **Ventana Login (`MainWindow.xaml`):** Autenticación de usuario con ingreso de credenciales, botón para mostrar/ocultar clave, opción de ingreso directo en modo **Visitante** y validación en SQLite.
2. **Menú Principal (`MenuPrincipalWindow.xaml`):** Contenedor principal con barra superior personalizable, navegación lateral (Sidebar) animada con submenús plegables, banner de advertencia para usuarios de modo lectura y área de contenido dinámico.
3. **Panel Principal (`DashboardView.xaml`):** Tablero visual con tarjetas KPI (Total Gallinas, Total Huevos, Producción Hoy, Consumo Alimento, Total Muertes, Lotes Activos, Tasa Mortalidad, Alimento Disponible), gráfico interactivo de producción de 7 días (OxyPlot) y gráfico de distribución por tipo de huevo.
4. **Gestión de Lotes y Galpones (`LotesView.xaml` & `RegistroLoteWindow.xaml`):** Tabla interactiva con filtro de lotes por galpón y estado, desplegable de razas, cálculo de edad inicial y modal para crear/editar lotes.
5. **Registro de Producción Diaria (`ProduccionView.xaml` & `RegistrarProduccionWindow.xaml`):** Formulario para ingreso manual por galpón y fecha, casillas para cada categoría NTC 1240 y cálculo automático del total de huevos mediante triggers en la base de datos.
6. **Clasificación por IA y Báscula (`ClasificarIAWindow.xaml`):** Estación de pesaje en tiempo real que previsualiza la cámara web, detecta automáticamente la báscula y el huevo, realiza lectura OCR de gramos, clasifica según rango NTC 1240, permite calibración interactiva del encuadre ROI/Zona Huevo (`roi_config.json`) y guarda directamente en la base de datos.
7. **Gestión de Alimentos y Consumos (`AlimentoView.xaml` & Dialogs):** Administración del catálogo de insumos alimenticios, registro de precios por kg, stock actual y formulario de salidas/consumos por lote.
8. **Control de Mortalidad (`MuertesView.xaml` & `RegistroMuerteWindow.xaml`):** Módulo de registro de bajas de aves por galpón, lote y causa observada, con actualización automática del inventario de gallinas vivas.
9. **Tratamientos Sanitarios (`SaludView.xaml` & `RegistrarTratamientoDialog.xaml`):** Hoja de vida veterinaria para el control de vacunas y medicamentos prescritos por galpón.
10. **Reportes e Inventarios (`InventarioView.xaml`):** Panel con filtros de fecha (desde/hasta) para la generación y exportación directa de informes a formato PDF (QuestPDF) o Excel (ClosedXML).
11. **Gestión de Usuarios (`UsuariosView.xaml` & `EditarUsuarioDialog.xaml`):** Administración CRUD de cuentas de usuarios, asignación de roles (Administrador, Aprendiz, Visitante) y restablecimiento de contraseña.

### 2.1.2 Mapa de Navegación
```
[ MainWindow (Login) ]
       |
       +---> [ Ingreso Visitante (Modo Lectura) ]
       |
       +---> [ MenuPrincipalWindow ]
                   |
                   ├──> 🏠 Dashboard (KPIs, Gráficos OxyPlot)
                   ├──> 📊 Producción (Manual & 🤖 Clasificación IA / Báscula)
                   ├──> 🐣 Lotes & Galpones (Lista de Lotes, Registro)
                   ├──> 💀 Muertes (Reporte de Bajas, Causas)
                   ├──> 💊 Salud (Tratamientos Veterinarios)
                   ├──> 🍎 Alimentos (Catálogo, Consumos por Lote)
                   ├──> 📦 Reportes (Exportación PDF / Excel)
                   └──> 👤 Usuarios (Administración RBAC - Solo Admin)
```

## 2.2 Características del producto

### 2.2.1 Funciones del producto (Módulos del Sistema)

#### 2.2.1.1 Módulo de Inicio (Dashboard / Panel Principal)

**Descripción general:**  
El Dashboard (`DashboardView.xaml`) es el motor analítico de primera vista y la página de aterrizaje del sistema tras la autenticación. Su propósito es agregar, calcular y renderizar de forma asíncrona grandes volúmenes de datos transaccionales, traduciéndolos en métricas operativas instantáneas (KPIs). Utiliza la librería OxyPlot para evitar bloqueos en el hilo principal (UI Thread) durante el pintado de gráficos complejos.

**Funciones clave y flujo operativo:**
* **Motor de agregación SQL en tiempo real:** Ejecuta consultas `SUM`, `COUNT` y `AVG` optimizadas contra las tablas `lotes`, `produccion`, y `consumos` para generar los KPI del día en curso sin penalizar el rendimiento del sistema.
* **Cálculo del Censo Aviar Dinámico:** Evalúa la fórmula `(Total Aves Ingresadas) - (Total Bajas Históricas)` agrupando por galpones activos para presentar el número real y auditado de aves vivas en producción.
* **Gráficos vectoriales renderizados por OxyPlot:** 
  * *Gráfico de Tendencia (Líneas):* Grafica la curva de recolección de los últimos 7 días. Requiere interpolación de datos para predecir caídas de postura.
  * *Gráfico de Distribución (Barras):* Segrega la producción diaria exacta por calibres de peso (Jumbo a C), mostrando visualmente el pico productivo y la eficiencia del concentrado.
* **Sistema semafórico de alertas:** Las tarjetas de KPI implementan conversores de valor (`IValueConverter` en XAML) que cambian el color de fondo a rojo (crítico) o amarillo (precaución) si detectan umbrales peligrosos (ej. stock de alimento por debajo del límite sugerido).

**Entradas, validaciones técnicas y salidas:**
* **Entradas:** Ejecución transparente mediante `DashboardService.CargarDatosAsincrono()`. Los parámetros de entrada son las fechas del sistema local (`DateTime.Now`).
* **Validaciones técnicas:** Tratamiento seguro de valores nulos o divisiones por cero (ej. cuando no existen lotes, la tasa de mortalidad no falla, sino que retorna 0%).
* **Salidas:** Renderizado del componente `PlotView` de OxyPlot y actualización de las propiedades enlazadas (`Binding`) del patrón MVVM o Code-Behind.

---

#### 2.2.1.2 Módulo de Producción de Huevos y Visión Artificial

**Descripción general:**  
Gestionado por `ProduccionView.xaml` y la estación `ClasificarIAWindow.xaml`, es el componente tecnológicamente más avanzado del sistema. Fusiona el registro clásico de recolección de base de datos con un microservicio local en Python (OpenCV/Flask/OCR) que actúa en segundo plano para clasificar instantáneamente el producto terminado. La calibración del sistema de visión (`roi_config.json`) se realiza directamente desde la vista de IA.

**Funciones clave y flujo operativo:**
* **Flujo Manual de Producción:** Permite la digitación en matriz de las seis categorías de la norma colombiana NTC 1240. Al hacer "Guardar", un `TRIGGER` en SQLite suma internamente `Jumbo + AAA + AA + A + B + C` y almacena el gran total en el campo `total_huevos` garantizando coherencia absoluta.
* **Microservicio Python y Tesseract OCR (Flujo Automatizado):**
  1. La aplicación WPF lanza peticiones HTTP asíncronas (`GET http://127.0.0.1:5000/feed`) a alta frecuencia.
  2. Python procesa el flujo de la cámara, localiza la pantalla de la báscula digital basándose en el cuadrante de interés (ROI) pre-configurado y extrae el gramaje mediante Tesseract OCR.
  3. Simultáneamente, detecta la silueta del huevo para estimar el volumen en cm³.
  4. Clasifica la lectura (ej. "Lectura: 62g -> Categoría: AA") y la envía encapsulada en JSON hacia C#.
* **Calibración Intramódulo:** Desde la misma interfaz, el Administrador puede ajustar las coordenadas (X, Y) de la cámara y la relación `px_per_mm` guardando los ajustes transparentemente en el archivo local `roi_config.json`.

**Validaciones técnicas y reglas operativas:**
* **Algoritmo de clasificación estricto (NTC 1240):** Jumbo (>73g), AAA (67-73g), AA (60-66g), A (53-59g), B (46-52g), C (<46g).
* **Bloqueo y confirmación visual:** C# espera a que el peso se estabilice (lock-in) para registrar la categoría previniendo conteos erróneos por fluctuación. Si el script Python falla, WPF captura la excepción `HttpRequestException` para evitar cierres abruptos (crashes).

---

#### 2.2.1.3 Módulo de Gestión de Lotes (Incluye Muertes y Tratamientos)

**Descripción general:**  
Este módulo agrupa la gestión integral del ciclo biológico aviar. En la interfaz (menú lateral), se despliega como una jerarquía que contiene: **Lista de Lotes**, **Muertes** y **Tratamientos (Salud)**. Su misión es mantener actualizada la infraestructura (Galpones), la trazabilidad biológica y el control epidemiológico.

**Funciones clave y flujo operativo:**
* **Gestión de Lotes y Galpones (`LotesView.xaml`):** Registra el alojamiento de aves. Un hilo secundario calcula semanalmente la "Edad en Semanas" del lote. El Administrador puede cambiar el estado a "Inactivo", lo cual bloquea inserciones transaccionales futuras.
* **Reporte de Mortalidad (`MuertesView.xaml`):** Impacta directamente el inventario. La inserción persistente en la tabla `muertes` (con su tipificación de causa) detona la actualización de las proyecciones aviares. Cada baja es descontada en tiempo real de la base productiva del lote asignado mediante Data Binding y Triggers de base de datos.
* **Hoja de Vida Clínica (`SaludView.xaml`):** Gestión de posología veterinaria. Permite agendar protocolos de vacunación o antibióticos (dosis, periodo de aplicación) gestionando estados semafóricos (`Pendiente`, `En Curso`, `Completado`).
* **Algoritmo de Tasa de Mortalidad:** Computa al vuelo el indicador mediante la fórmula `(Acumulado de Bajas / Aves Iniciales del Lote) * 100`.

**Validaciones técnicas y reglas operativas:**
* **Integridad Referencial Estricta (RESTRICT):** No se permite eliminar un Galpón si contiene Lotes históricos, ni un Lote si posee registros de producción o muertes.
* **Restricción Lógico-Matemática Inquebrantable:** La suma total de bajas reportadas jamás puede exceder la cantidad inicial de aves del lote. El sistema y la base de datos bloquean inserciones que intenten sobrepasar este límite físico.

---

#### 2.2.1.4 Módulo de Gestión de Alimento

**Descripción general:**  
Administrado a través de `AlimentoView.xaml`, este módulo funciona como un sistema de control de Entradas y Salidas de inventario. Controla la tabla maestro de catálogos de alimentos concentrados y la tabla transaccional de abastecimientos y consumos para mantener la trazabilidad financiera del inventario físico.

**Funciones clave y flujo operativo:**
* **Gestión de Catálogo Base:** Permite registrar tipos de alimento con su presentación física (kg) y precio ponderado por unidad.
* **Abastecimiento (Entradas):** Operación algorítmica de suma. Ingresar una compra inyecta kilogramos al stock disponible global.
* **Consumo por Lote (Salidas):** Operación de resta diaria. El galponero reporta los kilogramos servidos a un lote específico.
* **Contabilización de Costos:** Automáticamente, la aplicación multiplica los kilogramos consumidos por el costo unitario del concentrado al momento del suministro, facilitando el cálculo del costo de producción por lote.

**Validaciones técnicas y reglas operativas:**
* **Bloqueo de saldo negativo (Rollback):** El método de servicio extrae primero el stock actual. Si `Cantidad a Consumir > Stock Actual`, la transacción se cancela y se emite un error crítico en pantalla previniendo inventarios negativos o irreales.
* **Auditoría inmutable:** Todos los movimientos estampan automáticamente la fecha real del sistema y el autor (`Session.UsuarioActual`), blindando los datos contra modificaciones arbitrarias de los operarios.

---

#### 2.2.1.5 Módulo de Reportes (Inventario y Exportación)

**Descripción general:**  
Gestionado desde `InventarioView.xaml`, constituye la capa final de inteligencia de negocios (BI) de Laying Hens. Aísla la visualización de datos de las dependencias ofimáticas. Utiliza objetos de transferencia (DTOs) y delega la renderización asíncrona a motores nativos especializados: **QuestPDF** y **ClosedXML**.

**Funciones clave y flujo operativo:**
* **Filtros Dinámicos de Extracción:** El usuario escoge parámetros (`DateRangePicker`, ComboBox de lotes). El backend C# ensambla consultas parametrizadas (ej. `SELECT ... BETWEEN @inicio AND @fin`) para recuperar métricas de Producción, Alimentos o Bajas.
* **Renderizado Vectorial PDF (`QuestPDF`):** Genera el documento en hilos paralelos. Dibuja dinámicamente logotipos, encabezados, paginación e inyecta DTOs en tablas altamente formateadas, asegurando impresión idéntica en cualquier PC sin depender de Adobe Reader.
* **Procesamiento Binario Excel (`ClosedXML`):** Crea un archivo `.xlsx` en la memoria RAM, aplica negritas en encabezados, auto-ajusta el ancho de las celdas y escribe el archivo binario directo al disco, ideal para análisis contable posterior.

**Validaciones técnicas y reglas operativas:**
* **Prevención de Bloqueos (Deadlocks):** Dado que generar reportes toma ciclos intensivos de CPU, el flujo se envuelve obligatoriamente en `Task.Run()` y `async/await`, evitando que la ventana "no responda" y permitiendo mostrar un spinner de carga fluido.
* **Resiliencia I/O:** Si el archivo destino está abierto por Microsoft Excel, la plataforma intercepta la `IOException` amigablemente, deteniendo el proceso sin causar el colapso (crash) del aplicativo principal.

---

#### 2.2.1.6 Módulo de Gestión de Usuarios y Autenticación

**Descripción general:**  
Conformado por `MainWindow.xaml` (Login), `UsuariosView.xaml` y `EditarUsuarioDialog.xaml`, este es el pilar de seguridad de la plataforma. Configura el esquema RBAC (Control de Acceso Basado en Roles) y protege el ingreso al sistema o a los módulos sensibles, limitando capacidades según el privilegio del usuario conectado.

**Funciones clave y flujo operativo:**
* **Visualización de Cuentas:** Desde la vista de gestión (`UsuariosView.xaml`), el Administrador tiene la capacidad exclusiva para consultar el catálogo de usuarios registrados en el sistema. (Nota: Tanto la creación de nuevos perfiles como la eliminación de cuentas se manejan directamente a nivel de base de datos en la iteración actual, estando la interfaz restringida a solo lectura para estos fines).
* **Autenticación criptográfica segura:** La contraseña capturada se somete a un algoritmo de hashing seguro antes de la inserción y validación en la tabla `usuarios` (SQLite). Jamás se manejan textos planos.
* **Control de Acceso (RBAC) dinámico:** Al validar credenciales, se instancia `Session.UsuarioActual`. El `AuthService` interviene inyectando el método `ConfigurarPermisosSegunRol()`, el cual altera propiedades `Visibility` de WPF, ocultando botones de edición o paneles enteros a los roles operativos.
* **Restablecimiento Jerárquico de Claves:** Por seguridad offline, no se emplea reseteo por email. Si un empleado olvida su clave, el Administrador abre el `EditarUsuarioDialog.xaml` (haciendo clic en el botón de edición de la tabla) y reasigna directamente una nueva contraseña temporal de forma instantánea.

**Desglose técnico de permisos:**
* **Administrador (Acceso Total):** Capacidad de ejecución CRUD irrestricta. Acceso exclusivo a la pestaña de Usuarios para la gestión del personal.
* **Aprendiz (Nivel Transaccional):** Rol operativo. Habilitado para ejecutar transacciones `INSERT` (consumos, muertes, producción) y `UPDATE` restringido al día en curso. El código bloquea cualquier invocación a comandos de eliminación (`DELETE`).
* **Visitante (Auditoría Pasiva):** Bloqueo total de sentencias DML (Data Manipulation Language). Toda la interfaz WPF se renderiza en modo solo lectura (`IsReadOnly = True`, `IsEnabled = False` para botones de guardar).

## 2.3 Características del usuario

### 2.3.1 Administrador
Usuario con privilegios globales en la aplicación. Puede realizar cualquier operación CRUD, registrar usuarios, cambiar contraseñas, eliminar registros, calibrar el sistema de visión artificial y exportar reportes.

### 2.3.2 Aprendiz
Usuario operativo encargado del trabajo diario en granja. Puede ingresar recolección diaria de huevos, registrar consumos de alimento, reportar muertes y tratamientos. No puede eliminar datos ni ingresar al módulo de gestión de usuarios.

### 2.3.3 Visitante
Perfil de solo lectura. Diseñado para auditores, supervisores o aprendices en observación. La interfaz deshabilita automáticamente todos los botones de creación, edición y eliminación.

---

# 3. Especificación de requisitos

## 3.1 Requisitos funcionales

| ID | FUNCIONALIDAD | TIPO |
| :--- | :--- | :--- |
| **RF01** | Autenticación e Inicio de Sesión de Usuarios | Esencial |
| **RF02** | Control de Acceso Basado en Roles (Administrador, Aprendiz, Visitante) | Esencial |
| **RF03** | Validación de Credenciales y Manejo de Errores en Login | Esencial |
| **RF04** | Gestión de Sesión Local (`Session.UsuarioActual`) | Esencial |
| **RF05** | Restricción de Funciones Administrativas y Botones de Acción | Esencial |
| **RF06** | Restablecimiento y Cambio Administrativo de Contraseñas | Esencial |
| **RF07** | Navegación con Sidebar Animado y Submenús Plegables | Ideal |
| **RF08** | Visualización de Indicadores KPI en Dashboard | Esencial |
| **RF09** | Gráficos Estadísticos de Producción (OxyPlot) por 7 Días y Categorías NTC 1240 | Esencial |
| **RF10** | Consulta Dinámica de Métricas desde SQLite | Esencial |
| **RF11** | Accesos Directos a Módulos Operativos | Ideal |
| **RF12** | Cierre de Sesión Seguro (Logout con Limpieza de Estado) | Esencial |
| **RF13** | Gestión de Galpones e Infraestructura Avícola | Esencial |
| **RF14** | Gestión de Lotes de Gallinas Ponedoras (Aves, Edad, Raza, Fechas) | Esencial |
| **RF15** | Vinculación y Asignación de Lotes a Galpones | Esencial |
| **RF16** | Consulta de Estado de Lotes Activos / Inactivos | Ideal |
| **RF17** | Parametrización del Catálogo de Razas Ponedoras | Esencial |
| **RF18** | Registro de Producción Diaria de Huevos por Lote | Esencial |
| **RF19** | Clasificación Manual por Categorías Commerciales NTC 1240 (Jumbo a C) | Esencial |
| **RF20** | Clasificación Automatizada mediante Visión Artificial y OCR Báscula | Esencial |
| **RF21** | Calibración Persistente de ROI y Zona Huevo en `roi_config.json` | Esencial |
| **RF22** | Consolidación e Inventario Acumulado de Huevos | Esencial |
| **RF23** | Historial y Búsqueda Filtrada de Producción Diaria | Ideal |
| **RF24** | Gestión del Catálogo de Alimentos Concentrados (Nombre, Precio/kg, Stock) | Esencial |
| **RF25** | Registro de Compras e Ingresos de Alimento | Esencial |
| **RF26** | Control de Unidades de Medida en Kilogramos (Kg) | Esencial |
| **RF27** | Suministro y Consumo de Alimento Asignado a Lote Productivo | Esencial |
| **RF28** | Validación de Stock Disponible para Evitar Consumos Negativos | Esencial |
| **RF29** | Evaluador de Stock de Alimentos y Alertas Visuales | Esencial |
| **RF30** | Historial Auditado de Consumos por Lote | Ideal |
| **RF31** | Registro Diario de Mortalidad por Lote y Causa Observada | Esencial |
| **RF32** | Recálculo Automático del Censo de Aves Vivas | Esencial |
| **RF33** | Registro y Seguimiento de Tratamientos Veterinarios | Esencial |
| **RF34** | Cálculo Automático de Tasa de Mortalidad Porcentual | Ideal |
| **RF35** | Selección y Filtrado Parametrizado de Reportes (Fechas / Lotes) | Esencial |
| **RF36** | Inspección y Vista Previa de Datos en Pantalla | Esencial |
| **RF37** | Exportación de Reportes a Formato PDF (QuestPDF) | Esencial |
| **RF38** | Exportación de Reportes a Formato Excel (ClosedXML) | Esencial |
| **RF39** | Administración CRUD de Cuentas de Usuario | Esencial |
| **RF40** | Ingreso Rápido en Modo Visitante (Solo Lectura) | Esencial |

### 3.1.1 Clasificación de requisitos funcionales

#### RF01 - Autenticación de Usuarios
* **Descripción:** Permite a los usuarios acceder al sistema ingresando usuario y clave. Se consulta la tabla `usuarios` en SQLite y se retorna el objeto `Usuario` asignándolo a `Session.UsuarioActual`.
* **Prioridad:** Alta.

#### RF02 - Control de Acceso Basado en Roles (RBAC)
* **Descripción:** El método `MenuPrincipalWindow.ConfigurarPermisosSegunRol()` evalúa si el usuario es `Aprendiz` o `Visitante` y oculta automáticamente el botón de usuarios y los botones de acción (`OcultarBotonesAccion()`).
* **Prioridad:** Alta.

#### RF04 - Gestión de Sesión Local
* **Descripción:** La clase estática `Session` mantiene en memoria la instancia del usuario autenticado durante todo el ciclo de vida de la aplicación.
* **Prioridad:** Alta.

#### RF20 - Clasificación Automatizada con Visión Artificial y OCR
* **Descripción:** La ventana `ClasificarIAWindow` realiza peticiones asíncronas al servidor Python (`http://127.0.0.1:5000/feed`) obteniendo el frame en Base64, el peso leído por OCR en la báscula, el volumen estimado en cm³ y la categoría NTC 1240 correspondiente.
* **Prioridad:** Alta.

#### RF21 - Calibración Persistente de ROI
* **Descripción:** Permite desplazar y escalar el encuadre de la báscula y la zona del huevo enviando solicitudes POST a Python (`/move_roi`, `/move_egg_zone`, `/update_config`), guardando las coordenadas en `roi_config.json`.
* **Prioridad:** Alta.

#### RF37 y RF38 - Exportación a PDF y Excel
* **Descripción:** El módulo de reportes compila datos en DTOs (`ReporteLoteDTO`, `ReporteProduccionDTO`, `ReporteConsumoAlimentoDTO`, `ReporteMortalidadDTO`) y genera documentos PDF utilizando QuestPDF y libros de Excel `.xlsx` con ClosedXML.
* **Prioridad:** Alta.

---

## 3.2 Requisitos Técnicos

| ID | REQUISITO TÉCNICO | TIPO |
| :--- | :--- | :--- |
| **RT01** | Entorno de Ejecución C# .NET 8.0 Windows (WPF) | Esencial |
| **RT02** | Base de Datos Relacional Local SQLite (`laying_hens.db`) | Esencial |
| **RT03** | Configuración de Modo WAL y Claves Foráneas en SQLite | Esencial |
| **RT04** | Microservicio de Visión Artificial en Python 3 (Flask HTTP Port 5000) | Esencial |
| **RT05** | Procesamiento de Video con OpenCV y OCR (Tesseract / EasyOCR) | Esencial |
| **RT06** | Generación Estructurada de Documentos PDF con QuestPDF | Esencial |
| **RT07** | Generación de Libros de Hoja de Cálculo Excel con ClosedXML | Esencial |
| **RT08** | Componente de Graficación Interactiva WPF con OxyPlot | Esencial |
| **RT09** | Ejecución en Arquitectura Multihilo Asíncrona (Task / async/await) | Esencial |
| **RT10** | Sembrado e Inicialización Automática de Base de Datos (`create_tables.sql`) | Esencial |

### 3.2.1 Clasificación de requisitos técnicos

#### RT02 & RT03 - Base de Datos SQLite
* **Descripción:** La conexión se administra mediante `DatabaseConnection.cs`. Al arrancar, configura `PRAGMA journal_mode = WAL;` y `PRAGMA foreign_keys = ON;`. Si la base de datos no existe, la crea en `%AppData%\layingHens\laying_hens.db` (en Producción) o en el directorio de la aplicación (en Debug) ejecutando `create_tables.sql`.

#### RT04 & RT05 - Microservicio Python de Visión Artificial
* **Descripción:** El script `weight_detector.py` se ejecuta de forma autónoma o es lanzado automáticamente desde WPF. Levanta un servidor Flask en `127.0.0.1:5000` con endpoints para streaming de video, comandos de calibración de ROI y lectura OCR de báscula digital.

#### RT06 & RT07 - Reportes (QuestPDF y ClosedXML)
* **Descripción:** Las dependencias NuGet `QuestPDF` (v2026.2.3) y `ClosedXML` (v0.105.0) permiten compilar informes vectoriales y tablas sin requerir Microsoft Office ni herramientas de terceros instaladas.

---

## 3.3 Requisitos no funcionales

### Usabilidad
* **RNF01 - Facilidad de Uso:** La interfaz WPF ofrece una curva de aprendizaje inferior a 2 horas para personal operativo de la granja avícola.
* **RNF02 - Velocidad de Operación:** Formulario optimizado con soporte para navegación por teclado (teclas Enter y Espacio) permitiendo completar registros diarios en menos de 1 minuto.

### Confiabilidad
* **RNF03 - Disponibilidad Offline:** Operación 100% local sin dependencia de conexión a Internet externa.
* **RNF04 - Tolerancia a Fallos e Integridad BD:** El motor SQLite en modo WAL previene la corrupción de datos ante apagaos repentinos de energía en la granja.

### Seguridad
* **RNF05 - Restricción de Privilegios:** Aislamiento total de funciones administrativas en la interfaz para roles Aprendiz y Visitante.

### Eficiencia
* **RNF06 - Tiempo de Respuesta de Interfaz:** Tiempo de renderizado de vistas e indicadores inferior a 200 milisegundos.
* **RNF07 - Tasa de Cuadros en Visión Artificial:** Procesamiento de video en vivo a un mínimo de 25 a 30 FPS en la estación de pesaje.

### Portabilidad
* **RNF08 - Compatibilidad de Sistema Operativo:** Ejecución nativa en Microsoft Windows 10 y Windows 11 (64-bit).

### Mantenibilidad
* **RNF09 - Arquitectura Limpia Desacoplada:** Separación clara entre capas XAML (UI), Services (`UsuarioService`, `DashboardService`, `InventarioService`, `ProduccionService`, `LoteService`) y Modelos C#.

### Soportabilidad
* **RNF10 - Diagnóstico:** Generación de mensajes legibles en consola de depuración y ventanas emergentes informativas en caso de fallos de hardware de cámara o conexión de base de datos.

---

# 4. Aspectos legales (normas o leyes)

1. **NTC 1240 (ICONTEC - Huevos Frescos de Gallina para Consumo Humano):** Reglamentación colombiana que norma la clasificación comercial por gramaje (Jumbo, AAA, AA, A, B, C). El sistema implementa estrictamente estos rangos de peso en sus algoritmos.
2. **Ley 1581 de 2012 y Decreto 1377 de 2013 (Protección de Datos Personales - Habeas Data):** Garantía de reserva y custodia de la información de los usuarios registrados en el sistema.
3. **Ley 603 de 2000 y Ley 23 de 1982 (Derechos de Autor y Software):** Desarrollo en el marco de la formación SENA, utilizando librerías open-source con licencias permisivas (MIT, BSD, Apache 2.0).

---

# 5. Restricciones del software

1. **Entorno de Sistema Operativo:** Exclusivo para Microsoft Windows debido al uso de WPF (.NET 8.0-windows).
2. **Requerimiento de Hardware de Cámara:** El módulo de clasificación automatizada requiere una cámara USB o webcam funcional conectada al equipo.
3. **Entorno Python Local:** Requiere intérprete Python 3.x instalado en el sistema con librerías `opencv-python`, `flask` y `numpy` para la visión artificial.
4. **Base de Datos Monousuario / Red LAN:** Diseñado para ejecución en estación de trabajo local o compartida mediante archivo relacional SQLite.

---

# 6. Anexos

* **Anexo A: Esquema Físico de Base de Datos SQLite (`create_tables.sql`)**  
  Tablas: `usuarios`, `lotes`, `produccion`, `muertes`, `alimentos`, `consumos`, `tratamientos`, acompañadas de triggers automáticos para sumatorias.
* **Anexo B: Configuración del Sistema de Visión Artificial (`roi_config.json`)**  
  Archivo JSON de calibración dinámica con parámetros `roi_x`, `roi_y`, `roi_w`, `roi_h`, `egg_zone_x`, `egg_zone_y`, `egg_zone_w`, `egg_zone_h` y `px_per_mm`.
* **Anexo C: Suite de Pruebas y Reportes**  
  Módulos de validación de reportes PDF (QuestPDF) y hojas de cálculo (ClosedXML).
