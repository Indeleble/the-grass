# Historia 029: Solver de GPU: proyecto, búferes, arranque y arnés

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: sesion/r124-gpu (sobre montaje 018, aparcada por D66)
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa: permiso del usuario** para crear el proyecto `src/WaterGpu` (`TheGrass.WaterGpu`), que depende de GodotSharp, y añadirlo a la solución. La carpeta del arnés (`tests/WaterGpu.Harness/`) está autorizada por D42.
**Permisos concedidos (2026-12-13, prompt de la sesión r124-gpu):** el usuario autoriza crear `src/WaterGpu` y añadirlo a la solución (D56) y la carpeta `tests/WaterGpu.Harness/` (D42).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), Pendiente de arquitectura
**Pruebas**: criterios de validación de ADR-0001 (necesitan Godot con ventana, fuera de `dotnet test`); revisión previa `production/informes/revisiones/gpu-equivalencia-2026-12-13.md` (E1, B1, I5, I6)
**Requisitos**: TR-agua-002, TR-agua-022
**ADR**: ADR-0001 — Método del agua (aprobado), D2, D13, D16; ADR-0012 — Guardado y carga (aprobado), D2, D9, D13 y «Determinismo»; ADR-0029 — Raíz de composición (aprobado)
**Resumen del ADR**: despacho directo en el `RenderingDevice` principal; el adaptador solo implementa `IWaterSolver` y se inyecta por los puertos de la raíz; el estado cargado se exporta sin cambios.
**Versión del ADR**: ADR-0001 2026-11-29 (con sus notas); ADR-0012 2026-12-02; ADR-0029 2026-12-12
**Decisiones**: D9, D20 (2026-12-12); D39, D42 (`production/informes/decisiones-2026-12-12.md`)
**Ensamblado**: WaterGpu, Game
**APIs de Godot**: `RenderingDevice`, búferes de almacenamiento (verificar con Context7 en 4.7.2 antes)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: el estado que se exporta es el que se cargó.
- Prohibido: leer `data/`, decidir subpasos, ordenar entradas.
- Límite: sin impacto esperado.

## Criterios de aceptación
- [x] CA-HID029-1 (E1): `Load` seguido de `ExportState` devuelve el mismo `WaterState` bit a bit: lámina, caudales (por sus bits) y resto por cara. Se lee y se carga con el acceso en bloque de la historia 042, una llamada por búfer. — caso `load-export`
- [x] CA-HID029-2 (E1 cruzado): un estado exportado por la gemela y cargado en la GPU, y al revés, vuelve idéntico. Sin paso de por medio: solo carga y exportación. — casos `export-cpu-load-gpu` y `export-gpu-load-cpu`
- [x] CA-HID029-3: los búferes del estado no se filtran ni se normalizan (búferes de almacenamiento, o `R32_SINT` y `R32_SFLOAT`): los bits suben y bajen intactos. — búferes de almacenamiento; `load-export` con −0, subnormales y ±máximo finito
- [x] CA-HID029-4: el fondo va en `int32`. `Load` rechaza, con el mismo tipo de excepción que la gemela ante un estado inválido, un fondo con el que fondo × 4 + agua desborda 32 bits; la gemela usa `long` y no tiene ese límite. — caso `bed-overflow` (borde exacto aceptado, +1 rechazado con `ArgumentException`, sin cambiar lo cargado)
- [x] CA-HID029-5: un equipo sin compute falla al arrancar con un diagnóstico. — caso `no-compute` (con `--rendering-method gl_compatibility`)
- ~~CA-HID029-6: `Game` inyecta el solver de GPU por `SessionPorts`, sin otro montaje.~~ — **Movido a la 029b** (CA-HID029b-12) por decisión del usuario del 2026-12-14: necesita `HostedGame.cs` y las llamadas al `RenderingDevice` desde el hilo de render (salvedad M1 de ADR-0001).
- [x] CA-HID029-7 (arnés): existe el arnés con ventana de `tests/WaterGpu.Harness/`: carga los dos solvers en el mismo proceso, ejecuta un caso por nombre y escribe su resultado en la salida estándar con un código de salida distinto de cero si falla. Los criterios 1 a 4 son sus primeros casos; las historias 029d, 029b y 029c añaden los suyos.

