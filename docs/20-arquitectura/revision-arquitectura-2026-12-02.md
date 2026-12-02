---
titulo: Revisión de arquitectura 2026-12-02
sistema: transversal
estado: borrador
fecha: 2026-12-02
relacionados:
  - docs/20-arquitectura/requisitos-tecnicos.md
  - docs/20-arquitectura/vision-general.md
  - docs/20-arquitectura/capas.md
  - docs/20-arquitectura/determinismo.md
  - docs/20-arquitectura/rendimiento.md
  - docs/20-arquitectura/agua-nucleo.md
  - docs/40-decisiones/adr-0001-metodo-del-agua.md
  - docs/40-decisiones/adr-0002-bucle-fases-orden-y-hash.md
  - docs/40-decisiones/adr-0003-comandos.md
  - docs/40-decisiones/adr-0004-numeros-exactos.md
  - docs/40-decisiones/adr-0005-azar-determinista.md
  - docs/40-decisiones/adr-0006-entidades.md
  - docs/40-decisiones/adr-0007-datos-y-convenciones.md
  - docs/40-decisiones/adr-0008-rejilla-del-terreno.md
  - docs/40-decisiones/adr-0009-generacion-del-mapa.md
  - docs/40-decisiones/adr-0010-publicacion-a-la-vista.md
  - docs/40-decisiones/adr-0011-presentacion-sin-godot.md
  - docs/40-decisiones/adr-0012-guardado-y-carga.md
  - docs/40-decisiones/adr-0013-humedad-y-acuifero.md
---

# Revisión de arquitectura

Fecha: 2026-12-02 · Modo: `full` · Especificaciones: 33 `especificacion.md` (36 documentos aprobados con el panel, las pantallas y la extensión) · ADRs: 13 (todos `aprobado`) · TR vigentes: 281 (283 filas, 2 sustituidas).

Sesión delegada de la principal, sin ventana y distinta de las que escribieron los ADR. No hay informe anterior ni manifiesto de control. Esta sesión solo escribe este archivo: lo demás son propuestas.

**Límites de lo revisado (dicho antes que el veredicto):**
- De cada ADR se leyeron la cabecera, «Requisitos que cubre», «Compatibilidad», «Dependencias», «Rendimiento», «Determinismo y mods» y, de la «Decisión», entera en 0001, 0002, 0011 y 0013 y por secciones en el resto (0010 D1–D11, 0012 D1–D4 y D9–D14). De 0003, 0005, 0006, 0007, 0008 y 0009 la «Decisión» se leyó solo por búsquedas dirigidas.
- De las especificaciones solo se leyeron las secciones de los puntos señalados (hidrología, caminos, tiempo). **El barrido de requisitos nuevos en las 36 especificaciones no se hizo: NOT ASSESSED** en esa parte de la fase 2.
- `mapa-de-sistemas.md` no se leyó; la cobertura de capas se contrastó con la lista de especificaciones.
- No se generó `trazabilidad.md` (no estaba autorizado): la matriz va aquí, compacta.

## Trazabilidad: ✅ 171 · 🟡 0 · ⚠️ 27 · ❌ 83 · ❓ 0

Regla aplicada: ✅ = el TR-ID aparece en «Requisitos que cubre» de un ADR aprobado y el registro lo da por `resuelto`; ⚠️ = cobertura declarada parcial, o el TR solo aparece en el texto de «Decisión»; ❌ = ningún ADR lo cita.

Diferencias con la cuenta del registro (171 / 24 / 86):
- **TR-ctrans-003** figura `parcial`, pero ningún ADR lo cita: la escala la fijó una decisión del usuario (C4), no un ADR. Aquí cuenta como ❌.
- **TR-trazado-004, TR-cam-007** (ADR-0008, D1 y D7) y **TR-capas-004, TR-panel-003** (ADR-0010 D3) figuran `activo` y solo aparecen en el texto de «Decisión». Aquí cuentan como ⚠️.
- El reparto de los 86 sin ADR es **50 `activo` y 36 `[PREGUNTA]`**, no 49 y 37 como dice `vision-general.md`.
- Ningún TR `resuelto` carece de cita en un ADR aprobado, y ningún ADR cita un TR que no exista.

