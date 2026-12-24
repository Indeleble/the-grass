# Historia 032: La orilla reverdece en pantalla

> **Épica**: vegetacion (`production/epics/vegetacion.md`)
> **Estado**: Bloqueada — espera a la 031
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/vegetacion-032-la-orilla-reverdece
> **Versión del manifiesto**: 2026-12-12b
> **Última actualización**: 2026-12-24

## Contexto
**Especificación**: `docs/10-sistemas/ecologia/vegetacion/especificacion.md` (estado: aprobado), «Requisitos visuales»; «Fantasía del jugador»
**Pruebas**: `docs/10-sistemas/ecologia/vegetacion/pruebas.md` (estado: borrador), CA-41 (hierba)
**Requisitos**: TR-veg-007
**ADR**: [ADR-0017](../../../docs/40-decisiones/adr-0017-render-del-terreno.md) — terreno en pantalla (estado: aprobado)
**Resumen del ADR**: 0017: el verde de la hierba es un canal de pintura del terreno con cuota y tope propios, repartido en fotogramas (D3, R21).
**Versión del ADR**: 0017 = 2026-12-07 (nota 2026-12-16)
**Ensamblado**: Game
**APIs de Godot**: Las de ADR-0017 D3 (a verificar en la historia)
**Reglas del manifiesto (esta capa)**:
- Obligatorio: la vista solo lee lo publicado.
- Prohibido: decidir nada de la simulación o usar azar propio.
- Límite: ≤ 5 archivos de producción.

## Criterios de aceptación
- [ ] Donde hay hierba, el suelo se ve verde sobre el color de su sustrato, más cuanto mayor es h; sin hierba se ve como hoy.
- [ ] La franja de 2 a 4 m junto a una zanja con agua se distingue con la cámara a la altura normal de juego, sin dientes de sierra.
- [ ] La hierba se distingue también en gris, por la textura y no solo por el color.
- [ ] Los colores están en `data/`. Captura de antes y después de llegar el agua, revisada por el usuario.
- [ ] Rendimiento: sin impacto esperado que no mida ya un criterio de arriba.

## Notas de implementación
- `godot-shaders-specialist` revisa antes de `Implementada`.
- Hierba con volumen (briznas): después del MVP.

## Fuera de alcance
- Lo que la épica lista en «Después del MVP».

## Archivos
- src/Game/Terrain/terrain_surface.gdshader
- src/Game/Terrain/Terrain3DView.cs
- src/Game/Terrain/GreeneryTextures.cs (nuevo)
- src/Game/Valley/ValleyView.cs

## Casos de prueba
Preparación: partida con la semilla de prueba y la escena de los criterios. Qué mirar y condición de paso: cada criterio, en captura.

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime en `production/informes/evidencias/vegetacion-032/` y revisión del usuario anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: 031; para verlo en el juego, hidrología 039c.
- Desbloquea: ninguna.
- Conflictos: En serie con render 023b-2 y 023c y con r747 (`ValleyView.cs`).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
