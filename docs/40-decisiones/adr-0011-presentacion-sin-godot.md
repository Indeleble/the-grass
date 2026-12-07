---
titulo: ADR-0011 — Presentación sin Godot
sistema: transversal
estado: aprobado
fecha: 2026-12-01
relacionados: [docs/20-arquitectura/requisitos-tecnicos.md, docs/20-arquitectura/vision-general.md, docs/20-arquitectura/capas.md, docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md, docs/10-sistemas/interfaz/herramientas-de-trazado/extension.md, docs/10-sistemas/interfaz/ciclo-de-luz/especificacion.md, docs/10-sistemas/interfaz/camara-y-controles/especificacion.md, docs/10-sistemas/interfaz/capas-de-informacion/especificacion.md, docs/40-decisiones/adr-0003-comandos.md]
sustituye:
---

# ADR-0011 — Presentación sin Godot

## Resumen
La lógica de presentación que no necesita el motor (herramientas de trazado, cámara y controles, ciclo de luz, formateo de capas y del panel, estado de opciones) vive en un ensamblado nuevo `TheGrass.Presentation`, C# puro, probado en `tests/Presentation.Tests`. `TheGrass.Game` queda como capa fina de Godot que dibuja lo que `Presentation` calcula y le pasa la entrada.

## Fecha de la decisión
2026-12-01 (la opción (a) de la decisión pendiente 5 de `vision-general.md` la aceptó el usuario el 2026-11-30; este borrador desarrolla su forma y no está aprobado).

## Última verificación
2026-12-01 (contra `capas.md`, `vision-general.md` y ADR-0003; sin API de Godot verificada porque `Presentation` no usa ninguna).

