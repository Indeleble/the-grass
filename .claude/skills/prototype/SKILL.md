---
name: prototype
description: "Prototipo desechable que responde a una pregunta de diseño o de sensación de juego (¿es divertido?, ¿se entiende?), en Godot C# o en papel. Hipótesis falsable, alcance de una mecánica, como mucho un día, informe y veredicto PROCEED / PIVOT / KILL. Nunca entra en src/. Las preguntas técnicas (¿rinde?, ¿qué ECS?) son de /spike."
argument-hint: "[qué probar] [--papel]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion, Bash(dotnet build *), Bash(git status*), Bash(git log *), Bash(powershell -NoProfile -File *nuevo-spike.ps1*), Bash(powershell -NoProfile -File *instalar-terrain3d.ps1*), Bash(C:/GameDev/Godot_4.7/Godot_v4.7.2-stable_mono_win64/Godot_v4.7.2-stable_mono_win64_console.exe *)
model: sonnet
---

# Prototype

Adaptada de Game Studios. Se quitan la ruta web (one-shot, `config.js`, capturas con navegador, "hacerlo crecer" hasta proyecto), `project.yaml`, la revisión del creative-director como puerta y el modo spike. Queda la ruta de motor y la de papel.

**Reparto con `/spike`** (propia, paquete §3):
- `/prototype` → pregunta de **diseño**: si una mecánica funciona para el jugador. Termina en PROCEED / PIVOT / KILL y, si procede, en `/quick-design` o `/design-system`.
- `/spike` → pregunta **técnica**: rendimiento, determinismo, elección de ECS (paquete §10), Terrain3D (R-06). Termina en un ADR.
Si la pregunta es técnica, dilo, remite a `/spike` y para.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/codigo.md`.
- **Un prototipo no entra en `src/`**, ni se copia ni se refactoriza hacia allí: si sale PROCEED, el código de producción se escribe de cero con TDD (`CLAUDE.md`, Calidad de código). El prototipo tampoco referencia `src/`: copia lo que necesite.
- Exento de TDD y de las reglas de calidad, solo dentro de su carpeta.
- Carpeta: `prototypes/<slug>/`, con el índice en `prototypes/indice.md` (aprobado por el usuario el 2026-11-19; amplía §7 del paquete).
- Antes de crear la carpeta y antes de escribir el informe: "¿Puedo…?".

## 1. La pregunta
1. Busca `prototypes/*/NOTA-PIVOT.md` del mismo concepto: si existe, parte de su hipótesis revisada y dilo.
2. Formula la **hipótesis falsable**: "Si el jugador hace X, sentirá Y; lo sabremos si observamos Z (medible)". "¿Es divertido?" no vale. Si la idea es demasiado vaga para formularla, pide al usuario que la concrete y para.
3. **El supuesto más arriesgado**: es lo primero que prueba el prototipo, no lo más fácil.
4. Contexto: lee lo que exista y aplique (`docs/00-vision/descripcion-del-juego.md`, pilares, la especificación del subsistema). Solo lectura.

## 2. Ruta
- **Godot C#** (por defecto): un proyecto Godot propio dentro de `prototypes/<slug>/`, con su `project.godot`, su `.csproj` (`Godot.NET.Sdk` de la versión de `docs/90-referencias/godot/version.md`) y su propio `Directory.Build.props` que **no** importe el de la raíz, para no heredar `TreatWarningsAsErrors` ni los analizadores. No se añade a la solución.
- **Papel** (`--papel`, o si la pregunta es de reglas y no de sensación): `reglas.md` y `partida.md` (una partida completa narrada paso a paso, con tiradas y decisiones).

## 3. Plan (antes de construir)
3 a 5 puntos: hipótesis, supuesto arriesgado y cómo se prueba primero, lo mínimo imprescindible, y **lo que se corta** (menús, guardado, manejo de errores, arte, arquitectura).
Una sola mecánica. Tope: **un día** de trabajo. Si crece, se recorta la pregunta.
Pide OK al plan.

## 4. Construir
**Antes de construir** lee `prototypes/catalogo.md` y, si el prototipo es de Godot, arranca con `prototypes/base/scripts/nuevo-spike.ps1 -Slug <slug> -Partes godot` (o las partes que necesite): **copia** la plantilla Godot de la base (terreno de altura, cámara orbital, captura, ejecución sin pantalla), nunca la referencia en vivo.
- El informe anota la **versión de la base** copiada (`BASE-VERSION.txt`).
- Un prototipo no modifica `prototypes/base/`: si mejora una pieza, lo propone en su informe para que la principal la promocione (versión nueva en `prototypes/base/CAMBIOS.md`).
- No se usa como entrada una carga de prueba que el propio prototipo mide.

Cada archivo empieza con, en la sintaxis de comentario de su lenguaje (`//` en C#, `#` en `.gd`/`.cfg`, `<!-- -->` en Markdown; JSON y archivos generados por Godot quedan exentos):
```
PROTOTIPO — NO PARA PRODUCCIÓN
Pregunta: <hipótesis>
Fecha: <fecha>
```
Valores escritos a mano, formas de colores como arte, sin abstracciones, sin pulido.
Verifica que compila e importa (`dotnet build` del `.csproj` del prototipo; importación headless con el ejecutable `_console`). Después: "Arráncalo y cuéntame qué ves; si hay errores, pégalos". Bucle hasta que se pueda jugar. Si tras unas 2 horas sigue atascado, se replantea la pregunta o se pasa a papel.
Si godot-mcp-runtime está configurado, puedes arrancarlo y capturar, pero la sensación la juzga el usuario.

## 5. Debrief
Si nadie lo ha jugado en esta sesión, el veredicto es **NOT ASSESSED — construido, sin jugar**: no lo deduzcas de cómo se ve.
Pregunta **de una en una**:
1. La hipótesis era <…>: ¿CONFIRMADA, PARCIAL o REFUTADA? ¿Qué viste?
2. El mejor momento, concreto.
3. El peor momento, concreto ("tardaba medio segundo en responder", no "iba lento").
4. ¿Algo inesperado?
5. PROCEED, PIVOT o KILL, y por qué en una frase.
Respuestas vagas → una repregunta.

## 6. Informe
Pregunta: "¿Puedo escribir `prototypes/<slug>/INFORME.md` y añadir su fila a `prototypes/indice.md`?"
```
# Prototipo: <título>
Fecha · Ruta (Godot/papel) · Tiempo invertido
## Hipótesis y supuesto arriesgado
## Qué se construyó (y qué se cortó)
## Observaciones (las respuestas del debrief, literales)
## Veredicto: PROCEED / PIVOT / KILL / NOT ASSESSED
## Qué se aprende para el diseño (sin código: reglas, valores orientativos, dudas)
```
- PIVOT → además `NOTA-PIVOT.md` con la hipótesis revisada.
- **Tres PIVOT seguidos del mismo concepto obligan a decidir KILL o seguir**, preguntándolo de forma explícita ("¿es la idea correcta o es coste hundido?").
- `prototypes/indice.md`: concepto, fecha, ruta, veredicto, enlace. Es el historial de lo probado.

## 7. Siguiente paso
- PROCEED → `/quick-design` (subsistema ya especificado) o `/design-system` (nuevo). Los valores del prototipo van a `data/` a través de la especificación, nunca copiados.
- PIVOT → `/prototype` de nuevo con la nota.
- KILL → anotar en el informe por qué; nada más.
- NOT ASSESSED → jugarlo y repetir el paso 5.
