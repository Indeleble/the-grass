# Historia 010d-2: Pasarela: reservar la madera y editarla

> **Épica**: pasarelas (`production/epics/pasarelas.md`) · **MVP**: no
> **Estado**: Bloqueada (después del MVP: espera a la reserva de recursos en la partida y a la 010d-1; sin archivos contados)
> **Capa**: Funcionalidad · **Tipo**: Integración · **Estimación**: M
> **Origen**: [010d](historia-010d-pasarela-al-construir.md), partida el 2026-12-25.

## Criterios de aceptación
- [ ] TD-502: `BuildRoadHandler.Apply` reserva toda la madera de la pasarela o rechaza. Test antes.
- [ ] CA-H010d-R1 (m7): mover un nodo de una pasarela terminada no la sustituye como a un camino (`EditRoadHandlers.cs:106-108`, `180-199`), coherente con `CanEnd` (`:385-390`). Test antes.
- [ ] CA-H010d-R2 (m9): el extremo de una pasarela con límite (`FixedGradeProfile.cs:131-138`) no deja con la cota vieja el `adjusted_height` que otro tramo anotó para un nodo compartido. Test antes.

## Archivos
Por contar al desbloquearse (más de 5 obliga a partir).

## Dependencias
010d-1; recursos y reservas en la partida.

## Evidencias
**Exigido**: test xUnit antes que la implementación.
**Fallo inicial** (lo rellena /dev-story):
**Verde final** (lo rellena /dev-story):

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
