---
titulo: Propuesta de puesta al día del manifiesto de control y de capas.md
sistema: arquitectura
estado: borrador
fecha: 2027-01-01
relacionados:
  - docs/20-arquitectura/manifiesto-de-control.md
  - docs/20-arquitectura/capas.md
  - production/epics/calidad-de-codigo.md
---
# Propuesta (fila P3). Aprobada por el usuario (opción B) y aplicada entera el 2027-01-01. «A-n» = ADR-n; «L» = línea actual.
El manifiesto se regenera con `/create-control-manifest actualizar`: esto es lo que debe salir. «+» = regla que se añade.

## A. Manifiesto: texto que cambia (antes → después)
| L | Antes | Después | Respaldo |
|---|---|---|---|
| 5, 46 | «2026-12-12» / «2026-12-12b» | «2027-01-01», más su entrada en «Cambios por versión» | — |
| 132 | «`src/WaterGpu` y `tools/SimCli` no existen todavía: los crea la primera historia que los use, con permiso del usuario.» | «`src/WaterGpu` y `tools/SimCli` existen.» | A-0001 D13 |
| 292 | «no tiene estado ni lee `data/`» | «no tiene estado ni lee `data/` (salvo `AbsentEffectiveHealth`, que recibe de la raíz los puntos de referencia de `lifecycle.jsonc`)» | A-0029, nota 12-12 (D23) |
| 386 | «cerradas en 2a en orden canónico» | igual, + «el ancho (20–100 cm) y el hondo los elige el jugador por trazo; la fila lleva solera con signo y marca de boca» | A-0020 y A-0008, notas 12-29 |
| 388 | «con la cara de canal más corta y `maxChannelDepth` del resumen k − R; solo resumen, tabla de caras y parámetros» | «… con α × `cfl_channel_factor` (0,8) y largo mínimo de cara `min_channel_face_length_m` (1 m); desde el paso de la edición cuenta las caras nuevas hasta que las trae el resumen» | A-0020, notas 12-29 y 12-30 |
| 391 | «`apertura × profundidad_acequia_m`» | «`apertura × hondo de la acequia`» | A-0020, nota 12-29 |
| 491 | «Radio mínimo, pérdida y altura del conducto y aperturas, por tipo en `data/agua/obras-hidraulicas/`» | «… por tipo en `data/` (dos tipos: `earth` y piedra); el ancho y el hondo no son del tipo» | A-0020, notas 12-29 y 12-31 |
| 708 | «subidas ≤ 2 ms de CPU, ≤ 2 ms de GPU» | «subidas ≤ 2 ms de CPU; terreno en el valle ≤ 2,5 ms de GPU» `[comprobar al regenerar: si el «≤ 2 ms de GPU» de subidas es otro tope, se conserva y se añade el de 2,5]` | A-0017, nota 12-29 |

