---
name: asset-audit
description: "Audita assets/: licencia y fuente anotadas, nombres, tamaños y formatos contra los estándares de arte, assets huérfanos y referencias a assets que no existen. Solo lectura."
argument-hint: "[categoría | all]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Bash(stat *), Bash(file *), Bash(od *), Bash(wc *), Bash(du *)
model: sonnet
---

# Asset Audit

Solo lectura: produce un informe y no escribe archivos. Los comandos de medida de solo lectura (`stat`, `file`, `od`, `wc`, `du`) están permitidos porque los tamaños y las dimensiones no se pueden obtener con Read y Glob.

## Reglas del proyecto
- Lee `CLAUDE.md` y `.claude/rules/assets.md` antes de empezar.
- Lo que no esté claro se marca `[PREGUNTA]`. No se inventa.
- **Lo que no se puede medir es `NOT ASSESSED`, nunca una estimación.** Una tabla de tamaños rellenada a ojo parece una prueba y no lo es.

## Si faltan datos, no hay informe
Marca ENCONTRADO o AUSENTE: estándares de arte, `assets/` y código que referencie assets. Una sección sin sus datos es `NOT ASSESSED`. Cero assets escaneados no es COMPLIANT.

## Fase 1: Estándares
- `docs/10-sistemas/arte/` (estándares de assets: presupuestos, formatos, nombres), del art-director.
- `.claude/rules/assets.md`: solo licencias claras (CC0 de Kenney u otra que el usuario apruebe), con licencia y fuente anotadas junto al asset; los generados por código se guardan como código.
Sin presupuesto de tamaño: la sección de tamaño es `NOT ASSESSED — sin presupuesto`, y se remite al art-director.
Sin convención de nombres aprobada: **[PREGUNTA]**. Hasta entonces se usa la propuesta de Game Studios para Godot, en minúsculas con guiones bajos: arte `[categoria]_[nombre]_[variante]_[tamaño].[ext]` y audio `[categoria]_[contexto]_[nombre]_[variante].[ext]`, y se dice que es provisional.

## Fase 2: Escanear
Glob de `assets/**/*`, sin `.import` ni `.uid`. El número de archivos es el total escaneado. Si es cero, las comprobaciones por archivo son `NOT ASSESSED — no hay assets`; la búsqueda de assets que faltan se hace igual.
El código donde se buscan referencias es `src/Game/` (scripts `.cs`, escenas `.tscn` y recursos `.tres`).

## Fase 3: Comprobaciones
- **Licencia y fuente:** cada asset o carpeta de un paquete tiene anotadas su licencia y su fuente (`.claude/rules/assets.md`). **[PREGUNTA]** formato de esa anotación (propuesta: un `LICENCIA.md` por paquete). Sin licencia, NON-COMPLIANT.
- **Nombres:** según la convención.
- **Texturas:** dimensiones potencia de dos (cabecera PNG leída con `od`) y formato adecuado.
- **Audio:** formato y frecuencia de muestreo con `file`. La duración no se puede medir aquí: `NOT ASSESSED — duración no medible`.
- **Huérfanos:** assets que no referencia `src/Game/` (rutas `res://`). En escenas y recursos también cuentan las referencias por UID.
- **Que faltan:** referencias `res://` del código a archivos que no existen.
Sin código en `src/Game/`, Huérfanos y Faltan son `NOT ASSESSED — no hay código`.

## Fase 4: Informe
```markdown
# Auditoría de assets — [categoría] — [fecha]
## Resumen
- Assets escaneados: N
- Sin licencia: N · Nombres: N · Tamaño: N · Formato: N · Huérfanos: N · Faltan: N
- Secciones no evaluadas: [ninguna | cuáles y por qué]
## Sin licencia o fuente
## Nombres
## Tamaño (presupuesto, real, exceso)
## Formato
## Huérfanos (fecha de modificación y tamaño medidos)
## Referencias a assets inexistentes
## Recomendaciones (una por problema, con el cambio concreto)
## Verdict: [NON-COMPLIANT / WARNINGS / NOT ASSESSED / COMPLIANT]
```
Gana el primero que aplique:
- **NON-COMPLIANT**: asset sin licencia, exceso de tamaño o referencia a un asset que no existe.
- **WARNINGS**: solo nombres, formato o huérfanos.
- **NOT ASSESSED**: cero assets o alguna sección sin evaluar.
- **COMPLIANT**: al menos un asset, todo evaluado y sin hallazgos.

## Siguiente paso
Un asset sin licencia se retira o se aclara con el usuario. Los huérfanos se borran solo tras revisarlos el usuario. No se descargan ni generan assets nuevos sin preguntar.
