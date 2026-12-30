# Historia 157: Demoler un muro al instante: la orden y la marca (primera parte)

> **Épica**: herramientas-de-trazado (`production/epics/herramientas-de-trazado.md`) · **MVP**: sí
> **Estado**: En curso · **Rama**: sesion/r1150-demoler-muro
> **Capa**: Presentación · **Tipo**: Integración · **Estimación**: M
> **Origen**: decisión del usuario, 2026-12-28; sale de la parte «demoler» de la herramientas 005 (CA-92).
> **Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (aprobada); `interfaz/herramientas-de-trazado` (aprobada) · **ADR**: ADR-0016 D2 (aprobado)
> **Última actualización**: 2026-12-30

## Partición (2026-12-30)
Contada contra el código, la historia entera pasa de 5 archivos (publicación, lógica de la marca, textos, entrada de Editar, confirmación, dibujo de la marca y montaje). Se parte:
- **157 (esta):** el muro publicado dice cuál es, y la lógica de señalar, marcar, confirmar y devolver la orden. Sin Godot.
- **157-2:** conectarla a Editar, dibujar la marca, el diálogo y las capturas. **Hasta que se haga, el jugador todavía no puede demoler desde el juego.**

## Criterios de aceptación
- [ ] Señalar un muro construido lo marca, y confirmar envía `terraforming.demolish_wall` del muro entero (lógica; la tecla y la marca visible, en 157-2). Test antes.
- [ ] En la partida, el muro desaparece sin colonos, en el paso siguiente, con el terreno como estaba.
- [ ] No crea piedra ni madera (el muro no consumió material; terraformación 042).
- [ ] Un muro sin terminar se rechaza con su motivo, en inglés y español.
- [ ] Guardar, cargar y continuar da el mismo hash.
- [ ] Demoler por trozos, subir, bajar y recortar quedan fuera (herramientas 005, terraformación 030-033).

La malla del muro que desaparece y el agua retenida que baja se comprueban a la vista en 157-2.

## Archivos
- src/Simulation/World/Terraforming/WallSupport.cs
- src/Presentation/Tools/WallDemolitionController.cs (nuevo)
- src/Presentation/View/RoadFieldTile.cs
- data/locale/en/tools.po
- data/locale/es/tools.po

## Dependencias
Terraformación 012b (hecha) y herramientas 088d4b. Comparte la herramienta de borrar con caminos 040.

## Evidencias
**Fallo inicial** (con las firmas puestas y sin comportamiento):
- `dotnet test tests/Simulation.Tests --filter "FullyQualifiedName~WallDemolitionSessionTests" -m:1` → 3 fallan de 3: `Assert.NotEqual() Failure: Values are equal · Expected: Not WallId { Value = 0 } · Actual: WallId { Value = 0 }` (`ThePublishedSections_SayWhichWallTheyAreOf`) y `Command 'terraforming.demolish_wall' is malformed: it has no wall` (los otros dos).
- `dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~WallDemolitionControllerTests" -m:1` → 14 fallan de 14: `System.NotImplementedException`.

## Definición de hecho (copiada de CLAUDE.md)
- Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
