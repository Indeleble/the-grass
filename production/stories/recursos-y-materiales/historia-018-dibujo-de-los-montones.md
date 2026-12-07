# Historia 018: Dibujo de los montones en `Game`

> **Épica**: recursos-y-materiales (`production/epics/recursos-y-materiales.md`); pasará a la épica de render de instancias cuando exista
> **Estado**: Bloqueada — historia 017 sin hacer; `InstanceBatcher` y el catálogo de aspectos (ADR-0018 D1 y D9) no tienen historia (épica de render de instancias sin crear)
> **Capa**: Presentación
> **Tipo**: Visual
> **Estimación**: M
> **Rama**: historia/recursos-y-materiales-018-dibujo-de-los-montones
> **Versión del manifiesto**: 2026-12-07
> **Última actualización**: —

## Contexto
**Especificación**: `docs/10-sistemas/produccion/recursos-y-materiales/especificacion.md` (estado: aprobado), «Requisitos visuales y sonoros»
**Pruebas**: `docs/10-sistemas/produccion/recursos-y-materiales/pruebas.md`, CA-29; criterios de validación 5 y 9 de ADR-0018
**Requisitos**: TR-recur-007
**ADR**: ADR-0018 (estado: aprobado), D1, D4, D9 y D10
**Resumen del ADR**: `Game` solo sube búferes de lotes (`MultiMesh` por `RenderingServer`); el aspecto de cada recurso se enlaza desde datos de presentación validados; un aspecto ausente se sustituye por uno de reserva sin fallar la carga.
**Versión del ADR**: 2026-12-07
**Ensamblado**: Game
**APIs de Godot**: `RenderingServer`, `MultiMesh` — verificar con Context7 contra Godot 4.7 antes de usarlas
**Reglas del manifiesto (esta capa)**:
- Obligatorio: instancias por `RenderingServer` en bloques, con tope de reconstrucciones por fotograma; AABB propio.
- Prohibido: un nodo por montón.
- Límite: CPU del motor para instancias ≤ 1,5 ms p99.

## Criterios de aceptación
- [ ] CA-29 (captura, revisión del usuario): montones de madera, leña, residuo vegetal, piedra y tierra (limo y grava) de 0,5, 5 y 20 m³, y uno mixto de madera y piedra, desde la cámara normal: se identifica cada recurso y sustrato, el cono de tierra tiene el color del terreno, se ven tres tamaños y el mixto muestra dos pilas.
- [ ] CA-REC018-2: con 500 montones nuevos de golpe, la CPU del motor al dibujar no pasa de 1,5 ms p99 (medida anotada).
- [ ] CA-REC018-3: un recurso sin aspecto da un diagnóstico y se ve con la malla de reserva.

## Notas de implementación
- Mallas greybox. Sin sombra en los montones pequeños (D10).
- La carpeta de `data/` del catálogo de aspectos la decide el usuario (ADR-0018 D9).

## Fuera de alcance
- Pilas de almacenamiento, acopios e iconos.

## Archivos
- src/Game/Instances/PileBatches.cs
- (los de datos del catálogo de aspectos se fijan con la épica de render de instancias)

## Casos de prueba
N/A — implementar contra los criterios de aceptación

## Evidencias
**Tipo**: Visual · **Exigido**: captura con godot-mcp-runtime y revisión del usuario; medida de CPU anotada.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/recursos-y-materiales/historia-017-instancias-de-los-montones.md; lotes y catálogo de aspectos (épica de render de instancias, sin crear)
- Desbloquea: Ninguna

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
