# Historia 010: Punto del suelo bajo el cursor (rayo contra la rejilla)

> **Épica**: render-del-terreno-y-camara (`production/epics/render-del-terreno-y-camara.md`)
> **Estado**: Hecha (2026-12-16)
> **Capa**: Presentación
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/render-del-terreno-y-camara-010-picking-contra-la-rejilla
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-13

## Contexto
**Condición previa**: permiso de las carpetas de cámara (historia 007).
**Especificación**: `docs/10-sistemas/interfaz/camara-y-controles/especificacion.md` (estado: aprobado), regla 10
**Pruebas**: `docs/10-sistemas/interfaz/camara-y-controles/pruebas.md` (estado: borrador): CA-20, CA-21, CA-43
**Requisitos**: TR-camara-001
**ADR**: ADR-0017 (estado: aprobado), D4 y D2
**Resumen del ADR**: sin colisión del motor; el punto bajo el cursor se calcula contra las alturas de la réplica.
**Versión del ADR**: ADR-0017 2026-12-07
**Ensamblado**: Presentation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la altura sale de `TerrainHeightSampler`.
- Prohibido: física o colisión del motor para saber la altura o el punto.
- Límite: ≤ 1 ms por consulta a `distancia_max_m` en el equipo de desarrollo.

## Criterios de aceptación
- [x] CA-20: el punto bajo el cursor en el centro es (500, 500) (± 0,1 m).
- [x] CA-21: cursor en el cielo, fuera del mapa o con el rayo a menos de `angulo_rasante_min_grados` del suelo da «fuera del mapa».
- [x] CA-43: proyectar un punto visible y pedir el punto en ese píxel da el mismo punto (± 0,1 m a 100 m).
- [x] GIVEN una loma que tapa un punto detrás THEN sale el primer corte, no el de detrás.

## Notas de implementación
- Recorrido por celdas del rayo en planta; sin asignaciones.

## Fuera de alcance
- Selección de objetos; cota del agua (historia 021).

## Archivos
- src/Presentation/Camera/TerrainPicker.cs
- tests/Presentation.Tests/Camera/TerrainPickerTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit en `tests/Presentation.Tests/Camera/`, escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story): CS0246 (`TerrainPicker` no existe), reproducido al retomar la sesión apartando la implementación; los tests van en `b9c06748` y `98519d85`, antes de `baa7743d`.
**Verde final** (lo rellena /dev-story): pruebas rápidas en verde (Presentation 1245, Simulation 7144), build sin warnings y `dotnet format` sin cambios. Peor caso medido en Release (mapa de 4 km con celdas de 2 m, rayo en diagonal a unos 2° sobre llano): 0,36 ms por consulta (límite 1 ms), con un test temporal que no se guarda.

## Dependencias
- Depende de: production/stories/render-del-terreno-y-camara/historia-002-muestreo-de-altura.md y production/stories/render-del-terreno-y-camara/historia-009-proyeccion-y-recorte.md
- Desbloquea: historia 011 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [x] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [x] /revisar-codigo aprobado.

## Revisión de código
Fecha: 2026-12-13 · Veredicto: APPROVED · Archivos: `TerrainPicker.cs`, `TerrainPickerTests.cs`, `CameraFixtures.cs`

## Notas de cierre
**Cerrada**: 2026-12-16 (cierre en lote) · **Evidencias**: 2026-12-16-bateria-b.md (commit 41d9ed06), comprobar-historia y comprobar-premisas sin problemas · **Revisión**: sección Revisión de código de esta ficha · **Aceptado por el usuario**: sin parte visible propia: la comprobacion visual queda DEFERRED a render 019 (decision del usuario 2026-12-16); decisiones aceptadas en bloque
