---
titulo: Spike — Traducción con el motor (comprobaciones pendientes de ADR-0027)
sistema: transversal
estado: borrador
fecha: 2026-12-06
relacionados: [docs/40-decisiones/adr-0027-traduccion.md, docs/20-arquitectura/requisitos-tecnicos.md, docs/10-sistemas/interfaz/idioma-y-textos/especificacion.md, prototypes/spike-traduccion-motor/README.md]
origen: nuevo (comprobaciones de «Compatibilidad con el motor» de ADR-0027)
resultado: pendiente
---

# Spike: traducción con el motor

## Pregunta
¿Se cumplen en Godot 4.7.2 mono (editor y juego exportado de Windows) las comprobaciones que ADR-0027 dejó sin verificar: traducción automática de controles con un `Translation` creado en código, su refresco al cambiar de idioma, el comportamiento con claves que faltan, `CultureInfo` y formato de número, y los glifos del español en la tipografía por defecto?

## Requisitos que lo motivan
| TR | Requisito | Origen |
|---|---|---|
| TR-idioma-002 | Textos por clave con respaldo a inglés | ADR-0027 D2, D3 |
| TR-idioma-005 | Ningún texto visible literal en código ni escenas | ADR-0027 D2 |
| Decisión T7 (2026-12-05) | Cambio de idioma sin reiniciar | ADR-0027 D3 |

## Decisiones que alimenta
ADR-0027 (aprobado): tabla «Compatibilidad con el motor», «Qué probar» (1) a (4). El spike no edita el ADR; propone una nota posterior.

## Restricciones
- Diseño aprobado (D6, D7): `Content` lee y funde los PO; `Presentation` compone; `Game` crea `Translation` en código (`AddMessage`) y los entrega a `TranslationServer`. Godot no lee los PO del juego.
- Sin dependencias NuGet (la librería ICU llega con su historia): solo BCL y GodotSharp.
- Prototipo desechable en `prototypes/spike-traduccion-motor/`; nunca entra en `src/`. Base de spikes **v1.1** (parte `godot`, `BASE-VERSION.txt`).
- Sin determinismo que medir (presentación).
- Hardware objetivo: [PREGUNTA] (abierto en R-04) · Máquina de medición: Windows 11 Home 10.0.26300, i7-13700HX, 32 GB, RTX 4070 Laptop; .NET SDK 8.0.428 (host 10.0.15); Godot 4.7.2 stable mono; plantillas de exportación 4.7.2.stable.mono instaladas.
- Arranque: sin sesión de usuario (sesión en paralelo sin ventana); los criterios se fijan aquí antes de medir y no se mueven.

## Opciones
No hay opciones que comparar: se verifica una sola, la del ADR (A. `Translation` en código + `TranslationServer` + traducción automática de `Control`). La comprobación (4) mide además, solo como dato, la vía que el ADR descartó (cargador de PO de Godot desde fuera de `res://`).

## Métricas y criterios (fijados el 2026-12-06, antes de medir)
Lista cerrada. Una pasada por comprobación; la (3) hasta 3 procesos para ver si el resultado es estable. Lo que no está aquí no se mide.