## Notas de implementación
- El resto por cara es estado que se exporta y se carga (D9; agua-nucleo §2): unos 32 MB de GPU a 4 km. D20: el búfer del resto es el mismo entero de coma fija de 2⁻³⁰ que `WaterState`; no hay conversión ni cuantización.
- El adaptador no abre los internos de `Simulation` (D39): solo usa la superficie pública de la 042.
- Arnés (I6; D42 autoriza la carpeta que proponga esta historia): `[PREGUNTA: aplicada la recomendada: proyecto de Godot aparte en tests/WaterGpu.Harness/ (project.godot, csproj, una escena y su guion), que referencia TheGrass.WaterGpu y TheGrass.Simulation; así no entra nunca en la exportación del juego ni toca src/Game. Alternativa descartada: escena de prueba en src/Game excluida de la exportación]`. Se lanza con el ejecutable de Godot 4.7.2 mono, `--path tests/WaterGpu.Harness -- --case <nombre>`, con ventana. Sus archivos cuentan como archivos de test.
- Sin arnés no hay fallo inicial que enseñar: el primer commit es el arnés con el caso de CA-HID029-1 fallando porque el solver no existe o no exporta.
- La otra mitad del solver: historias 029d (entradas del paso), 029b (núcleo) y 029c (lecturas asíncronas).

## Fuera de alcance
- Entradas del paso (029d), núcleo (029b), lecturas asíncronas (029c), render del agua y núcleo de humedad en GPU (039).

## Archivos
- src/WaterGpu/WaterGpu.csproj (nuevo)
- src/WaterGpu/GpuWaterSolver.cs (nuevo)
- src/WaterGpu/GpuWaterBuffers.cs (nuevo)
- TheGrass.sln
- Sin tocar, por el bloqueo de CA-HID029-6: src/Game/TheGrass.Game.csproj, src/Game/SessionHost.cs
- Test: tests/WaterGpu.Harness/project.godot, WaterGpu.Harness.csproj, GpuHarness.cs, HarnessCases.cs, gpu_harness.tscn y los `.uid` de Godot (nuevos)

## Casos de prueba
Casos del arnés: `load-export`, `export-cpu-load-gpu`, `export-gpu-load-cpu`, `bed-overflow`.

## Evidencias
**Tipo**: Integración · **Exigido**: el arnés con ventana, con su salida anotada.
**Fallo inicial** (lo rellena /dev-story): `Godot_v4.7.2-stable_mono_win64_console.exe --path tests/WaterGpu.Harness -- --case <caso>` (con ventana; `no-compute` con `--rendering-method gl_compatibility`), solver solo con firmas:
```
case load-export: FAIL - NotImplementedException: The method or operation is not implemented.            (exit=1)
case export-cpu-load-gpu: FAIL - NotImplementedException: The method or operation is not implemented.    (exit=1)
case export-gpu-load-cpu: FAIL - NotImplementedException: The method or operation is not implemented.    (exit=1)
case bed-overflow: FAIL - NotImplementedException: The method or operation is not implemented.           (exit=1)
case no-compute: FAIL - NotImplementedException: The method or operation is not implemented.             (exit=1)
```
**Verde final** (lo rellena /dev-story): el mismo comando, una ejecución por caso, con `GpuWaterSolver` implementado (feat `9a1d3a8a`):
```
case load-export: PASS            (exit=0)
case export-cpu-load-gpu: PASS    (exit=0)
case export-gpu-load-cpu: PASS    (exit=0)
case bed-overflow: PASS           (exit=0)
diagnostic: The water needs a GPU with compute shaders (Vulkan or Direct3D 12): this renderer has no rendering device. Start the game with the Forward+ or Mobile renderer on a GPU that supports them.
case no-compute: PASS             (exit=0)
```
`dotnet build` sin warnings; `dotnet format --verify-no-changes` OK en `WaterGpu` y en el arnés; `dotnet test TheGrass.sln --filter "Category!=Slow"`: 8626 pasan, 0 fallan. No cambia `Simulation` ni `data/`: sin lentas ni soak.
APIs de `RenderingDevice` verificadas con Context7 (docs de Godot 4.7): `RenderingServer.GetRenderingDevice`, `StorageBufferCreate`, `BufferUpdate`, `BufferGetData` y `FreeRid`.