### Cubiertos (✅ 171), por ADR
| ADR | TR |
|---|---|
| 0001 | agua-001, 002, 003, 004, 007, 010, 011, 012, 013, 014 |
| 0001 con otro | determinismo-001 (+0005); terra-005 (+0008); mapa-001 (+0008, 0009); agua-005 (+0010); agua-008 (+0012); agua-009 (+0013) |
| 0002 | tiempo-001, 004, 006, 008, 010, 011, 012, 013, 015; suelo-003; veg-003, 005; zonas-007; nec-001; trab-003; ciclo-005; determinismo-006; clima-004; ocio-004; ltrans-006; camara-005; obras-005 |
| 0002 con otro | ltrans-003, recur-003 (+0003); determinismo-005 (+0004, 0006); tiempo-016 (+0010); tiempo-005, agua-021 (+0013) |
| 0003 | tiempo-003; terra-004; trazado-002, 005, 006, 011; suelo-006; veg-008; obras-004; ciclo-007; edif-003; ctrans-004; cult-002; proc-002; recur-001, 005; panel-004; nec-005 |
| 0003 con otro | min-001, ohid-002 (+0008); tiempo-014, guardado-002 (+0012) |
| 0004 | tiempo-002, 009; suelo-005; alm-002; obras-001; nec-002; trab-002; ciclo-002; cam-010; determinismo-003; clima-002; atrib-001; ocio-006; cult-004; proc-003, 004; recur-002 |
| 0004 con otro | terra-003, edif-001 (+0008); mapa-009 (+0009); determinismo-004 (+0013) |
| 0005 | veg-004; ciclo-001; determinismo-002; clima-001; atrib-002; partida-003 |
| 0006 | colonos-001; alm-001; ciclo-003; atrib-003; proc-001; cult-001 (+0008); rec-001 (+0012) |
| 0007 | datos-001 a 007; camara-003; alm-004; nec-004; edif-002; rec-005; min-005; atrib-004; recur-004; luz-007; zonas-008 |
| 0008 | terra-002, 006, 008, 010; suelo-001; min-006; mapa-011; ohid-001; mapa-005, terra-009 (+0009, 0012) |
| 0009 | mapa-002, 003, 004, 007, 008, 010 |
| 0010 | agua-006; render-002; camara-004; ctrans-005; capas-001, 005; panel-001; partida-001, 004; zonas-010; panel-002, 005 (+0011) |
| 0011 | trazado-008; camara-001, 002, 007; capas-003; luz-006; opciones-001 |
| 0012 | guardado-001, 003, 004, 005; veg-006; alm-006; zonas-003, 006; ciclo-006; edif-007; cam-011; ocio-005; ltrans-004; riego-002; cult-005; obras-006; nec-006; trab-007 |
| 0013 | agua-017 |

### Parciales (⚠️ 27)
| TR | ADR que cubre una parte | Qué falta | Dónde se cierra |
|---|---|---|---|
| mapa-006 | 0007 | Operaciones de mod del valle | ADR-0021 |
| terra-001 | 0010 | Coste de malla y colisión | ADR-0017 |
| terra-011 | 0008 | Plano incremental fuera del hilo principal | **Sin ADR asignado con sentido** (ver «Cambios propuestos») |
| mods-002, 005, 006 | 0003, 0005 | Superficie de ModApi, límites, gancho | ADR-0021 |
| suelo-002 | 0002, 0013 | Integración de F3 y F5 de suelo, sin fijar ni medir | Historia de suelo (criterio de ADR-0002 D5) |
| suelo-004 | 0007 | Archivo donde viven las propiedades por sustrato | Historia de datos de suelo |
| suelo-007 | 0013 | Coste del paso diario de suelo, sin medir | Historia de suelo (medición) |
| veg-001; zonas-001, 004; edif-004 | 0006, 0008, 0002 | Índice espacial, consulta por zona, Bosque de difuntos, coste de Anegado | ADR-0015 |
| veg-002; cam-009 | 0008 | Algoritmo de copas; decaimiento y piedras de borde | Historias de vegetación y caminos |
| agua-015, 018 | 0008, 0013 | Búfer de canales en la GPU; comando de pozos | ADR-0020 |
| trab-004; cult-003; proc-005 | 0006, 0007 | Lo que añade un mod de código | ADR-0021 |
| clima-005 | 0012 | Si la foto del microclima se guarda | ADR-0023 |
| avisos-004, 006 | 0012, 0002 | Formato y tope del registro; resto del orden | ADR-0022 |
| trazado-004; cam-007 | 0008 (solo en «Decisión») | Posiciones en doble precisión; conectividad por sectores | ADR-0016; ADR-0014 |
| capas-004; panel-003 | 0010 (solo en «Decisión») | Esquemas ampliables por mods | ADR-0021 |