| # | Comprobación | Cómo se mide | Criterio PASS / FAIL |
|---|---|---|---|
| 1 | `Translation` creado en código (`new Translation { Locale }`, `AddMessage`, `TranslationServer.AddTranslation`) traduce un `Label` y un `Button` con `Text` = clave, y se refresca con `TranslationServer.SetLocale` sin recargar la escena | Proyecto Godot del spike, modo `checks`, en el editor (`--headless`). Para cada idioma (`en` y luego `es`, en el mismo proceso), tras 2 fotogramas: `Label.GetTotalCharacterCount()` y `GetMinimumSize()` del `Label` y del `Button` con clave, comparados con los de un control de referencia con el texto literal y `AutoTranslateMode = Disabled`; y `Tr(clave)` / `TranslationServer.Translate(clave)`. Además captura con ventana (modo `capture`) en `en` y en `es` en el mismo proceso | **PASS** si compila con esos nombres de la API de C#, y en los dos idiomas las medidas del control con clave son iguales a las de su referencia literal y distintas entre idiomas, y `Tr` devuelve el texto del idioma activo. **FAIL** en cualquier otro caso |
| 2 | Clave que falta en el idioma activo (`es`) pero está en el de respaldo del proyecto (`en`), y clave que falta en ambos | Mismo modo: `Tr` y un `Label` con cada clave | **PASS** si no hay excepción ni error del motor y el resultado no es vacío (se anota qué devuelve: texto de `en` o la clave). **FAIL** si lanza, deja vacío o rompe el `Label` |
| 3 | Dos `Translation` del mismo idioma añadidos por separado con la misma clave y valores distintos | Dos claves: en una se añade primero A y luego B; en la otra, al revés. Se anota quién gana, en 3 procesos | Sin PASS/FAIL: **ANOTADO** (el diseño no depende de ello). Se anota si es estable |
| 4 | `ResourceLoader.Load` de un `.po` en una ruta absoluta fuera de `res://` | Fichero `prototypes/spike-traduccion-motor/externo/external_es.po` (fuera de `res://`, que es `godot/`), cargado por su ruta absoluta; `GetMessageCount` y `Tr` tras añadirlo | Informativo: **PASS** si carga y traduce; **FAIL** si devuelve null o lanza. No cambia el diseño en ningún caso |
| 5 | `CultureInfo` en el proyecto Godot mono | `CultureInfo.GetCultureInfo` con `en`, `es`, `pt-BR` y `pt_BR`; interruptores `System.Globalization.Invariant` y `UseNls`; formato de `1234.5` con `"N1"` y un `NumberFormatInfo` clonado de la invariante con separadores explícitos | **PASS** si `en`, `es` y `pt-BR` no lanzan y el formato da exactamente `1,234.5` (separadores `,` y `.`) y `1.234,5` (separadores `.` y `,`). `pt_BR` (forma de carpeta del ADR) se anota: si lanza, la carpeta debe traducirse a `pt-BR` antes de crear la cultura |
| 6 | (1), (2) y (5) en el juego exportado (Windows Desktop, `--export-release`) | Mismo programa exportado, modo `checks` (`--headless`) y `capture` | Los mismos criterios. Si las plantillas faltan o la exportación falla: **NO VERIFICADO** con el motivo exacto |
| 7 | Tipografía por defecto con acentos, diéresis, «ñ», «¿» y «¡» | `ThemeDB.FallbackFont.HasChar` para `áéíóúüñÁÉÍÓÚÜÑ¿¡`, y captura del `Label` en `es` | **PASS** si `HasChar` es verdadero para todos y la captura los muestra. **FAIL** si falta alguno |

Cambios posteriores a los criterios: ninguno.

## Plan
- Se construye: escena Godot mínima (`Control` con dos `Label` y dos `Button`), `Main.cs` con los modos `checks` y `capture`, un `.po` externo, `export_presets.cfg` y `scripts/medir.ps1` que hace toda la tanda (compilar, importar, `checks` ×3 en el editor, captura, exportar, `checks` y captura del exportado) y deja cada salida en `resultados/`.
- Se corta: lector de PO propio, ICU, respaldo de `Presentation`, mods, rendimiento.
- Orden: (1)-(5) y (7) en el editor; luego (6).
- Tiempo máximo: una sesión.
- Código: `prototypes/spike-traduccion-motor/` · Salidas: `prototypes/spike-traduccion-motor/resultados/`

## Registro de ejecución
| Fecha | Commit | Comando | Máquina | Resultado |
|---|---|---|---|---|

## Resultados
Pendiente.

## Conclusión
Pendiente.

## Preguntas nuevas
Pendiente.

## Revisión
Pendiente.
