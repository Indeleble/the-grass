# Historia 028: El reloj y el selector cambian sus textos al cambiar de idioma

> **Épica**: textos-traducibles · **Estado**: En curso · **Capa**: Presentación · **Tipo**: Integración · **Estimación**: S
> **Origen**: tanda A15 de `triaje-deuda-y-errores-2026-12-24.md` (S5; r295-11, r322-15). **Paga**: sin TD (hallazgos)
> **Especificación**: `docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md` (aprobada), cambio de idioma · **ADR**: ADR-0027 (aprobado)
> **Cambia la simulación**: no. **Visible**: sí.

## Defectos comprobados en el código
- `Game/Valley/ClockTextGate.cs` (`TextToShow`) solo compone si cambia la lectura del reloj: tras cambiar de idioma (con el juego en pausa, indefinidamente) devuelve `null`.
- `Game/Tools/ToolSelectorBar.cs` (`Attach`) pone los textos una sola vez; no escucha `ITextCatalogue.LanguageChanged`.

## Criterios de aceptación
- [ ] CA-H028-1: con la misma lectura, tras `LanguageChanged` la puerta del reloj devuelve el texto en el idioma nuevo. Hoy falla: `null`.
- [ ] CA-H028-2: sin cambio de lectura ni de idioma sigue devolviendo `null`.
- [ ] CA-H028-3: los botones y la marca «pendiente» del selector cambian al cambiar de idioma. Sin test (nodo de Godot): captura en los dos idiomas.

## Archivos (2)
`Game/Valley/ClockTextGate.cs` (enlazado en `Presentation.Tests`), `Game/Tools/ToolSelectorBar.cs`. `ClockLabel.cs`, de la lista del triaje, no cambia.

## Dependencias
Ninguna: la 027 (A14) no toca estos archivos.

## Evidencias
**Fallo inicial** (`dotnet test tests/Presentation.Tests --filter "FullyQualifiedName~ClockTextGate"`; 2 fallan, 9 pasan):
```
ClockTextGateTests.AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne(before: "en", after: "es") [FAIL]
  Assert.Equal() Failure: Strings differ
  Expected: "Día 1, Primavera · 06:00\nEn pausa"
  Actual:   null
ClockTextGateTests.AfterTheLanguageChanges_TheTextIsGivenAgainInTheNewOne(before: "es", after: "en") [FAIL]
  Expected: "Day 1, Spring · 06:00\nPaused"
  Actual:   null
```

## Definición de hecho (copiada de CLAUDE.md)
- [ ] Build sin warnings y tests en verde. El historial de la rama muestra el test antes que la implementación.
- [ ] Si cambia la simulación: /soak-test con semilla fija sin regresiones. (N/A)
- [ ] Si cambia lo visible: captura con godot-mcp-runtime y revisión por el usuario.
- [ ] /revisar-codigo aprobado y revisión independiente previa a la integración.