### Huecos (❌ 83), por ADR pendiente
| ADR sugerido | Capa | TR (`P` = `[PREGUNTA]`) | Spike | ¿Bloquea el MVP? |
|---|---|---|---|---|
| **ADR-0014** `/architecture-decision rutas, conectividad y desplazamiento` | Núcleo | cam-001, 002, 003, 005; ctrans-001, 002 (P), 003; ocio-002 (P), 003; nec-003 (P) — 10, más cam-007 parcial | SP-6, sin hacer | **Sí.** Todo lo que mueve un colono (caminos, transporte, trabajo, necesidades, logística, ocio) |
| **ADR-0015** `/architecture-decision índices espaciales, reservas y asignación` | Núcleo | alm-003; ltrans-001, 002 (P); rec-002, 003, 004 (P), 007; min-002, 003, 004 (P); proc-006; cam-006 (P); trab-001 (P), 005 (P), 006; obras-002 (P); ciclo-004 (P), 008; zonas-002, 005 (P); riego-001; ocio-001, 008 — 23 | Con SP-6 | **Sí.** Trabajo, logística, recolección, minería, zonas, publicación de puestos de obra |
| **ADR-0016** `/architecture-decision geometría compartida` | Núcleo y Presentación | trazado-001, 003, 009, 010, 012; cam-008 — 6, más trazado-004 parcial | Prototipo `geometria-uniones` | **Sí.** Todo lo que el jugador traza (caminos, edificios, zonas, acequias) |
| **ADR-0022** `/architecture-decision avisos` | Núcleo (emisión) y Presentación | avisos-001 (P), 002, 003 — 3 | Ninguno | **Sí, pronto.** Lo necesita la primera historia de cualquier sistema que emita un aviso y la fase 6 de ADR-0002 |
| **ADR-0023** `/architecture-decision microclima` | Núcleo | clima-003, 007 — 2 | Ninguno | **Sí** para clima; `clima-007` (hietograma) lo necesitan las historias de tormenta del agua |
| **ADR-0020** `/architecture-decision canales de cara y obras hidráulicas` | Núcleo y Funcionalidad | agua-016 (P), 019 (P), 020 (P); riego-003 — 4 | Prototipo S-7 | Sí para obras hidráulicas y riego. **agua-020** toca el contrato del núcleo del agua (resumen por trozo): conviene cerrarlo antes de la historia de extracciones |
| ADR-0017 `/architecture-decision render del terreno` | Presentación | render-001 (P), 003 (P); cam-004 (P); min-007 (P); trazado-007; camara-006 — 6 | SP-8, sin hacer | No bloquea Base ni simulación. Sí la primera pantalla con terreno |
| ADR-0018 `/architecture-decision render de instancias` | Presentación | veg-007 (P); rec-006 (P); alm-005 (P); recur-007 (P); edif-006 (P); zonas-009; avisos-008; capas-002 — 8 | SP-8 | No bloquea Base ni simulación |
| ADR-0019 `/architecture-decision luz, sombras y entorno` | Presentación | luz-001, 002, 003 (P), 004, 005 (P); clima-006 — 6 | SP-8 | No. luz-001 y 002 son lógica de `Presentation` y pueden cerrarse en su historia |
| ADR-0021 `/architecture-decision ModApi y mods` | Base (frontera) | mods-001, 003, 004, 007, 008 (P); obras-003 (P); edif-008 (P); avisos-005; ocio-007 (P); opciones-002 — 10 | SP-10, sin hacer | No (vertical slice), si se confirma la decisión pendiente 13 de `vision-general.md` |
| Historia, sin ADR | Varias | avisos-007; partida-002; recur-006; edif-005 (P, aplazada); ltrans-005 — 5 | — | No |

**La Base no tiene ningún hueco**: bucle, comandos, azar, números, contenido, publicación, guardado y hash, estado de la partida y recursos están decididos por ADR aprobados. `partida-002` y `recur-006` son de historia.

## Conflictos entre ADRs

### Conflicto 1: ADR-0004 frente a ADR-0001 (con ADR-0012) y ADR-0010 — `float` en `Simulation`
- **Tipo:** contratos distintos para el mismo ensamblado; lo hace cumplir un test.
- **Qué dice ADR-0004:** «`float` queda prohibido en `Simulation` y `ModApi`»; el test de arquitectura falla con campos, parámetros o locales `float`, con `MathF` y con `Math.Cbrt`. «No hay exenciones» (D5, D6, pautas, criterio 9).
- **Qué dicen los otros:**
  - ADR-0001 D13 pone en `src/Simulation` el `WaterState` y la gemela; `agua-nucleo.md` §2 define `flow` como `float32` (estado del método, dos copias); ADR-0001 D16 y ADR-0012 D4 lo guardan y lo meten en el hash, y ADR-0012 dice que el estado son «enteros y bits de `double` y `float32`».
  - ADR-0010 D7 define `PathVertex` con «x, z en metros como `float`», y D3 pone los tipos del contrato en `TheGrass.Simulation.Publication`.
- **Qué se rompe:** el test de arquitectura de la primera historia de números falla en cuanto entren la publicación de colonos (Base) o el estado del agua (Núcleo), o alguien lo relaja sin decisión. ADR-0013 ya anota que la gemela prototipada usa `float` y `MathF.Cbrt` y que hay que reescribirla con `double` y `DetMath`, pero nadie dice en qué tipo queda el caudal guardado.
- **Opciones:**
  - (a) **Recomendada.** `PathVertex` pasa a enteros de milímetro (o `double`): `Presentation` convierte a `float` al dibujar; sin exención. El caudal por cara se guarda como `float32` **solo como almacén** en los tipos de estado de `TheGrass.Simulation.Water`, con una exención nominal y cerrada en el test (lista de tipos por nombre); la gemela calcula en `double` con `DetMath` y redondea al guardar.
  - (b) Caudal como bits en `uint` (sin exención formal; la conversión sigue siendo de `float`).
  - (c) Caudal en coma fija: cambia el núcleo de GPU, que ADR-0001 D11 descartó.
- **Quién:** decisión del usuario; después, nota posterior en ADR-0004 y ADR-0010 (admin) y `agua-nucleo.md` (principal).