## B. Manifiesto: reglas que faltan (+)
| Sección | Regla que se añade | Respaldo |
|---|---|---|
| Simulation, Base | La raíz recibe el terreno ya hecho y el paso de arranque de los mods; no genera terreno | A-0029, nota 12-12 (D15) |
| Simulation, Base y Game/SimCli | El anfitrión solo aporta a la raíz adaptadores del motor (hoy, el solver de GPU, por su entrada) | A-0029, nota 12-14 (D91) |
| Simulation, Base | Puertos `IExtraDeathRisk` e `INeedSupply`, con sus neutros | A-0029, nota 12-12 (D24) |
| Game | Sin GPU capaz: arranca, avisa y calcula el agua con la gemela en CPU. Requisito mínimo de GPU `[PREGUNTA]` | A-0001, notas 12-14 (D71, D80) |
| Núcleo, rejilla | Las versiones por trozo distintas de 0 se guardan, fuera del hash | A-0008, nota 12-12 |
| Núcleo, límites | Con la hierba, la rejilla densa llena el tope (128 MB a 4 km, 512 a 8 km): ninguna capa densa nueva sin estudiarlo | A-0008, nota 12-24 |
| Núcleo, canales | Bocas y extremos o esquinas con desagüe libre (cara abierta derivada); roce con radio hidráulico; una cara saca como mucho 1/n del agua de su zanja; superficie de zanja ≤ la celda; la primera cara de `ditches.build` es la del lado alto | A-0020, notas 12-29 y 12-31 |
| Núcleo, canales | `cadencia_activacion_subpasos` × 2 ≤ `lado_trozo_celdas` si hay conductos (se valida al montar) | A-0020, nota 12-12 |
| Núcleo, canales | Pared, compuerta de borde, hueco en el muro, acequia sobre muro y muro sobre acequia. **No programar la pared sin la prueba con agua** | A-0020 y A-0008, notas 12-31 |
| Núcleo, humedad | Con acequia sin rebosar, infiltración × superficie mojada / celda × `bed_infiltration_factor` | A-0013, notas 12-29 y 12-31 |
| Base, publicación y guardado | La forma dibujada de cada excavación se publica, se guarda y entra en el hash | A-0010 y A-0012, notas 12-28 |
| Base, geometría | Nodos al empezar y acabar cada curva, dentro del `Stroke`; los extremos cuya superficie toca otro camino se unen; borrar una curva la quita entera. Acequias `[PREGUNTA]` | A-0016, notas 12-21 y 12-22 |
| Presentation | Las fichas consultan funciones puras de cada dueño en el hilo de trabajo | A-0016, nota 12-14 (D117) |
| Presentation | El corte y la triangulación del plano colocado van en el único hilo de trabajo; solo el fantasma es síncrono | A-0016, nota 12-20 |
| Presentation y Game | Excavaciones y acequias de 0,2–1 m las talla el sombreador del terreno con campos por teselas (formato de acequias del 01-01); no hay malla aparte | A-0017, notas 12-28, 12-29 y 01-01 |

## C. capas.md
| L | Antes → después | Respaldo |
|---|---|---|
| 5 | «fecha: 2026-12-07» → «fecha: 2027-01-01» | — |
| 63 | «`tools/SimCli` (por crear)» → «`tools/SimCli`»; en «Puede referenciar» se añade `ModApi` | A-0009 D7; `SimCli.csproj` |
| 64 | «`tests/Presentation.Tests` (ADR-0011, por crear)» → «`tests/Presentation.Tests` (ADR-0011)» | A-0011 |
| 68 | «El test de arquitectura (…, hoy solo `Simulation` y `ModApi` sin Godot) se amplía a … Los `.csproj` actuales no tienen … lo arregla la primera historia.» → «El test de arquitectura impide Godot en `Simulation`, `ModApi` y `Presentation`, y `Presentation` y `Simulation` en `ModApi`. `Directory.Build.props` activa `TreatWarningsAsErrors` y `Nullable`.» | A-0011; `ForbiddenReferencesTests` |
| 76 | «vegetación, caminos, avisos» → «vegetación, avisos» | **Decisión nueva** (A1f) |
| 78 | «la altura es de la rejilla), procesos,» → «la altura es de la rejilla), caminos (por encima de terraformación: le encargan sus obras), procesos,» | **Decisión nueva** (A1f) |
| 132, 137 | En el diagrama, «caminos» pasa de «Núcleo/mundo» a «Funcionalidad», después de «terraformación» | Igual que 76 y 78 |

## Decisión que falta (solo C, filas 76 a 137)
Ningún ADR fija la capa de caminos. El índice de épicas ya la pone en Funcionalidad, pero `capas.md` dice Núcleo. Al subirla, lo que desde Núcleo lee caminos (vegetación en `FreeCells.cs`, con `IRoadSurfaceReader`; colonos/transporte) debe hacerlo por una interfaz definida abajo; hoy esa interfaz está en `Roads`, así que quedaría un cruce que arreglar. Recomendada: subir caminos y mover la interfaz cuando se toque el módulo.