## Bloqueos
- Ninguno. Histórico, resuelto el 2026-12-14 moviendo el criterio a la 029b:
- **CA-HID029-6 (inyectar en `Game`).** `SessionHost` no llega a `SessionPorts`: la partida la crea `HostedGame.Create(dataFolder, seed)`, con un constructor privado, y cambiarla pide `src/Game/HostedGame.cs`, que no está entre las rutas de la sesión y sería el 7.º archivo. Además, inyectarlo hoy no sirve: el primer paso lanzaría `NotImplementedException` (029b–029d) y el dispositivo principal se usaría desde el hilo de creación y el del ejecutor (salvedad M1 de ADR-0001). Propuesta: mover el criterio a la 029b (o a una historia de montaje tras ella), con `HostedGame.cs` y el envío de las llamadas al hilo de render.

## Desviaciones
- Las dependencias (042, 040, 043, 015, montaje 013 y 018) están `Implementada`, no `Hecha`; montaje 018 está aparcada sin integrar (D66) y esta rama se construye encima.
- La rama es `sesion/r124-gpu`, no la de la cabecera original.

## Decisiones propias
- `[PREGUNTA: aplicada la recomendada]` `TheGrass.WaterGpu` usa `Microsoft.NET.Sdk` con `PackageReference GodotSharp [4.7.2]` (`src/WaterGpu/WaterGpu.csproj`), no `Godot.NET.Sdk`, que es para proyectos de Godot.
- El arnés no está en `TheGrass.sln`: es un proyecto de Godot y `dotnet test` no lo ejecuta. Se compila con su `csproj` y se importa una vez con `--headless --import`.
- Quinto caso `no-compute` para CA-HID029-5, que la lista de casos no tenía.
- El búfer del fondo (`int32`) se crea y se sube en el constructor; lo usará la 029b.
- `Load` rechaza el desborde con `ArgumentException`, el tipo que lanza la gemela ante un estado de otra rejilla; un fondo × 4 fuera de `int32` se rechaza ya en el constructor (`ArgumentOutOfRangeException`).
- Los métodos del paso, el resumen y la lámina lanzan `NotImplementedException` con el nombre de las historias 029b–029d.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED WITH SUGGESTIONS · Archivos: src/WaterGpu/*, tests/WaterGpu.Harness/*
1. El `RenderingDevice` principal se usa desde el hilo que llama al solver; en el juego serían el hilo de creación y el del ejecutor (ADR-0001, salvedad M1). — Consecuencia: errores o carreras con el render en cuanto `Game` lo inyecte. — Propuesta: deuda (disparador: CA-HID029-6 / historia 029b): enviar las llamadas con `RenderingServer.CallOnRenderThread` y esperar su resultado.
2. `GpuWaterSolver.Dispose` no es idempotente: si se llama dos veces, `FreeRid` se repite y Godot escribe un error. — Consecuencia: ruido en el registro si un dueño lo libera dos veces. — Propuesta: deuda (disparador: historia 029b, al añadir los recursos del núcleo).

## Dependencias
- Revisión previa de la equivalencia: hecha (`production/informes/revisiones/gpu-equivalencia-2026-12-13.md`); esta versión la aplica.
- Depende de: historia-042-acceso-publico-del-agua.md (y por ella 040 y 043); historia-015-procesos-del-paso-y-hash.md; production/stories/montaje/historia-013-game-monta-con-hilo.md; production/stories/montaje/historia-018-agua-en-la-raiz.md
- Desbloquea: historia 029d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (No cambia `Simulation`.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (Nada visible.)
- [x] /revisar-codigo aprobado (APPROVED WITH SUGGESTIONS; las dos sugerencias, como deuda con disparador en la 029b).

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria.md (commit b12ea44a), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: decisiones propias de las sesiones aceptadas en bloque por el usuario el 2026-12-16 (las visibles se ven aparte); criterios sin test de comportamiento: se comprueban jugando (DEFERRED)