### Conflicto 2: alcance del hash entre equipos, dicho de cuatro maneras
- **Tipo:** supuestos de determinismo que no coinciden palabra por palabra.
- ADR-0001 D11: mismo hash en la misma máquina y con el mismo solver; **entre máquinas y entre GPU y gemela, tolerancia**.
- ADR-0004, «Determinismo y mods»: el solver mantiene su alcance, «**gemela en CPU exacta**, GPU con tolerancia». ADR-0001 no dice que la gemela sea exacta entre equipos, y ADR-0002 P11 lo deja sin medir.
- ADR-0002 D11: «igual entre equipos para todo salvo el agua».
- ADR-0013 D1: «el hash de la partida sigue valiendo para misma máquina y mismo solver», porque todo lee la lámina.
- **Qué se rompe:** nada en el código; sí en los criterios de prueba. «Todo salvo el agua» invita a esperar que el hash por sistema de suelo, vegetación o caminos coincida entre equipos en el juego, y no puede: leen el agua. Con la GPU, la igualdad entre equipos no existe para casi ningún sistema.
- **Redacción única recomendada:** (1) con `CpuWaterSolver` (SimCli, soak, CI): objetivo de hash igual en todos los equipos para toda la partida, **pendiente de P11**; (2) con el solver de GPU: misma máquina y mismo solver, para toda la partida; (3) el hash por sistema solo aísla a los sistemas que no leen el agua; (4) cargar un guardado es exacto en cualquier equipo (ADR-0012). Se aplica en TR-determinismo-006 y `determinismo.md` §6 (principal) y, si el usuario quiere, con nota posterior en ADR-0004 (admin).

### Conflicto 3 (menor): presupuesto del cierre del día sin dueño de la suma
- ADR-0002 P9: cierre ≤ 50 ms con 10⁵ plantas. ADR-0010: «≤ 10 ms adicionales» en la fase 7 del cierre. ADR-0013: aviso de la foto de H 0,9–3,2 ms y «reparto de los 50 ms entre sistemas» abierto; el paso diario de suelo, sin medir.
- **Qué se rompe:** nada todavía; al medir, nadie sabrá si 58 ms cumple.
- **Recomendada:** 50 ms para las fases 3 y 5 (simulación) y 10 ms aparte para la fase 7 (publicación): 60 ms en total, anotado en `rendimiento.md`. Decisión del usuario, sin tocar ningún ADR.

### Sin conflicto (comprobado)
- **Fases del agua** (ADR-0001 frente a ADR-0002 D3): resuelto por la nota C1.
- **R = 3 frente a R = 8:** notas posteriores en ADR-0001 y ADR-0002; ADR-0012 y ADR-0013 ya usan 8 y el guardado manda (P14). `agua-nucleo.md` está al día.
- **«Publicación doble»** (ADR-0002 D7) frente al conjunto de 8 búferes (ADR-0010 D2): ADR-0010 lo concreta sin cambiar el contrato. Queda una nota de memoria para ADR-0002 («dos publicaciones» ya no es la cuenta).
- **Humedad repartida en el día** (ADR-0013 D2) frente a «no repartir un paso diario» (ADR-0002): va dentro de la petición del agua de 2b; no es una cadencia nueva.
- **Unidad del agua del suelo** (ADR-0013 D3) frente a ADR-0004 D1: nota posterior ya aplicada en ADR-0004. **Tabla de capas** de ADR-0008: nota ya aplicada.
- **Clave de orden de comandos:** ADR-0002 D10, ADR-0003 D4 y `capas.md` dicen lo mismo (paso, etapa, instante, origen, emisor, secuencia).
- **Dueños del estado:** no hay dos ADR que reclamen el mismo. El terreno es de la rejilla (ADR-0008), las cantidades de recursos (ADR-0003 D6), el agua de la simulación con copia de trabajo en el solver (ADR-0001 D13).
- **Hashes distintos por uso:** xxHash64 para estado y bloques (ADR-0005, 0002, 0012), SHA-256 para `data/` (ADR-0007). No chocan.

## Orden de dependencias
Aristas («A depende de B»), de las tablas «Dependencias entre ADRs»:
- 0001 → ninguno
- 0004 → 0001
- 0005 → 0004 (solo la parte real)
- 0007 → 0004
- 0003 → 0004, 0007 (coordina con 0002)
- 0002 → 0001, 0003, 0004, 0005, 0007
- 0006 → 0002, 0004, 0005, 0007
- 0008 → 0001 a 0007
- 0010 → 0001, 0002, 0003, 0004, 0006, 0008
- 0011 → 0002, 0003, 0004, 0007 (0010 a la vez)
- 0009 → 0001, 0002, 0004, 0005, 0006, 0007, 0008, 0010
- 0013 → 0001, 0002, 0004, 0008, 0010 (lee de 0006)
- 0012 → 0001 a 0011 y 0013

- **Dependencias desconocidas:** ninguna; los trece tienen tabla y ninguno dice DESCONOCIDO.
- **Ciclos:** ninguno. 0002 y 0003 se coordinan (0003 usa el escritor canónico de 0002 para sus códecs) pero solo 0002 declara la dependencia; 0010 y 0011 se aprobaron a la vez sin dependencia dura.
- **Dependencias no aprobadas:** ninguna. Las referencias a ADR-0014 a 0023 están todas en «Permite», no en «Depende de».
- **Orden de implementación recomendado:** 0004 → 0005 y 0007 → 0003 → 0002 (reloj, orden topológico, ejecutor, hash) → 0010 (contrato de publicación) y 0012 D1 (exportar e importar desde la primera historia) → 0006 → 0008 → 0009 → 0001 (gemela primero) → 0013 → 0011 con la primera historia de presentación → formato de archivo de 0012 en el vertical slice.

