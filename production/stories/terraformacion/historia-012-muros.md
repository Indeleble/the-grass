# Historia 012: Muros de contención como entidad

> **Épica**: terraformacion (`production/epics/terraformacion.md`)
> **Estado**: Lista (permisos de la historia 001)
> **Capa**: Funcionalidad
> **Tipo**: Lógica
> **Estimación**: L
> **Rama**: historia/terraformacion-012-muros
> **Versión del manifiesto**: 2026-12-08b
> **Última actualización**: 2026-12-12

## Contexto
**Condición previa**: permisos de la historia 001.
**Especificación**: `docs/10-sistemas/mundo/terraformacion/especificacion.md` (estado: aprobado), regla 9
**Pruebas**: `docs/10-sistemas/mundo/terraformacion/pruebas.md` (estado: borrador): CA-28, CA-48, CA-51, CA-57, CA-72
**Requisitos**: TR-terra-002
**ADR**: ADR-0008 (estado: aprobado), D4 y D9; ADR-0006 (estado: aprobado)
**Resumen del ADR**: el muro es una entidad con segmentos por celda y sube la cota efectiva que ve el agua.
**Versión del ADR**: ver cabecera de cada ADR
**Ensamblado**: Simulation
**APIs de Godot**: Ninguna
**Reglas del manifiesto (esta capa)**:
- Obligatorio: material todo o nada, en el orden de fuentes de la regla 9.
- Prohibido: deterioro (fuera del MVP).
- Límite: `max_wall_height_m`.

## Criterios de aceptación
- [ ] CA-28: el muro va antes que los tramos que tocan su línea.
- [ ] CA-48: apoyo de muro: casos (a)–(e), con `wall_without_support` y sus excepciones.
- [ ] CA-51: el exceso sobre la altura máxima lleva talud dentro del área en un relleno.
- [ ] CA-57: la reserva de madera toma acopios y existencias.
- [ ] CA-72: un muro cuya altura pasa de 1 m a 2 m a lo largo de 10 celdas tiene, por segmento de una celda, su cota de base y de coronación, y su huella son esas celdas.

## Notas
- D36 (2026-12-13): un muro sin piedra **no frena los cortes** que la producen (excepción de la regla 3 del orden).
- D37 (2026-12-13): la rejilla nunca se ve. Los segmentos por celda (CA-72) son de la simulación; lo que se dibuje del muro sigue la forma que dibujó el jugador (terraformación, CA-98).

## Fuera de alcance
- Retirada de muros al cancelar (015); paredes de roca (013); demolición (012b).

## Archivos
- src/Simulation/World/Terraforming/Walls.cs
- src/Simulation/World/Terraforming/WallSupport.cs
- tests/Simulation.Tests/World/Terraforming/WallTests.cs

## Casos de prueba
N/A — implementar contra los criterios de aceptación.

## Evidencias
**Tipo**: Lógica · **Exigido**: test xUnit escrito antes que la implementación y en verde.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Dependencias
- Depende de: production/stories/terraformacion/historia-011-reservas-de-tierra.md y production/stories/rejilla-del-terreno/historia-007-cota-efectiva.md
- Desbloquea: historias 012b, 015, 019 y 020 de esta épica

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado.