## Requisitos que cubre
| TR-ID o premisa | Requisito | Cómo lo cubre este ADR |
|---|---|---|
| TR-trazado-008 | Lógica de presentación probable sin Godot: estado de la herramienta de trazado, historial, imán, modelo de vista; cámara, selección y asignación de acciones | Ensamblado `Presentation` y `tests/Presentation.Tests`; tabla de reparto (Decisión) |
| TR-luz-006 | Curva, seguidor del sol, filtro y recuento de destellos como lógica pura, con reloj inyectado | `LightCycleModel` en `Presentation`; el reloj entra por `IRealTimeSource`. Nota: el TR dice «de `Game`»; se propone corregirlo a «de `Presentation`» (ver Sincronía) |
| TR-camara-001 | Picking y proyección por píxel con la cámara efectiva del fotograma, contra la rejilla de alturas | La cuenta del rayo contra la rejilla es lógica pura en `Presentation`; `Game` aporta la cámara efectiva (matrices) de cada fotograma |
| TR-camara-002 | Gestos con tiempo inyectado, contexto modal y captura del gesto hasta soltar | Máquina de estados de entrada en `Presentation`, con `IRealTimeSource` |
| TR-camara-007 | Foco de la interfaz: los controles con foco no se quedan con Espacio, Intro, Tab ni flechas | La política de foco (qué contexto consume qué tecla) es lógica en `Presentation`; el foco real de los nodos Control es de `Game` |
| TR-opciones-001 | Ajustes del jugador fuera de la partida y del hash; nada cruza a `Simulation` | El modelo de las opciones y su validación están en `Presentation`; la lectura y escritura del archivo son de `Game` |
| TR-capas-003 | Simulación de daltonismo y diferencia de color validadas al arrancar y en CI | Las funciones de color son puras y están en `Presentation`, así que CI las prueba sin motor |
| TR-panel-002, TR-panel-005 | Lista virtualizada con orden y filtros; cadencia de refresco | Modelo de vista del panel y de la lista en `Presentation`; el nodo de lista es de `Game` |
| Premisa §15a (C# puro, Godot solo en la capa de presentación) y CLAUDE.md (`src/Game` solo presentación) | Lo que se puede probar sin motor se prueba sin motor | `Presentation` no referencia Godot, con test de arquitectura |

## Compatibilidad con el motor
| Campo | Valor |
|---|---|
| Motor | Godot 4.7.2 mono solo en `Game`; `Presentation` no usa el motor |
| Ensamblado | `Presentation` (nuevo), `Game` |
| Capa | Presentación |
| APIs de Godot usadas | Ninguna en `Presentation`. `Game` usa nodos, entrada, `Camera3D`, `Control`, `Environment` y `DirectionalLight3D`, y no se verifican aquí |
| Verificación | sin verificar (las APIs de `Game` no se tocan en este ADR) |
| Qué probar antes de dar por buena la decisión | (1) Un tipo de `Presentation` se instancia y se prueba en `dotnet test` sin cargar Godot. (2) `Game` enlaza `Presentation` sin conflictos de versión de .NET (net8 frente a la versión que exija Godot 4.7.2). (3) Un fotograma completo (entrada → `Presentation` → dibujo) entra en el presupuesto de render a 60 fps con 500 colonos |

## Dependencias entre ADRs
| Campo | Valor |
|---|---|
| Depende de | ADR-0003 (aprobado; buzón del jugador); ADR-0002 (aprobado; hilos y paso de la simulación); ADR-0004 (aprobado; los números exactos que `Presentation` lee) y ADR-0007 (aprobado; los datos que `Presentation` carga). ADR-0010 (publicación; aprobado el 2026-12-01, justo antes que este): este ADR solo exige que `ISimulationView` esté detrás de una interfaz estable |
| Permite | Épicas de Presentación; historias de herramientas, cámara, luz, capas y panel con TDD sin motor |
| Bloquea | Historias de trazado (vista previa y validación), cámara y controles, ciclo de luz, opciones; el esqueleto `src/Presentation` y `tests/Presentation.Tests` |
| Nota de orden | Aprobar ADR-0010 antes o a la vez: la forma de `ISimulationView` es suya. ADR-0011 fija solo la ubicación y la frontera. La carpeta nueva `src/Presentation` se crea en la primera historia que la use, con permiso del usuario |

## Contexto
### Problema
Gran parte de la interfaz es lógica: qué herramienta está activa, cómo se valida un trazado, qué hace un gesto en cada contexto, qué color y qué intensidad tiene la luz a una hora dada, qué filas muestra el panel. Si esa lógica vive en `Game`, solo se prueba arrancando Godot, y CLAUDE.md pide TDD y CI sin ventana. Hay que decidir dónde vive.

### Restricciones (técnicas, de rendimiento, de las premisas)
- `Simulation` es C# puro y no sabe nada de `Presentation` (CLAUDE.md, `capas.md`).
- Aprobados: ADR-0002 (la simulación corre en su hilo y publica el estado), ADR-0003 (la presentación entrega órdenes por el buzón del jugador desde el hilo principal; ningún comando se aplica al instante), ADR-0004 (números exactos), ADR-0005 (azar), ADR-0006 (entidades), ADR-0007 (datos en `data/`, JSONC y validación).
- `Presentation` no puede modificar el estado de la simulación: lee y envía comandos.
- Los valores de diseño (curva de luz, paletas, cadencias, secciones del panel) vienen de `data/` (CLAUDE.md, `datos.md`); no se escriben en el código de `Presentation`.
- Carpeta y ensamblado nuevos: los decide el usuario (CLAUDE.md). Lo decidió el 2026-11-30, y el lead-programmer también lo prefería.

### Spike
Sin spike: es una decisión de reparto de código y no de rendimiento medible. El riesgo de coste por fotograma se vigila con los criterios de validación.

## Decisión
**Ensamblado `TheGrass.Presentation`** (`src/Presentation`), C# puro y sin Godot, con tests en `tests/Presentation.Tests` (xUnit). `TheGrass.Game` es la capa fina de Godot: recoge la entrada y la cámara, llama a `Presentation` y dibuja el resultado.

**Referencias:**
- `Presentation` → `Simulation` (lectura vía `ISimulationView` y emisión al buzón del jugador, ADR-0003) y `ModApi` si hace falta.
- `Game` → `Presentation` y `Simulation` (y `Content`, `ModApi`, `WaterGpu`, como hasta ahora).
- `Simulation` y `ModApi` no referencian `Presentation` ni Godot.
- `Content` no referencia `Presentation`. `Presentation` no referencia `Content`: recibe los datos de presentación ya tipados por una interfaz.

### Reparto por subsistema de interfaz
| Subsistema | En `Presentation` (probado sin motor) | En `Game` (se verifica con captura) |
|---|---|---|
| Herramientas de trazado (base y extensión) | Estado de la herramienta, historial deshacer/rehacer de lo no emitido, imán, vista previa y validación (consulta a la simulación), causas de rechazo, composición del lote de órdenes | Dibujo del fantasma y de la geometría, cursores, mallas y materiales |
| Cámara y controles | Máquina de estados de gestos con tiempo inyectado, contexto modal, captura hasta soltar, asignación de acciones, política de foco, cuenta de picking contra la rejilla, límites y suavizado de la cámara | Lectura de eventos de entrada del motor, `Camera3D` real y matrices del fotograma, foco real de nodos |
| Ciclo de luz | Curva, seguidor del sol, filtro, recuento de destellos (WCAG), todo como función del reloj | Aplicar el resultado a `DirectionalLight3D`, `Environment` y cielo |
| Capas de información | Elección de vista, clases y paletas, agrupación F2, daltonismo y diferencia de color, leyendas, texto de cada celda | Textura de datos, shaders, flechas y etiquetas instanciadas |
| Panel del colono | Modelo de vista de la ficha y de la lista (filtros, orden, ventana virtualizada), cadencia y refresco | Nodos `Control`, tema, scroll |
| Avisos (parte de presentación) | Cola, prioridad e historial visible | Pintado, sonido |
| Opciones y mods | Modelo y validación de ajustes; valores por defecto (de `data/`) | Lectura y escritura del archivo, cargador de mods, menús |
| Pantallas de creación y final | Estado de los pasos y validación | Escenas |

### Diagrama
```
 Simulation (hilo propio) ──publica──► ISimulationView (instantánea del paso/día)
        ▲ buzón del jugador (ADR-0003)           │ lectura
        │                                        ▼
        └───────────────── Presentation (hilo principal) ◄── IRealTimeSource, entrada abstracta
                                  ▲   │ modelos de vista, comandos
              entrada, cámara     │   ▼
                              Game (Godot): nodos, render, audio, archivos
```

### Interfaces
Internas, sin versión. Los nombres son orientativos. ISimulationView y su publicación son de ADR-0010 y solo se citan aquí.
```csharp
// Defined in Presentation (or Simulation, see Open Questions): no Godot types cross this line.
public interface IRealTimeSource { long NowMs { get; } }          // injected; Game wraps the engine clock

public readonly record struct PointerInput(int X, int Y, PointerButton Button, bool Pressed);
public readonly record struct CameraFrame(Matrix4x4 View, Matrix4x4 Projection, int ViewportW, int ViewportH);

public interface IPresentationInput           // implemented by Game (engine events) and by tests
{
    void OnPointer(in PointerInput input);
    void OnKey(KeyCode key, bool pressed);
    void OnFrame(in CameraFrame frame);       // the effective camera of this frame
}

public interface IPresentationView            // what Game draws each frame (plain data)
{
    ToolPreview Preview { get; }
    CameraPose Camera { get; }
    LightState Light { get; }
}
```
`Presentation` emite órdenes solo con el `IPlayerCommandInbox` de ADR-0003 (lote entero por gesto) y lee solo por `ISimulationView`. `Game` implementa `IRealTimeSource` e `IPresentationInput`. Los tipos de vector y matriz son los de `System.Numerics`, no los de Godot.

### Pautas de implementación
**Debe:**
- Todo tipo de `Presentation` es testeable con TDD sin motor, con el tiempo de `IRealTimeSource` y la entrada simulada.
- `Presentation` corre en el hilo principal; lee la instantánea publicada y no toma bloqueos de la simulación.
- Las órdenes salen por el buzón del jugador, en un lote por gesto.
- Los valores de diseño se leen de datos tipados que `Game` entrega al arrancar.
- `Game` solo traduce: eventos de motor a `IPresentationInput`, y `IPresentationView` a nodos.
- El test de arquitectura (`tests/Simulation.Tests` o su equivalente) comprueba que `Presentation`, `Simulation` y `ModApi` no referencian Godot, que `Simulation` y `ModApi` no referencian `Presentation` y que `ModApi` no referencia `Simulation`.

**No debe nunca:**
- Referenciar Godot, `GodotSharp` ni tipos del motor en `Presentation`, ni siquiera `Vector3` de Godot.
- Escribir en la simulación, o leer el estado fuera de `ISimulationView`.
- Usar `DateTime`, `Stopwatch` ni `Random` global en `Presentation`: el tiempo y el azar se inyectan.
- Escribir lógica de decisión en `Game` (qué hace un gesto, qué valida una vista previa, cuántos destellos hay).
- Hacer que `Presentation` cambie el hash del estado: lo que calcula no entra en la simulación.

## Alternativas consideradas
### Alternativa 1: todo en `Game`
- Descripción: la lógica de presentación son scripts de `src/Game`, probados con Godot.
- Pros: un ensamblado menos, sin frontera que mantener.
- Contras: las pruebas piden el motor (lentas, frágiles, sin CI headless simple); la lógica se mezcla con nodos; CLAUDE.md pide TDD.
- Por qué no se eligió: descartada por pruebas.

### Alternativa 2: carpetas dentro de `src/Game` sin Godot, probadas desde un proyecto de tests que compila solo esas fuentes
- Descripción: opción (b) de `vision-general.md`.
- Pros: sin ensamblado nuevo.
- Contras: la regla «sin Godot» no la hace cumplir el compilador, solo una convención; el proyecto de tests enlaza fuentes por ruta.
- Por qué no se eligió: el usuario eligió (a) el 2026-11-30.

### Alternativa 3: `Presentation` dentro de `Simulation`
- Descripción: opción (c) de `vision-general.md`.
- Pros: sin ensamblado nuevo.
- Contras: mezcla presentación y simulación; rompe la premisa de que la simulación no sabe nada de la vista; amplía la superficie del hash y de los mods.
- Por qué no se eligió: descartada por la premisa.

### Alternativa 4 (elegida): ensamblado `TheGrass.Presentation`
- Pros: el compilador impide Godot en la lógica; pruebas rápidas y sin ventana; `Game` queda pequeña.
- Contras: un ensamblado y una frontera más; cada cambio de interfaz toca dos sitios.

## Consecuencias
### Positivas
- Cobertura con TDD de la lógica de interfaz, la de más combinaciones (gestos, contextos, validaciones).
- Cumplimiento comprobable por el test de arquitectura.
- `Game` se puede reescribir o cambiar de motor sin tocar la lógica.

### Negativas (costes aceptados)
- Un proyecto más en la solución y su `.csproj` con las reglas de calidad.
- Hay que mantener tipos propios de entrada, vector y matriz en lugar de los de Godot, y traducirlos en `Game`.
- Parte de la verificación (dibujo, foco real, sensación de la cámara) sigue siendo por captura y no por test.

## Riesgos
- El límite entre «lógica» y «dibujo» se difumina y vuelve a filtrarse lógica a `Game` → pautas «no debe nunca», revisión con `/revisar-codigo` y regla del test de arquitectura.
- `ISimulationView` cambia por ADR-0010 y rompe `Presentation` → `Presentation` solo depende de la interfaz; ADR-0010 se aprueba antes o a la vez.
- Coste por fotograma de la traducción de tipos y de modelos de vista (panel con cientos de colonos) → modelos de vista incrementales con ventana virtualizada; medir en el criterio de validación.
- Divergencia entre la cámara efectiva de `Game` y el picking de `Presentation` (TR-camara-001) → `Game` entrega `CameraFrame` cada fotograma y una captura comprueba que el píxel coincide con la celda.
- Versión de .NET de `Presentation` frente a la que exija Godot 4.7.2 → apuntar al mismo `TargetFramework` que `Simulation`; probarlo en la primera historia.

## Rendimiento
- CPU: `Presentation` corre en el hilo principal; presupuesto por fotograma a fijar con ADR-0010 y el soak de interfaz (decisión del usuario, 2026-12-01: lo fija ADR-0010).
- Memoria: solo modelos de vista; sin copias de la rejilla por fotograma (TR-capas-001).
- Carga: sin impacto propio; los datos de presentación se cargan al arrancar con ADR-0007.
- Tamaño del guardado: ninguno. Los ajustes del jugador están fuera de la partida.

## Determinismo y mods
- No afecta a la reproducibilidad: `Presentation` no entra en el hash ni escribe estado. Sus órdenes llegan por el buzón del jugador y quedan en el registro de ADR-0003.
- Mods: `Presentation` no es API pública. Los mods de código solo referencian `ModApi` (CLAUDE.md). Lo que un mod publica para la interfaz (capas, secciones del panel, opciones, acciones) llega por `ModApi` y por datos; `Presentation` los consume como cualquier otro dato.

## Migración
No hay código de presentación todavía. `src/Presentation` y `tests/Presentation.Tests` se crean en la primera historia que los necesite (con permiso del usuario), junto con la ampliación del test de arquitectura y las reglas de calidad de los `.csproj` (`TreatWarningsAsErrors`, `Nullable`) de `capas.md`.

## Criterios de validación
- `dotnet test tests/Presentation.Tests` pasa sin Godot instalado en el entorno.
- El test de arquitectura falla si `Presentation` referencia Godot, o `Simulation`/`ModApi` referencian `Presentation`.
- Cada subsistema de la tabla tiene al menos una historia con su test escrito antes que la implementación.
- Captura con godot-mcp-runtime de una herramienta, una cámara y una luz dibujadas desde `IPresentationView`, revisadas por el usuario.
- Un fotograma de interfaz con 500 colonos y el panel abierto cabe en el presupuesto que fije ADR-0010.

## Decisión del usuario
- **Tomada (2026-11-30):** ensamblado nuevo `TheGrass.Presentation` con `tests/Presentation.Tests` (opción (a) de la decisión 5 de `vision-general.md`).
- **Confirmadas (2026-12-01):** las seis preguntas abiertas con la recomendada. Aprobado el 2026-12-01, tras ADR-0010.
- **Sin decidir (recomendadas aplicadas por ser una sesión sin ventana):** véanse las preguntas abiertas.
- **Aprobación del ADR:** pendiente; solo la da el usuario.

## Sincronía con las especificaciones
Aviso: TR-luz-006 dice «lógica pura de `Game`»; este ADR la sitúa en `Presentation`. Si se aprueba, se corrige el TR con `/propagate-design-change` (el registro TR es de la sesión principal). Las especificaciones aprobadas de interfaz hablan de comportamiento y no cambian de nombre. `ISimulationView` y «consulta de vista previa» se citan como en `vision-general.md`. Revisión previa de `godot-csharp-specialist` y `technical-director`: NOT ASSESSED (sesión sin subagentes por la regla de ahorro de tokens); queda para la revisión.

## Preguntas abiertas
1. Cerrada (decisión del usuario, 2026-12-01): `ISimulationView` en `Simulation` e `IRealTimeSource` en `Presentation`. ¿Dónde se definen? `capas.md` admite `Simulation` o `Presentation`. Recomendada: `ISimulationView` en `Simulation` (lo publica ella; ADR-0010) e `IRealTimeSource` en `Presentation`.
2. Cerrada (decisión del usuario, 2026-12-01). ¿Qué tipos de vector y matriz usa la frontera? Recomendada: `System.Numerics`; `Game` los convierte.
3. Cerrada (decisión del usuario, 2026-12-01). ¿Cómo recibe `Presentation` los datos de presentación (curva de luz, paletas, secciones)? Recomendada: objetos tipados que construye `Content` y que `Game` entrega al arrancar, detrás de interfaces definidas en `Presentation`.
4. Cerrada (decisión del usuario, 2026-12-01). ¿Dónde vive el test de arquitectura ampliado? Recomendada: el actual, ampliado.
5. Cerrada (decisión del usuario, 2026-12-01). ¿Quién fija el presupuesto de CPU de `Presentation` por fotograma? Recomendada: ADR-0010, con medida en el primer prototipo de interfaz.
6. Cerrada (decisión del usuario, 2026-12-01). ¿Qué se verifica con captura en `Game` y con qué frecuencia? Recomendada: una captura por historia visible, como pide la definición de hecho.

## Notas posteriores
- **2026-12-02 (revisión de arquitectura, texto residual; admin; sin cambiar ninguna decisión ni texto anterior).** Estado real: este ADR está **aprobado desde el 2026-12-01**, con las seis preguntas confirmadas por el usuario. Son anteriores a la aprobación: «este borrador… no está aprobado» («Fecha de la decisión») y, en «Decisión del usuario», las líneas «Sin decidir…» y «Aprobación del ADR: pendiente». La corrección de TR-luz-006 que la tabla de requisitos y «Sincronía» «proponen» (lógica pura de `Presentation`, no de `Game`) **ya está hecha** en el registro TR.
- **2026-12-02 (revisión de arquitectura; admin).** Falta en «Referencias» y se añade aquí: **SimCli referencia `Presentation`**, solo para la función de recorte y normalización NFC de la semilla (ADR-0009 D7). No usa nada más de `Presentation`.
- **2026-12-02 (admin, propagación de ADR-0016, aprobado el 2026-12-02).** `Presentation` tiene **un hilo de trabajo para la consulta de vista previa** (ADR-0016 D7 y D9), detrás de `IPreviewExecutor` (con una versión en línea para tests y herramientas sin hilos). Ese hilo solo toca capturas inmutables de lo publicado y ejecuta evaluadores puros de `Simulation`; deja el resultado en una casilla que `Presentation` recoge en `OnFrame`, sin retrollamadas fuera del hilo principal. Todo lo demás de `Presentation` sigue en el hilo principal.
- **2026-12-03 (admin, decisión del usuario; sin cambiar el texto anterior).** Donde la fila «Opciones y mods» pone «cargador de mods» en `Game` (ADR-0021 D2, aprobado el 2026-12-03): el **cargador sin Godot va en `Content`** (`TheGrass.Content.Mods`: descubrir carpetas, validar el manifiesto, versiones y orden, huella, inspección y carga del ensamblado). `Game` conserva la ruta `user://mods`, el montaje y la validación de los `.pck`, el gestor, la confirmación de código y los diagnósticos, y no carga ensamblados por su cuenta. El anfitrión de los mods vive en `Simulation`. El cargador llega en el vertical slice (D12).
- **2026-12-07 (admin, ADR-0017, 0018 y 0019 aprobados; sin cambiar el reparto ni el texto anterior).** Superficie ampliada. `IPresentationView` gana: de ADR-0017, los planos de recorte (`ClipPlanes`, D6) y las marcas por celda de `ToolPreview` (D10); de ADR-0018, las listas de instancias por bloque sucio (`BlockInstances`), las de colonos por fotograma (`SettlerInstances`), los rangos por lote, los iconos agrupados (`IconRecord`), las etiquetas del mundo, la textura de índice (zonas e islas) y el `LayerRaster` de la capa activa; de ADR-0019, `LightState` con los campos de su D1, `ShadowPlan`, `WeatherView` (con `MotionScale`) y el nivel de degradación. `IPresentationInput` gana el ms de GPU del fotograma que mide `Game` (ADR-0019 D6).