## Premisas
Ninguna violada.
- **Godot en `Simulation` o `ModApi`:** no. La única pieza con Godot fuera de `Game` es `TheGrass.WaterGpu` (ADR-0001 D13, decisión del usuario), sin reglas ni datos.
- **Valores de diseño fuera de `data/`:** no. Las constantes en código están declaradas como técnicas (lado de celda, tamaño de trozo, 8 búferes, tope de 16 vértices).
- **Escritura sin comandos:** no. ADR-0003 es la única vía; `ViewInterest` (ADR-0010 D8) va de la vista a la simulación sin ser comando, pero solo cambia qué se copia y un test lo comprueba.
- **Mods con acceso a lo interno:** no.
- **Agua solo cerca de la cámara:** no; todo el mapa (ADR-0001 D1, ADR-0013 D1).
- **Carpetas y dependencias nuevas** (`src/WaterGpu`, `src/Content`, `src/Presentation`, JsonSchema.Net): todas con decisión del usuario registrada.

## Motor y C#
| # | ADR | Hallazgo | Fuente |
|---|---|---|---|
| M1 | 0001, 0002 D7, 0010 | Los ADR dan por hecho que el `RenderingDevice` principal se usa desde el hilo principal. La documentación dice que, como la lógica del `RenderingServer` puede correr en otro hilo, acceder a sus interioridades (incluido `RenderingDevice`) desde el principal «dará errores», y que el camino seguro es `RenderingServer.CallOnRenderThread`. Lo medido en los spikes vale para el modelo de hilos por defecto. **Propuesta:** el adaptador `WaterGpu` declara como condición el modelo de hilos de render del proyecto y la comprueba al arrancar, o despacha con `CallOnRenderThread`. El valor por defecto de `rendering/driver/threads/thread_model` en 4.7.2: sin verificar | Context7 (`class_renderingserver`, `thread_safe_apis`) |
| M2 | 0001, 0010, 0013 | `BufferGetDataAsync`: la retrollamada llega «en cierto número de fotogramas»; **el hilo en que llega no está documentado** (riesgo ya anotado en ADR-0010). La documentación avisa de que los búferes grandes pueden costar mucho y remite a `rendering/rendering_device/staging_buffer/block_size_kb`: es un ajuste de proyecto que hay que fijar y medir con la lámina de 16 MB y la foto de H de 8 MB | Context7 (`class_renderingdevice`); hilo: sin verificar |
| M3 | 0001 D2 | Los sombreadores de cómputo solo existen con Forward+ o Mobile: confirmado. ADR-0001 dice «Vulkan»; `project.godot` no fija el driver. Qué driver usa 4.7.2 por defecto en Windows y si lo medido vale con otro: sin verificar. **Propuesta:** fijar el driver en el proyecto y anotarlo en la ficha del motor | Context7 (`compute_shaders`); driver: sin verificar |
| M4 | 0008, 0009 (para 0017) | Terrain3D es GDExtension: desde C# se usa con `Get` y `Call` por nombre, sin tipos. Cada llamada cruza `Variant`: hay que editar por regiones con imágenes y no celda a celda. `region_size` (64–2048), `vertex_spacing` (0,25–100), `set_height` y `update_maps`: confirmados, como dice ADR-0008. Compatibilidad con 4.7.2 mono: sin verificar | Context7 (`/tokisangames/terrain3d`) |
| M5 | 0008 (para 0017) | La colisión de Terrain3D tiene un modo `Dynamic` que solo mantiene formas alrededor de la cámara y es «muy rápido»; los 22 ms de `Collision.Update` del spike son previsiblemente del modo completo. Además el picking va contra la rejilla, no contra la física (TR-camara-001): puede que el MVP no necesite colisión del terreno. Para ADR-0017 | Context7; la medición del spike no dice el modo |
| M6 | 0010 D7 | `PathVertex` con `float` dentro de `Simulation`: ver conflicto 1 | ADR-0004 |
| M7 | 0007 | Versión, API y **licencia** de JsonSchema.Net siguen «sin verificar» en un ADR aprobado, y es la única dependencia externa. Hay que comprobar la licencia antes de la primera historia de datos | sin verificar |
| M8 | 0004, 0005, 0021 | ADR-0004 y 0005 dicen que `ModApi` «expone» `DetMath`, `Ratio` y el azar, pero `ModApi` solo puede referenciar la BCL y es `Simulation` quien referencia a `ModApi`. O los tipos públicos viven en `ModApi`, o `ModApi` define interfaces que `Simulation` implementa. Es de ADR-0021; si se elige mover tipos, cuesta menos decidirlo antes de escribir muchos sistemas | `capas.md`, ADR-0011 |
| M9 | 0011 | Su punto 2 de «qué probar» ya se cumple en el esqueleto: `Game` usa `Godot.NET.Sdk/4.7.2` con `net8.0`, igual que `Simulation` y `ModApi` | `src/**/*.csproj` |
| M10 | 0002, 0006, 0003 | Sin antipatrones de la lente: particiones definidas por datos, prohibidos `Parallel.For` con estado y `Dictionary` recorrido, IDs de texto a enteros al cargar, sin LINQ ni cierres declarados en el paso. El coste real con rutas y asignación sigue sin medir (SP-6) | ADR y SP-2/SP-3 |

