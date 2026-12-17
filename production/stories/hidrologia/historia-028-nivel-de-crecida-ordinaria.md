# Historia 028: Nivel de crecida ordinaria

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (prerrequisito: no existe el cálculo estacionario por celda)
> **Capa**: Núcleo
> **Tipo**: Lógica
> **Estimación**: M
> **Rama**: historia/hidrologia-028-nivel-de-crecida
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-17

## Contexto
**Condición previa: concedido** (`src/Simulation/Water/`; permiso del usuario, D128, 2026-12-17, «doy permisos»).
**Prerrequisito sin resolver:** un algoritmo que dé la superficie estacionaria **por celda**. No existe en el código (comprobado el 2026-12-17: `ChannelSteadyDepth` da una profundidad para todo el río) y esta ficha no lo define. Hace falta decidirlo y darle su historia antes de empezar esta.
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), regla 14 y F6
**Pruebas**: `pruebas.md` (en borrador), CA-18a, CA-18f (CA-18c es de integración con generación)
**Requisitos**: TR-agua-010
**ADR**: ADR-0001 — Método del agua (aprobado), D12; ADR-0009 D13
**Resumen del ADR**: se calcula una vez, al terminar el asentamiento, sobre una copia; cómo llegar al régimen estacionario en los 60 s es del ADR.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna (solo Simulation)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: sobre una copia del estado.
- Prohibido: guardarlo, meterlo en el hash o mostrarlo.
- Límite: dentro del presupuesto de generación.

## Criterios de aceptación
- [ ] CA-18a (oráculo: Manning por tramo). **Tramo**, en esta ficha: la secuencia máxima de secciones consecutivas de la línea central del cauce con la misma anchura y la misma pendiente del fondo (no es el tramo de acuífero de `longitud_zona_acuifero_m`). GIVEN un valle a mano asentado con un cauce recto rectangular de dos tramos, ambos con pendiente 0,005, uno de 4 m de ancho y otro de 8 m, `n_manning_asentamiento` 0,035 y un caudal de pico de año normal de 1 m³/s, sin tormentas WHEN se calcula el nivel THEN cada celda del mapa estático del agua tiene nivel, y en las celdas del centro de cada tramo (lejos de los extremos y del cambio de anchura, donde hay remanso) `nivel − cota del fondo` es la profundidad de Manning de ese tramo, calculada en el test con sección rectangular: unos 0,302 m en el primero (± 10 %) y unos 0,192 m en el segundo (± 10 %). Una profundidad única para todo el río no puede cumplir los dos. El estado asentado no cambia: es idéntico al de una ejecución en la que no se calcula el nivel.
- `[PREGUNTA: aplicada la recomendada — tolerancia del ± 10 % de la profundidad de Manning de cada tramo (en el segundo, ± 0,019 m, muy por debajo de los 0,11 m que separan los dos); el ε_h = 1e-6 m de pruebas.md no sirve para un régimen calculado por iteración. CA-18a en pruebas.md no tiene oráculo: se propone a la principal]`.
- [ ] CA-18f: sustituir el nivel por otro valor no cambia el guardado ni el hash.
- [ ] Devuelve el nivel de la celda de cauce más cercana al punto de inicio, para la garantía de generación.

## Notas de implementación
- `[confirmada por el usuario, 2026-12-16]` El régimen estacionario se calcula con el mismo método no explícito de la historia 009 y el caudal de pico.
- Comprobado en el código (2026-12-16): `ChannelSteadyDepth.Metres` devuelve hoy **una sola profundidad para todo el río** (trata el cauce entero como un tramo: anchura media y pendiente media) y `WaterSettlingStart` la usa como punto de partida. CA-18a pide nivel **por celda**: esa profundidad no vale como resultado, a lo sumo como estado inicial de una iteración.
- El método de la 009 (la nota confirmada de arriba) es esa profundidad única más el llenado de depresiones: **por sí solo no da el resultado por celda**. Qué lo da (iterar el solver sobre la copia, Manning por tramo u otro) es el prerrequisito de arriba: no se elige en `/dev-story`. Los archivos de abajo se recuentan cuando esté decidido.

## Fuera de alcance
- La comprobación sobre semillas (CA-18c, con generación).

## Archivos
- src/Simulation/Water/OrdinaryFloodLevel.cs
- src/Simulation/Water/ChannelSteadyDepth.cs
- tests/Simulation.Tests/Water/OrdinaryFloodLevelTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/hidrologia/historia-009-asentamiento-no-explicito.md; historia-010-bucle-de-asentamiento.md; historia-012-caudal-de-entrada-y-pico.md; historia-013-entrada-y-salida-por-los-bordes.md
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
