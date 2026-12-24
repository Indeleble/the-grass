# Historia 034b: Publicación de la foto de H, capa dispersa, hash y guardado

> **Épica**: hidrologia (`production/epics/hidrologia.md`)
> **Estado**: Bloqueada (por la 033a)
> **Capa**: Núcleo
> **Tipo**: Integración
> **Estimación**: M
> **Rama**: historia/hidrologia-034b-publicacion-de-la-foto
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
Parte de la [034](historia-034-foto-de-la-humedad.md).
**Condición previa: permiso del usuario** (`src/Simulation/Water/`).
**Especificación**: `docs/10-sistemas/agua/hidrologia/especificacion.md` (aprobado), F0
**Pruebas**: criterios de ADR-0013 (D2, D8)
**Requisitos**: TR-agua-005, TR-agua-017
**ADR**: ADR-0013 (aprobado), D2, D8, D10; ADR-0010 (aprobado), D5
**Resumen del ADR**: una vez al día, pedida en el paso p − R_h, llega la foto de H; la leen por referencia suelo, vegetación y cultivos en el cierre y es el mismo objeto que se publica como capa Humedad. Los aportes posteriores van en una capa dispersa que es estado.
**Versión del ADR**: 2026-12-01
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] La foto se pide en p − R_h, tiene ese paso de origen y el cierre de p la usa; un doble de solver que la entrega tarde no cambia el hash (se espera).
- [ ] Ningún consumidor recibe una foto de otro paso ni el estado vivo del solver.
- [ ] La vista de riego es foto más aportes al suelo posteriores; la capa dispersa entra en el hash y en el guardado y se vacía al llegar la foto siguiente.
- [ ] La capa diaria publicada es el mismo objeto que leen los sistemas, sin copia.
- [ ] Las sumas de percolación por trozo llegan con la foto (ADR-0013 D2, D6) y el cierre de la 033a las lee de ahí; el hash de un año de prueba no cambia respecto a leerlas del solver.
- [ ] La foto y su paso de origen entran en el hash y en el guardado (ADR-0013 D10); guardar entre la petición y el cierre, cargar y seguir da el mismo hash.
- [ ] Con un solver sin humedad (GPU hasta la 039c) no se pide ninguna foto, no se publica la capa Humedad y el hash es el de antes de esta historia.

## Notas de implementación
- Manifiesto 2026-12-12b (ADR-0029 D7): hoy la raíz da a los estados por celda el neutro `AbsentCellMoisture` y publica `soil_moisture` entre los sistemas ausentes. Esta historia entrega la foto publicada; cambiar ese puerto por uno que la lea no está en sus criterios. Si al implementarla cabe sin tocar otro archivo de producción se hace con su test; si no, se anota en el informe para la principal.

## Presupuesto de rendimiento
`[PREGUNTA: aplicada la recomendada: publicar la foto ≤ 1 ms (es una referencia, sin copia por celda); la capa dispersa cuesta en proporción a las celdas con aportes, nunca un recorrido del mapa por paso. Valor propuesto para data/water/core/core.jsonc como moisture_publish_budget_ms = 1; se anota en Evidencias, la clave no se añade hasta que algo la lea.]`

## Fuera de alcance
- La capa Humedad en pantalla. La lectura asíncrona de GPU (039b). El puerto y la foto de la gemela (034a).

## Archivos
- src/Simulation/Water/WaterSimulation.cs
- src/Simulation/Water/WaterPublication.cs
- src/Simulation/Water/WaterStateHashing.cs
- src/Simulation/Water/WaterSaving.cs
- src/Simulation/Water/SoilDayClose.cs
- Test: tests/Simulation.Tests/Water/HumidityPublicationTests.cs (nuevo)

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Integración · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 024 (aportes al suelo, para la vista de riego), 033b, 034a; publicacion-a-la-vista 004.
- Desbloquea: 039b; caminos 015 (deja de usar su doble).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