Presupuestos: hay presupuesto aprobado para el agua por fotograma (4 y 10 ms), el paso de simulación (p99 ≤ 4 ms), el cierre (50 ms), la humedad (2,5 ms por subpaso), la memoria de capas (128 / 512 MB), la generación (60 s, 512 MB) y el guardado. **No hay presupuesto aprobado del fotograma completo ni de memoria total y de GPU** (TR-render-003, hardware objetivo R-04): los 10 ms del agua en tormenta dejan ~6 ms al render sin que nadie haya medido si bastan (SP-8).

## Avisos hacia las especificaciones
| Especificación | Supone | Realidad (ADR o motor) | Acción |
|---|---|---|---|
| `logistica/caminos`, cadencias (Barro) y párrafo C3 | El barro lee la humedad del suelo **del día anterior** por el paso diario diferido | ADR-0013 D2: la foto de H del día está disponible en el cierre de ese día; solo se difieren los estados de hidrología (tramos cortados, días sin lámina) | `/propagate-design-change`: el barro lee la H del mismo día; el reintento del rescate sigue con los estados del día anterior |
| `colonos/transporte` (TR-ctrans-003) y `colonos/ocio` (TR-ocio-002) | «Miles de colonos», «miles de paseantes» | Decisión del usuario: 500 vivos con margen ×2 | Corregir las dos filas del registro; comprobar si el texto de las especificaciones aún dice «miles» |
| `agua/hidrologia`, regla 12 | Saldo de agua retirada por sistema | `agua-nucleo` §8 aplica «el núcleo sirve lo que hay» con R pasos de retardo (TR-agua-020, sin contrastar) | Contrastar antes de la historia de extracciones; es de ADR-0020 |
| `agua/riego`, reglas 4 y 6 (P-8 de ADR-0013) | — | Riego decide con la vista de humedad | No comprobado en esta revisión |
| `partida/guardado` | No existe | ADR-0012 da el mecanismo; ranuras, autoguardado y mensajes están sin especificar | Escribir la especificación antes de la épica de guardado visible |

**Comprobado y correcto:**
- C3 está propagado a `logistica/caminos` (tabla de cadencias y párrafo «Paso diario diferido (C3, admin 2026-11-30)»). `vision-general.md` aún dice «sin comprobar».
- El caudal de primavera está cerrado en hidrología: pregunta 17 (crecida anual aceptada, 1,83 m³/s, calado ~0,48 m) y `n_manning_asentamiento` = 0,035 (pregunta 18). ADR-0009 sigue diciéndolo abierto en cinco sitios.
- `subpasos_por_dia_natural` y `R_h` están en `partida/tiempo` (P-9 de ADR-0013).

## Cobertura de los documentos de arquitectura
- **Capas:** los 33 subsistemas con especificación tienen capa en `capas.md`. No contrastado con `mapa-de-sistemas.md`.
- **Flujo de datos:** cubre comandos, fases, publicación, guardado, arranque e hilos, y está al día con los 13 ADR.
- **Fronteras:** `capas.md` ya recoge que SimCli referencia `Presentation` solo para normalizar la semilla (ADR-0009 D7); **ADR-0011 no lo recoge** en su lista de referencias.
- **Arquitectura huérfana:** el guardado (ADR-0012) no tiene especificación de lo que ve el jugador; está declarado.
- **Desfases en borradores (los corrige la principal):**
  - `vision-general.md`: «49 `activo` y 37 `[PREGUNTA]`» (son 50 y 36); «sin comprobar» en C3 y en la pregunta abierta 2; C6 dice «salvo el solver del agua» (ver conflicto 2).
  - `requisitos-tecnicos.md`: el párrafo «Estado de la lista» sigue diciendo que las especificaciones núcleo no están aprobadas.
  - `agua-nucleo.md` §2: `flow` en `float32` «a contrastar» (conflicto 1).

## Cambios propuestos en el registro TR
El registro está en borrador: los aplica la principal.
| TR | Cambio |
|---|---|
| determinismo-006 | Redacción del conflicto 2: hash igual entre equipos con `CpuWaterSolver` (objetivo, pendiente de P11); con la GPU, misma máquina y mismo solver para toda la partida |
| ctrans-003 | Quitar «miles de colonos»: 500 vivos con margen ×2 (decisión C4). Estado `activo`: ningún ADR lo cubre; la escala es una decisión del usuario, no un ADR |
| ocio-002 | Quitar «miles de paseantes»: misma escala |
| terra-011 | El resto (plano incremental fuera del hilo principal) pasa de ADR-0017 a **ADR-0016**, junto a trazado-010 (misma consulta de vista previa y mismo hilo) |
| suelo-002, suelo-004, suelo-007 | Anotar que el resto se cierra en la historia de suelo, sin ADR nuevo: integración con el criterio de ADR-0002 D5, archivo de datos con el mecanismo de ADR-0007, coste medido |
| trazado-004, cam-007, capas-004, panel-003 | Pasan a `parcial` (un ADR aprobado decide una parte en su «Decisión») o se añaden a «Requisitos que cubre» del ADR con nota posterior |
| agua-020 | Marcar que bloquea la historia de extracciones del agua y que va a ADR-0020 |
| Cabecera y cuenta | 50 `activo` y 36 `[PREGUNTA]`; actualizar «Estado de la lista» |

