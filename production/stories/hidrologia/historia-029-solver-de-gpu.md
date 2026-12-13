# Historia 029: Solver de GPU: proyecto, búferes, arranque y arnés

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: En curso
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
- [ ] CA-HID029-1 (E1): `Load` seguido de `ExportState` devuelve el mismo `WaterState` bit a bit: lámina, caudales (por sus bits) y resto por cara. Se lee y se carga con el acceso en bloque de la historia 042, una llamada por búfer.
- [ ] CA-HID029-2 (E1 cruzado): un estado exportado por la gemela y cargado en la GPU, y al revés, vuelve idéntico. Sin paso de por medio: solo carga y exportación.
- [ ] CA-HID029-3: los búferes del estado no se filtran ni se normalizan (búferes de almacenamiento, o `R32_SINT` y `R32_SFLOAT`): los bits suben y bajen intactos.
- [ ] CA-HID029-4: el fondo va en `int32`. `Load` rechaza, con el mismo tipo de excepción que la gemela ante un estado inválido, un fondo con el que fondo × 4 + agua desborda 32 bits; la gemela usa `long` y no tiene ese límite.
- [ ] CA-HID029-5: un equipo sin compute falla al arrancar con un diagnóstico.
- [ ] CA-HID029-6: `Game` inyecta el solver de GPU por `SessionPorts`, sin otro montaje.
- [ ] CA-HID029-7 (arnés): existe el arnés con ventana de `tests/WaterGpu.Harness/`: carga los dos solvers en el mismo proceso, ejecuta un caso por nombre y escribe su resultado en la salida estándar con un código de salida distinto de cero si falla. Los criterios 1 a 4 son sus primeros casos; las historias 029d, 029b y 029c añaden los suyos.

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
- src/Game/TheGrass.Game.csproj
- src/Game/SessionHost.cs
- Test: tests/WaterGpu.Harness/project.godot, tests/WaterGpu.Harness/WaterGpu.Harness.csproj, tests/WaterGpu.Harness/GpuHarness.cs, tests/WaterGpu.Harness/gpu_harness.tscn (nuevos)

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
**Verde final** (lo rellena /dev-story):

## Dependencias
- Revisión previa de la equivalencia: hecha (`production/informes/revisiones/gpu-equivalencia-2026-12-13.md`); esta versión la aplica.
- Depende de: historia-042-acceso-publico-del-agua.md (y por ella 040 y 043); historia-015-procesos-del-paso-y-hash.md; production/stories/montaje/historia-013-game-monta-con-hilo.md; production/stories/montaje/historia-018-agua-en-la-raiz.md
- Desbloquea: historia 029d de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
