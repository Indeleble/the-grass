---
paths:
  - "src/**/*"
  - "tests/**/*"
  - "tools/**/*"
---
# Reglas: código

- TDD: primero un test que falla, escrito desde los criterios de aceptación (`pruebas.md` y la historia). Se ejecuta y se comprueba que falla por la razón esperada. Después, la implementación mínima y el refactor con los tests en verde. El informe de la historia muestra el fallo inicial y el verde final.
- El test va en un commit anterior al de la implementación. Los refactors van en commits aparte de los cambios funcionales.
- Código limpio según "Calidad de código" de `CLAUDE.md`. Umbrales orientativos (confirmados por el usuario, 2026-12-05): métodos de hasta unas 30 líneas, clases de hasta unas 300, complejidad ciclomática 10 como máximo y no más de 4 parámetros. Una excepción se justifica en la revisión (`/revisar-codigo`).
- Sin números de diseño en el código: van a `data/`.
- En los bucles calientes de la simulación se admite código menos elegante si lleva un comentario con el porqué y una medición.
- Un prototipo no se copia a `src/`: se reescribe con TDD.
- Build sin warnings: `TreatWarningsAsErrors`, `Nullable` activado y `dotnet format --verify-no-changes`.
