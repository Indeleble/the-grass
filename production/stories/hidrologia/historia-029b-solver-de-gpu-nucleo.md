# Historia 029b: Solver de GPU: núcleo de superficie, activación y salida del río

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Lista
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: L (revisada el 2026-12-13 tras sacar las entradas a la 029d; sigue siendo L por activación, salida y acarreo)
> **Rama**: historia/hidrologia-029b-solver-de-gpu-nucleo
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** (`src/WaterGpu/`, el mismo de la 029).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (E2, E3, E4, B3, I1, I4, I5, M1, M2)
**Requisitos**: TR-agua-003, TR-agua-014
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D4, D11, D13, D14 y «Criterios de validación»
**Resumen del ADR**: núcleo fusionado; misma aritmética entera que la gemela; entre GPU y gemela hay tolerancia en la dinámica, nunca en las cuentas enteras.
**Versión del ADR**: 2026-11-29 (con sus notas)
**Decisiones**: D19, D20, D30 del 2026-12-12; D40 (acarreo entero), D41 (64 bits emulados) y D42 (trozos de salida siempre calculados; IoU por caso)
**Ensamblado**: WaterGpu
**APIs de Godot**: `RenderingDevice`, `compute` GLSL (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: cada cambio del núcleo, a la vez en gemela y GPU.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: 4 ms de GPU por fotograma a 60 fps.

## Criterios de aceptación
- [ ] CA-HID029b-1 (tolerancia, M2): GPU frente a gemela en los casos de las historias 004, 006 y 013, con los umbrales de ADR-0001 por caso: IoU ≥ 0,997 en hidrograma y lluvia; IoU ≥ 0,99 con obstáculo activo; el transitorio tras retirar un obstáculo se anota sin umbral. Canales: los del hidrograma.
- [ ] CA-HID029b-2 (E3): mismo hash en dos ejecuciones y con el paso repartido.
- [ ] CA-HID029b-3 (E3): guardar a mitad, cargar y continuar da el mismo hash que no parar.
- [ ] CA-HID029b-4 (E4): las dos celdas de una cara usan el mismo entero: una sola función con los argumentos orientados como en `SurfaceFlux.Move` (`from` = oeste o norte siempre) y el cálculo marcado `precise`. Balance de agua exacto, sin una unidad de diferencia, tras ≥ 10⁵ pasos en un mapa rugoso (plantilla: sonda P1). Si no se puede garantizar, núcleo en dos pasadas como la gemela.
- [ ] CA-HID029b-5 (I1, D40): el resto por cara se actualiza con el acarreo entero de la historia 043 (CA-HID043-1): solo la fracción pasa a 2⁻³⁰ y se suma al resto en `int32`; el resto nunca pasa por `float`. Un caso del arnés da la misma tupla (unidades, resto) que la función de la gemela para las fronteras de CA-HID043-2.
- [ ] CA-HID029b-6 (D20): el resto por cara va en el mismo entero de coma fija de 2⁻³⁰ que en la gemela; lo exportado por un solver se carga en el otro sin conversión y el estado vuelve idéntico.
- [ ] CA-HID029b-7 (B3, salida del río): las celdas de salida llegan marcadas con la entrada de cada paso y se vacían **después** de aplicar los movimientos de cada subpaso. Lo que sale se acumula en dos palabras de 32 bits por celda de salida, escritas solo por su celda, y la CPU las suma al leer. En el caso de la 013, en cada paso de la GPU se cumple exacto el balance entero de CA-HID029d-2 con la salida restada: total final = total inicial + aportes + río + lluvia − extracciones servidas − `OutflowUnits`. (Frente a la gemela, `OutflowUnits` solo se exige idéntico cuando no se mueve agua: CA-HID029b-8; con movimiento entra en la tolerancia del criterio 1.)
- [ ] CA-HID029b-8 (B3, D42): los trozos con celdas de salida se calculan siempre, como los de cualquier entrada. Una película sobre una celda de salida, en un trozo que sin ella estaría apagado, sale y se cuenta una sola vez, y `OutflowUnits` y el estado exportado son idénticos en la GPU y en la gemela (caso de CA-HID040-7).
- [ ] CA-HID029b-9 (I4): en las sondas P1 y P5, el hash por paso calculando todos los trozos es el mismo que con activación (equivalente de CA-HID040-2 en la GPU).
- [ ] CA-HID029b-10 (D19): un trozo con solo películas no se calcula (umbral `lamina_minima` en unidades, el de la 040, recibido en los coeficientes); conserva su agua y deja a cero caudal y resto en las dos copias.
- [ ] CA-HID029b-12 (antes CA-HID029-6; movido el 2026-12-14 por decisión del usuario): `Game` inyecta el solver de GPU por `SessionPorts`, sin otro montaje, con `src/Game/HostedGame.cs` y las llamadas al `RenderingDevice` hechas desde el hilo de render (salvedad M1 de ADR-0001).
- [ ] CA-HID029b-11 (B1): `src/WaterGpu` no contiene ninguna constante del núcleo: el sombreador recibe de `WaterKernelCoefficients` (042) todos los coeficientes del paso. Lo comprueba una búsqueda en la revisión de código y un caso del arnés que cambia `lamina_minima` y la rugosidad y sigue igual a la gemela.

## Notas de implementación
- **Reglas de activación (I4)**, copiadas de `ActiveChunks` y `CpuWaterSolver`; la GPU decide sin leer de vuelta y sin despacho indirecto:
  1. Candidatos: solo los trozos activos del tramo anterior con agua por encima del umbral, más los de las entradas y las salidas, estos solo en el subpaso 0.
  2. Vecindad 3 × 3.
  3. Refresco por el índice del subpaso dentro del paso, y siempre en el 0.
  4. Tras `Load`, todos activos hasta el primer refresco, las dos copias escritas y nada heredado del estado anterior.
  5. Al apagar, caudal y resto a cero en las dos copias (D19).
  6. Un periodo de activación mayor que el lado del trozo se rechaza al construir, con el mismo error que la gemela.
- **Reglas del sombreador (I5)**:
  - Diferencias de cota y de superficie en entero antes de pasar a `float`, como `SurfaceFlux.Move`: la superficie absoluta (fondo × 4 + agua) no cabe en los 24 bits de un `float`.
  - La comparación con `lamina_minima` en unidades enteras.
  - Cara seca o tope del donante: resto a 0; en la cara seca, caudal a 0, como `Move` y `Transport`.
  - El fondo en `int32` con el límite de CA-HID029-4.
- **Subpasos pares (M1)**: no se redondean. La gemela intercambia las dos copias con cualquier número de subpasos; la GPU lo hace con dos juegos de enlaces. Solo si la medida lo exige, y con decisión del usuario, se toca el planificador (cambiaría el hash de la gemela).
- Un despacho fallido o un dispositivo perdido deja el solver inválido hasta `Load`, como la gemela (historia 041). `[PREGUNTA: aplicada la recomendada: qué hace la partida (recargar el último guardado o exportación) lo decide la historia que monte el solver en Game]`
- La salida del río se vacía por subpaso hasta unos 865 subpasos por paso: el acumulado de dos palabras (D41) no desborda en un paso.

## Fuera de alcance
- Entradas del paso (029d). Lecturas asíncronas, resumen y valores inválidos (029c). Núcleo de humedad (039).

## Archivos
- src/WaterGpu/GpuWaterSolver.cs
- src/WaterGpu/GpuWaterBuffers.cs
- src/WaterGpu/water_step.glsl (nuevo)
- src/WaterGpu/GpuChunkActivation.cs (nuevo)
- Test: tests/WaterGpu.Harness/GpuHarness.cs (casos nuevos)

## Casos de prueba
Casos del arnés: `twin-004`, `twin-006`, `twin-013`, `hash-repeat`, `hash-split-step`, `save-load-continue`, `balance-p1`, `carry-frontiers`, `outflow-013`, `outlet-film`, `activation-p1`, `activation-p5`, `films-off`, `coefficients-change`.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: historia-029d-solver-de-gpu-entradas.md (y por ella 029 y 042); historia-043-acarreo-entero-del-resto.md; historia-005-activacion-hilos-y-reparto.md; historia-013-entrada-y-salida-por-los-bordes.md; historia-040-peliculas-sin-movimiento.md; historia-041-fallo-a-mitad-de-paso.md
- Desbloquea: historia 029c de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
