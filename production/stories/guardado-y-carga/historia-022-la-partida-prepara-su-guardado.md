# Historia 022: La partida prepara ella misma todo lo que va en su guardado

> **Épica**: guardado-y-carga (`production/epics/guardado-y-carga.md`)
> **Estado**: Bloqueada (020, 021 y montaje 015; archivos contados el 2027-01-02)
> **Capa**: Base
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: por asignar
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2027-01-02

## Contexto
**Especificación**: `docs/10-sistemas/partida/guardado/especificacion.md` (aprobada), reglas 9 y 23 y «Contenido de `metadatos`»
**ADR**: ADR-0012 (aprobado), D2, D3 y D9; ADR-0029 (aprobado) · **Ensamblado**: Simulation · **APIs de Godot**: ninguna
**Comprobado en el código (2027-01-02)**: nadie rellena `SaveHeader` en producción; los tests lo escriben a mano con valores falsos (`ValleyHash = 0`, `GeneratorVersion = 1`). El hash del valle se calcula en `GeneratedMap`, pero la creación solo pasa el terreno y lo pierde. No hay ningún número de versión del azar.

## Criterios de aceptación
- [ ] CA-H022g-1: una sola operación da, de la misma frontera de paso, cabecera, secciones, hash, registro de órdenes y los datos de la lista (año, estación, día, hora y población). Vale para SimCli y para el juego.
- [ ] CA-H022g-2: la cabecera lleva los valores reales de la partida: semilla, versión del generador, hash del valle, lados, propósitos de azar, hash de `data/`, mods, paso del mundo, subpasos y retardo del agua. En una partida cargada manda el paso guardado.
- [ ] CA-H022g-3: se puede pedir desde otro hilo con la partida en marcha; con el hilo de la simulación ocupado espera a que acabe el paso.
- [ ] CA-H022g-4: guardar no cambia la partida: el hash tras N pasos es el mismo con y sin guardados por medio.
- [ ] CA-H022g-5: el archivo escrito con esto carga con estado `Loaded`, sobre el valle generado.

`[PREGUNTA: aplicada la recomendada: la lista de versiones de esquema va vacía, porque el contenido cargado no las conserva y el hash de data/ ya detecta el cambio]`

## Archivos
Contados sobre el código (2027-01-02), 5 de producción (`src/Simulation/`):
- Session/SessionSave.cs (nuevo)
- Session/GameSession.cs
- Session/SessionValley.cs (entrega el hash del valle)
- World/Terrain/InitialTerrain.cs (lo lleva hasta la partida)
- Randomness/KeyedRandom.cs (número de versión del azar)

Tests: `tests/Simulation.Tests/Session/SessionSaveTests.cs` (nuevo).

## Fuera de alcance
Escribir el archivo (024), el nombre y el identificador de la partida, que los pone el programa (027 y 028).

## Dependencias
- Depende de: 020, 021 y montaje 015 (registro de órdenes en el guardado).
- Desbloquea: 023, 015 y 024.

## Revisión de criterios (qa-tester, 2027-01-02)
Lo que sigue precisa los criterios de arriba y manda donde difiera.
- CA-2: además, versión del azar y de `DetMath` (`DetMath.Version` ya existe), río y sistemas ausentes (021) y marca de terminada. La versión del juego la da quien pide el guardado. En una partida cargada mandan los segundos por paso y el retardo guardados; se prueba con valores distintos de los de `data/`.
- CA-3: con la partida en marcha en su hilo, al pedir el guardado desde otro, cabecera, secciones y hash son del mismo paso terminado, y al cargar da ese hash. Pedido a mitad de un paso, no vuelve hasta que acaba. Se ordena con señales entre hilos, sin reloj.
- CA-4: con semilla fija, el hash tras un día es el mismo con un guardado cada hora de juego que sin ninguno.
- CA-5: y el mismo hash; la petición de carga la da el test (la de producción es de la 023). Etiqueta `Slow` si pasa de 10 s.
- Archivos: son 5 justos; si hace falta otro, se para y se consulta.

## Evidencias
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (Basta el punto del día 1 12:00.)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
