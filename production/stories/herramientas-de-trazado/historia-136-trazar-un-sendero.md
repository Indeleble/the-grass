# Historia 136: Convertir un sendero en camino

> **Épica**: edicion-de-caminos (`production/epics/edicion-de-caminos.md`, aplazada) · **Estado**: Aplazada (y bloqueada, ver abajo) · **Capa**: Presentación · **Tipo**: Lógica
> **Origen**: r417 H4 (Sendero sin historia de pantalla)
> **Especificación**: `docs/10-sistemas/interfaz/herramientas-de-trazado/especificacion.md` (aprobada), reglas 10 y 14 y Casos límite · **ADR**: ADR-0014 (aprobado); ADR-0010 (aprobado)
> **Manifiesto de control**: 2026-12-12b

## Criterios de aceptación
- [ ] CA-H136-1: en Sendero, dos clics sobre senderos añaden al plano un trazo que sigue el desgaste entre ellos, con las reglas de caminos, y se edita como cualquier trazo.
- [ ] CA-H136-2: un clic fuera de un sendero no marca nada y lo dice.
- [ ] CA-H136-3: si los dos puntos no están unidos por desgaste continuo, la propuesta sigue el desgaste donde lo hay, une los huecos con rectos y los señala.

## Qué la bloquea (comprobado en `07349c36`)
1. **En la partida no hay senderos**: `DailyRoadsProcess` no está montado en `src/Simulation/Session/` y todavía no hay colonos que desgasten el suelo.
2. **El desgaste no se publica**: la vista no puede leer `WearLayer`.

Disparador: la historia que monte `roads.daily` con colonos que caminen. Entonces se escribe la publicación del desgaste, se cuentan los archivos (y se parte) y pasa a `Lista`.

## Dependencias
Caminos 014 (hecha, sin montar); las dos de arriba.

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
