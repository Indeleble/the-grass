<!-- SPIKE — NO PARA PRODUCCIÓN / Pregunta: ¿se cumplen en Godot 4.7.2 mono las comprobaciones de ADR-0027? / Fecha: 2026-12-06 -->
# spike-traduccion-motor

Prototipo desechable (nunca entra en `src/`). Ficha y conclusiones: `docs/30-investigacion/spike-traduccion-motor.md`. Base de spikes v1.1, parte `godot` (`BASE-VERSION.txt`); se quitaron `TerrainView.cs` y `OrbitCamera.cs`.

## Qué hay
| Ruta | Qué es |
|---|---|
| `godot/Main.cs` | Escena `Control` con un `Label` y un `Button` cuyo `Text` es una clave, sus referencias literales sin traducción automática, y las comprobaciones 1, 2, 3, 4, 5 y 7. Modos `checks` y `capture` |
| `godot/export_presets.cfg` | Preset «Windows Desktop» (release x86_64, sin `rcedit`), copiado de `spike-mods` |
| `externo/external_es.po` | PO fuera de `res://` para la comprobación 4 |
| `scripts/medir.ps1` | Toda la tanda en una ejecución: build, import, `checks` ×3 y captura con el binario del editor, exportación, `checks` y captura del exportado |
| `resultados/` | Salidas en bruto: `<fecha>-registro.txt` (UTF-16, comandos y códigos de salida), `*-checks-*.txt`, capturas PNG |

`exportado/`, `bin/`, `obj/`, `.godot/` y el `.sln` se generan y no se versionan.

## Reproducir
Requisitos: .NET SDK 8, Godot 4.7.2 mono en `C:\GameDev\Godot_4.7\…` y las plantillas de exportación `4.7.2.stable.mono` en `%APPDATA%\Godot\export_templates\` (instaladas por `spike-mods`).

```
powershell -NoProfile -File "C:\GameDev\The Grass\.claude\worktrees\spike-traduccion\prototypes\spike-traduccion-motor\scripts\medir.ps1"
```
(o la ruta equivalente del checkout en que esté). Abre dos ventanas breves para las capturas. Cada fichero `*-checks-*.txt` acaba en `# end allPass=True|False`; el proceso sale con 0 si todo es PASS.

A mano, una sola comprobación:
```
dotnet build godot\SpikeGodot.csproj
<godot>_console.exe --headless --path godot -- mode=checks extpo=<ruta absoluta de externo\external_es.po> out=<ruta absoluta del log>
<godot>_console.exe --path godot -- mode=capture capture=<prefijo absoluto de los PNG>
```
