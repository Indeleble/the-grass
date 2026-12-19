# Historia 042: Demoler un muro hecho sin material no crea piedra

> **Épica**: terraformación (congelada: solo defectos con test) · **Estado**: Lista · **Capa**: Funcionalidad · **Tipo**: Lógica · **Estimación**: S
> **Origen**: hallazgo H1 (medio) de `2026-12-19-terraformacion-revision-independiente.md` (r353); la revisión cita `ApplySegmentHandler.cs:165-191, 235-238` y el test `WallDemolitionTests.cs:273`, que da el comportamiento por bueno.
> **Especificación**: `mundo/terraformacion` (aprobada), muros y demolición; Pilar 3, F3 `A_demolido` («el recuperado») · **ADR**: ADR-0001 (aprobado)

## Criterios de aceptación
- [ ] CA-H042-1: en modo de validación, un muro de piedra levantado sin reserva (sin piedra en ningún sitio) y demolido después NO deja piedra en los acopios: se recupera solo lo que el muro tomó (su reserva); sin reserva, nada.
- [ ] CA-H042-2: un muro levantado con piedra reservada la devuelve entera al demolerlo (sin cambio respecto a hoy); conservación: piedra recuperada ≤ piedra tomada, repetir el ciclo no la aumenta.
- [ ] CA-H042-3: el test `WallDemolitionTests.cs:273` se corrige para exigir el comportamiento nuevo; el hash del primer hito no cambia con muros no demolidos.
`[PREGUNTA: aplicada la recomendada: el modo de validación no crea material al demoler; si el usuario prefiere que el modo de validación sí lo cree, se anota junto a la [PREGUNTA] de la 019b y esta historia se descarta]`

## Archivos
Producción: 1 (`src/Simulation/World/Terraforming/ApplySegmentHandler.cs`); tests no cuentan (`WallDemolitionTests`). Recontar contra `main` antes de empezar.

## Dependencias
Depende de: 012b-2, 027 (hechas). Registro: `hallazgos-abiertos.md` (revisión r353).

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (punto del día 1 12:00 y soak corto si el hash cambia)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario. (N/A)
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
