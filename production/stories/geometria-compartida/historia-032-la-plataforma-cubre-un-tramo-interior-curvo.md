# Historia 032: La plataforma de una unión compuesta cubre un tramo interior curvo o quebrado

> **Épica**: geometria-compartida · **Estado**: Lista (2026-12-26; contar archivos al repartir) · **Capa**: Núcleo · **Tipo**: Lógica · **Estimación**: M

## Contexto
ADR-0016, TD-242. La calle entre nodos fundidos se cubre en línea recta; si el tramo interior es curvo o tiene un quiebro, parte puede quedar fuera de la plataforma. Disparador cumplido: el evaluador de caminos ya existe.

## Criterios de aceptación
- [ ] CA-G032-1: en una unión compuesta cuyo tramo interior es un arco o una línea quebrada, la plataforma cubre toda su banda (mismo tipo de barrido que `FusedJunctionCoverTests`: no falta suelo y no sobra plataforma).
- [ ] CA-G032-2 (guarda): con tramo interior recto la plataforma no cambia.

## Archivos (previstos)
- src/Simulation/Geometry/CompoundJunction.cs
- src/Simulation/Geometry/LooseEnds.cs (añadir las bandas de los tramos interiores al contorno)

## Dependencias
Después de la 031.

## Definición de hecho
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones.
- [ ] /revisar-codigo aprobado.
