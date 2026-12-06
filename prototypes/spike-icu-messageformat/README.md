# spike-icu-messageformat

SPIKE — NO PARA PRODUCCIÓN. Ficha: [`docs/30-investigacion/spike-icu-messageformat.md`](../../docs/30-investigacion/spike-icu-messageformat.md).

Pregunta: ¿sirve MessageFormat 8.0.0 (`jeffijoe/messageformat.net`) para ADR-0027 (D4, D9, D10) en Godot 4.7.2 mono, editor y exportado de Windows? Y: ¿`RemoveTranslation` + `AddTranslation` refresca los controles con clave?

## Contenido
- `godot/`: proyecto Godot 4.7.2 mono (copia del de `spike-traduccion-motor`, base v1.1, sin `Capture.cs`).
  - `SpikeGodot.csproj`: `PackageReference MessageFormat [8.0.0]` (permiso del usuario solo para este prototipo).
  - `NuGet.config`: caché de paquetes en `godot/packages/` (ignorada), para no escribir fuera del worktree.
  - `LibraryChecks.cs`: comprobaciones 1 (datos del ensamblado y del runtime), 2, 3, 4, 5, 6 y 7, sin tipos de Godot.
  - `Validator.cs`: validador de patrones de D4/D9 con la API de la librería (`PatternParser` + subclase de `BaseFormatter` para leer las ramas).
  - `Main.cs`: arranque, modos `checks` y `bench`, y comprobación 9 (`TranslationServer`).
- `scripts/medir.ps1`: la tanda entera (restaurar, compilar, importar, ED `checks` y `bench`, exportar, EXP `checks` y `bench`).
- `resultados/`: salidas en bruto por tanda (`<fecha>-registro.txt` es UTF-16, el resto UTF-8). La de referencia es `2026-12-06-1129-*`.

## Reproducir
Requisitos: Godot 4.7.2 mono en `C:\GameDev\Godot_4.7\Godot_v4.7.2-stable_mono_win64\`, plantillas de exportación 4.7.2.stable.mono instaladas, .NET SDK 8 y acceso a nuget.org.

```
powershell -NoProfile -File "<worktree>\prototypes\spike-icu-messageformat\scripts\medir.ps1"
```

Argumentos del programa (tras `--`): `mode=checks|bench`, `out=<ruta absoluta>`, y en `bench` `warmup=10000 phrases=100000 passes=3`. En `checks` sale con 0 solo si todos los criterios dan PASS (con 8.0.0 sale con 1: `number, integer` y la 9b fallan; ver la ficha).

Se generan y no se versionan: `godot/packages/`, `godot/bin/`, `godot/obj/`, `godot/.godot/`, `godot/SpikeGodot.sln`, `exportado/`.