Requisitos nuevos detectados (para dar de alta si la principal está de acuerdo):
- **Adaptador de GPU:** modelo de hilos de render, driver y tamaño del búfer de transferencia fijados en el proyecto y comprobados al arrancar (M1 a M3). Sistema `agua`.
- **Tipo del caudal por cara** en el estado y el guardado (conflicto 1). Sistema `agua`.

Requisitos muertos: ninguno detectado. El barrido completo de requisitos nuevos en las especificaciones no se hizo (ver límites).

## Texto residual en ADR aprobados
Ninguno cambia una decisión; todos se arreglan en admin, mejor con una nota posterior que editando el cuerpo.
| ADR | Dónde | Qué dice | Debe decir |
|---|---|---|---|
| 0002 | Cabecera; «Decisión del usuario», última línea | `fecha: 2026-11-30`; «Aprobación: pendiente de la principal» | 2026-12-01; aprobado el 2026-12-01 |
| 0003 | Cabecera; Resumen; «Decisión del usuario», última línea | `fecha: 2026-11-30`; «aprobación pendiente de la principal» (dos veces) | 2026-12-01; aprobado |
| 0013 | Resumen; «Fecha de la decisión» | «Aprobación: pendiente de la principal» (dos veces); «Decisión del usuario» ya dice aprobado | Aprobado el 2026-12-01 |
| 0008 | «Fecha de la decisión»; Resumen | «Pendiente (borrador del 2026-12-01)»; «Se propone» | 2026-12-01 |
| 0009 | «Fecha de la decisión»; «Decisión del usuario», última línea | «Pendiente de aprobación (borrador…)»; «Aprobación del ADR: pendiente» | Aprobado el 2026-12-01 |
| 0009 | Riesgos; Propagaciones; «Decisión del usuario» (encabezado y punto 8); Preguntas abiertas | Caudal de primavera y Manning como `[PREGUNTA]` para hidrología | Cerrado el 2026-12-01: hidrología, preguntas 17 y 18 |
| 0010 | «Fecha de la decisión»; «Última verificación»; Contexto | «Pendiente (borrador…)»; «ADR-0008 (borrador)» (dos veces) | 2026-12-01; ADR-0008 aprobado |
| 0011 | «Fecha de la decisión»; fila de TR-luz-006 | «este borrador… no está aprobado»; «se propone corregirlo» | Aprobado; el registro ya está corregido |
| 0011 | «Referencias» | Falta SimCli → `Presentation` | Nota posterior: SimCli referencia `Presentation` solo para la normalización de la semilla (ADR-0009 D7) |
| 0007 | «Fecha de la decisión» | «el resto de la redacción está pendiente de su revisión» | Aprobado; licencia de JsonSchema.Net por verificar (M7) |
| 0005 | «Depende de» | «ADR-0004 (aún no existe)» | ADR-0004 aprobado |
| 0004 | «Última verificación»; «Determinismo y mods» | «ADR-0005 (borrador…)»; «gemela en CPU exacta» | ADR-0005 aprobado; redacción del conflicto 2 |
| 0001 | «Compatibilidad», Verificación | «Sin verificar con Context7 en esta sesión» | Verificadas el 2026-12-02 las del adaptador, con las salvedades M1 a M3 |
| 0002 | «Rendimiento», Memoria | «dos publicaciones de entidades» | La cuenta es la de ADR-0010 |

Las cabeceras de 0002 y 0003 necesitan que el hook admita el cambio de `fecha` en un documento aprobado, o dejar la fecha real en una nota posterior.

## Verdict: FAIL

**Por la regla de la skill** («huecos en la Base o el Núcleo»): 83 TR sin ADR, y los de rutas (ADR-0014), índices y asignación (ADR-0015), geometría compartida (ADR-0016), avisos (ADR-0022), microclima (ADR-0023) y canales (ADR-0020) son del Núcleo.

**Lo que el FAIL no dice:** los 13 ADR aprobados no tienen defectos que bloqueen.
- La Base está cubierta al completo, sin huecos.
- No hay ciclos, ni dependencias desconocidas o sin aprobar, ni premisas violadas.
- Hay un conflicto real pero pequeño (el `float`, conflicto 1) y dos de redacción y presupuesto (2 y 3).
- El FAIL es de **cobertura del MVP**: faltan los ADR que el plan ya preveía «antes de construir el sistema correspondiente», y dos de sus spikes (SP-6 y SP-8) están sin hacer.

Leído por tramos: **Base, CONCERNS** (conflicto 1 y lo no verificado del motor); **Núcleo de mundo ya decidido** (rejilla, generación, agua, humedad), **CONCERNS**; **Núcleo de colonia, Funcionalidad y Presentación, FAIL** hasta sus ADR.

