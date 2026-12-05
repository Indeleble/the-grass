---
paths:
  - "production/**/*"
---
# Reglas: producción

- Cada historia enlaza a la especificación aprobada y a los ADRs aprobados que la afectan. Sin esos enlaces, no se empieza. Un enlace a un ADR `sustituido` bloquea la historia.
- Una historia por rama. Los criterios de aceptación son comprobables.
- La "Definición de hecho" de `CLAUDE.md` se copia en cada historia.
- Si una historia toca más de 6 archivos (los de test no cuentan) o se sale de su alcance: se para y se consulta.
- Los informes van en `production/informes/<tipo>/` con la fecha en formato ISO en el nombre.
