# Historia 033: Recortar y ampliar un muro

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (tras 031 y 036)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: M
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-14

## Contexto
**Origen**: decisiones D75, D82, D85, D86, D93 y D97; I5 de la revisión del 2026-12-14.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), reglas 9 (demoler), 9a y 9b
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-108, CA-109, CA-110 (ampliar), CA-119, CA-122 (ampliar), CA-123
**Requisitos**: TR-terra-002
**ADR**: ADR-0003, ADR-0006, ADR-0008 (aprobados)
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna

## Criterios de aceptación
- [ ] CA-108: recortar 3 celdas de un extremo deja 7 y devuelve su material; en llano y con desnivel; solo si el talud descalza lo que queda (corta bajo su base, D94 y D111), `wall_without_support`. Se hace con `terraforming.demolish_wall`, que ya lo cubre (con el talud simétrico de la 028): aquí solo el test.
- [ ] CA-109: ampliar 4 celdas por un extremo deja un solo muro, mismo material y orientación; cada segmento nuevo mide lo que el del extremo del que sale; paga solo las 4. Sin salir de un extremo ni del borde de un hueco, volviendo sobre el muro o pisando otro, se rechaza. Torcer es de la [038](historia-038-ampliar-torciendo.md): aquí todavía se rechaza.
- [ ] CA-123: ampliar desde el borde de un hueco hasta cerrarlo es construible; un segmento nuevo de más del máximo da `wall_too_high` (sin talud encima: no hay área).
- [ ] CA-110: con el encargo del muro sin terminar, ampliar se rechaza.
- [ ] CA-119: un muro de coronación plana sigue plano al subirlo (030-2b) y al ampliarlo; una celda nueva con la base a su cota o por encima no lleva segmento.
- [ ] CA-122 (ampliar): cancelada a medias, los segmentos nuevos terminados se quedan y lo reservado vuelve como en la 031.
- [ ] La huella de la ampliación incluye las celdas nuevas y las del extremo del que sale (CA-121).

## Notas de implementación
- La orientación es la del muro (`Facing`, tras la 027); la línea nueva sigue esa dirección.
- La tierra natural más alta que la coronación nueva se admite tal cual (D97).

## Archivos
- src/Simulation/World/Terraforming/EditWall.cs
- src/Simulation/World/Terraforming/EditWallCodec.cs
- src/Simulation/World/Terraforming/WallEditing.cs
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/ApplySegmentHandler.cs
- tests/Simulation.Tests/World/Terraforming/WallEditingTests.cs

## Evidencias
**Exigido**: test xUnit escrito antes y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-030-2b-terminar-la-subida.md, production/stories/terraformacion/historia-031-cancelar-la-edicion-de-un-muro.md, production/stories/terraformacion/historia-036-coronacion-del-muro-libre.md. No va a la vez que la 032-1 ni la 032-2.
- Desbloquea: 035, 038-1

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