## Bloqueos y ADRs que faltan, de la Base hacia arriba
1. **Conflicto 1** (`float` en `Simulation`): decisión del usuario antes del manifiesto de control, porque el manifiesto copiaría la prohibición de ADR-0004 tal cual.
2. **SP-6 y ADR-0014** (rutas): es el hueco de Núcleo que más épicas arrastra.
3. **ADR-0015** (índices, reservas, asignación): 23 TR; con las cifras de SP-6.
4. **ADR-0016** (geometría compartida): tiene prototipo; no espera a ningún spike.
5. **ADR-0022** (avisos) y **ADR-0023** (microclima): sin spike, de alcance pequeño; se pueden escribir ya.
6. **ADR-0020** (canales): al menos TR-agua-020 antes de la historia de extracciones.
7. **SP-8 y ADR-0017 a 0019** (render): antes de la primera épica de Presentación con terreno.
8. **ADR-0021** (mods): vertical slice, si se confirma la decisión pendiente 13.

## Siguiente paso
- **`/create-control-manifest`: sí, tras decidir el conflicto 1** (y, mejor, con la redacción del conflicto 2). Los 13 ADR son coherentes y bastan para un manifiesto de la Base y del Núcleo de mundo; se regenera con cada ADR nuevo.
- **`/create-epics` de la Base:** posible con ese manifiesto.
- **`/gate-check` de arquitectura a producción: todavía no.** Faltan los ADR de Núcleo (0014, 0015, 0016, 0022, 0023 y 0020 en parte), el manifiesto y `tools/SimCli` (el esqueleto tiene `src/Game`, `src/ModApi`, `src/Simulation` y `tests/Simulation.Tests`). Si el usuario quiere una puerta parcial solo para la Base, es defendible y debe decirse así.
- Repetir `/architecture-review` después de cada ADR nuevo; con uno o dos ADR nuevos basta el modo `cobertura`.

## Decisiones del usuario (2026-12-02)
1. **Conflicto 1 (`float`): excepción acotada.** `PathVertex` pasa a enteros de milímetro. El caudal por cara queda en `float32` solo como almacén del estado del agua, con exención nominal y cerrada en el test de arquitectura. Se escriben notas posteriores en ADR-0004 y ADR-0010.
2. **Conflicto 2 (hash): redacción por solver.** Con `CpuWaterSolver`, el objetivo es el mismo hash en todos los equipos, pendiente de P11. Con la GPU, el mismo hash solo en la misma máquina y con el mismo solver durante toda la partida. SimCli y los tests usan CPU. Se escriben notas posteriores en ADR-0001, 0002, 0004 y 0013.
3. **Cierre del día:** 50 ms de simulación más 10 ms de publicación, separados.
4. **Barro de caminos:** usa la H del mismo día (foto de ADR-0013). Va por `/propagate-design-change` a `logistica/caminos`.
5. **TR-terra-011:** su resto pasa a ADR-0016.
6. **Mods en el MVP (decisión pendiente 13):** solo el registro de contenido con parches y la frontera de ModApi, sin cargador.
7. **Puerta parcial:** se empiezan las épicas de la Base en cuanto el conflicto 1 esté aplicado y el manifiesto de control hecho. Los ADR de Núcleo siguen en paralelo: 0022, 0023 y 0016 sin spike; después SP-6, 0014 y 0015; también 0020 en parte.

## Huellas
`git hash-object`, primeros 10 caracteres, tomadas al escribir. `HEAD` = 7201292.

| Archivo | Huella |
|---|---|
| adr-0001 | 53683e8d6d |
| adr-0002 | a84f0cda24 |
| adr-0003 | cb268eff0d |
| adr-0004 | b033546e0e |
| adr-0005 | add16ff782 |
| adr-0006 | cd60363fe5 |
| adr-0007 | 0684b0d9e4 |
| adr-0008 | d9e1232d78 |
| adr-0009 | 060f017cd4 |
| adr-0010 | 3081f37b0a |
| adr-0011 | 0703421189 |
| adr-0012 | 1e93332fc5 |
| adr-0013 | d3a94ba796 |
| requisitos-tecnicos.md | bf57162489 |
| vision-general.md | 3233d1e96c |
| capas.md | fb08723ecb |
| determinismo.md | aa07d8c85a |
| datos.md | ef8da82c95 |
| mods.md | 23863c312f |
| rendimiento.md | 971675c4b5 |
| rejilla-del-terreno.md | a4701fa46d |
| agua-nucleo.md | 48102345bc |
| skill `SKILL.md` | 3d303add07 |
| skill `references/lente-motor.md` | 1b1e54288a |

Las especificaciones no llevan huella: se leyeron por secciones y no se revisaron enteras. Manifiesto de control: no existe.

## Preguntas abiertas
1. [PREGUNTA] Conflicto 1: tipo de `PathVertex` y del caudal por cara. Recomendada: (a).
2. [PREGUNTA] Conflicto 2: redacción única del alcance del hash. Recomendada: la de este informe.
3. [PREGUNTA] Conflicto 3: 50 ms de cierre más 10 ms de publicación. Recomendada: sí, separados.
4. [PREGUNTA] Barro de caminos con la H del mismo día. Recomendada: sí.
5. [PREGUNTA] TR-terra-011 a ADR-0016. Recomendada: sí.
6. [PREGUNTA] Decisión pendiente 13 de `vision-general.md` (mods en el MVP). Recomendada: la que ya figura allí.
7. [PREGUNTA] ¿Puerta parcial para empezar las épicas de la Base antes de los ADR de Núcleo? Recomendada: sí, con el manifiesto hecho y el conflicto 1 decidido.
