---
name: indexar-docs
description: "Regenera el índice maestro docs/README.md y el bloque de índice de cada README de docs/ con el estado de cada documento (borrador, en revisión, aprobado). De paso comprueba cabeceras, nombres, niveles y enlaces rotos."
argument-hint: "[sin argumento | comprobar]"
user-invocable: true
allowed-tools: Read, Glob, Grep, Write, Edit, AskUserQuestion
model: sonnet
---

# Indexar docs

Propia de The Grass (§3 y §7b del paquete). Sirve para que cualquiera encuentre cualquier cosa navegando por sistema y subsistema, sin buscar.

## Reglas del proyecto
- Lee `.claude/rules/docs.md` antes de empezar.
- **Solo se escribe dentro de los bloques `<!-- indice:inicio -->` … `<!-- indice:fin -->` de los README y en `docs/README.md`.** El texto manual de los README no se toca. Ningún documento que no sea un README se edita nunca.
- `comprobar`: solo informa, sin escribir nada.
- Pregunta una vez antes de escribir, con la lista de README que cambian.

## Fase 1: Inventario
Glob `docs/**/*.md`. De cada documento que no sea README, lee solo la cabecera YAML (las primeras líneas, hasta el segundo `---`): `titulo`, `sistema`, `estado`, `fecha` y `relacionados`.

## Fase 2: Comprobaciones (se informan; no se arreglan)
**Primero ejecuta el validador:** `powershell -NoProfile -File "C:\GameDev\The Grass\tools\validar-docs.ps1"`. Comprueba sin modelo la cabecera y sus estados, los enlaces relativos, las rutas de `relacionados`, las referencias ADR-NNNN y TR-… y deja la lista de problemas: úsala tal cual y no repitas esas comprobaciones a mano. Lo que sigue (nombres, profundidad, README, preguntas abiertas, descripción) lo hace la skill.
- **Cabecera:** falta, le falta un campo, o `estado` no es `borrador`, `en-revision`, `aprobado` ni `sustituido` (este último solo en ADRs, y con `sustituido_por:` apuntando a un archivo que existe). **[PREGUNTA]** ¿los README llevan cabecera? Propuesta: no, porque son índices; las demás comprobaciones se les aplican igual.
- **Nombres:** carpetas y archivos en español, kebab-case, sin tildes ni eñes; prefijo numérico solo en el primer nivel de `docs/`.
- **Profundidad:** más de 3 niveles bajo `10-sistemas/`.
- **README:** carpetas sin `README.md`, o README sin las marcas `indice` (se propone añadirlas al final).
- **Enlaces rotos:** rutas de `relacionados:` y enlaces markdown relativos que no existen.
- **Preguntas abiertas:** número de `[PREGUNTA]` por documento (con Grep).
- **Descripción del juego:** solo se comprueba que existe. Nunca se edita ni se le añade cabecera: es del usuario.

## Fase 3: Bloque de índice de cada README
Por cada carpeta, el bloque lista sus hijos directos:
```markdown
<!-- indice:inicio -->
| Documento o carpeta | Estado | Fecha | Preguntas abiertas |
|---|---|---|---|
| [Especificación](especificacion.md) | borrador | 2026-11-20 | 3 |
| [Pruebas](pruebas.md) | — | — | — |
| [generacion-del-mapa/](generacion-del-mapa/README.md) | 1 aprobado · 2 borrador | | 5 |
<!-- indice:fin -->
```
Para una subcarpeta: el recuento de estados de todo lo que contiene. Un documento que falta y es esperable (por ejemplo, un subsistema sin `especificacion.md`) aparece como `pendiente`, sin enlace.

## Fase 4: Índice maestro `docs/README.md`
```markdown
# Documentación de The Grass
> Generado por /indexar-docs el <AAAA-MM-DD>. No editar a mano dentro del bloque.

<!-- indice:inicio -->
## Estado general
| Estado | Documentos |
| borrador | N | en-revision | N | aprobado | N | Preguntas abiertas | N |

## Visión
- [Descripción del juego](00-vision/descripcion-del-juego.md) — del usuario
- [Pilares](00-vision/pilares.md) — <estado>
- [Glosario](00-vision/glosario.md) — <estado>

## Sistemas
| Sistema | Subsistema | Especificación | Pruebas | Técnica | ADRs | Preguntas |
|---|---|---|---|---|---|---|

## Arquitectura · Investigación · Decisiones transversales · Referencias
(una lista por carpeta, con estado)

## Problemas encontrados
(lo de la fase 2)
<!-- indice:fin -->
```
Si `docs/README.md` no existe, se crea con este contenido (pregunta antes).

## Fase 5: Escribir
Muestra el resumen de cambios (qué README cambian y qué problemas hay) y pregunta. Escribe solo los bloques que cambian; si nada cambia, no escribe.

Verdict: **COMPLETE** (índices al día; N problemas encontrados) o **NOT ASSESSED** (no existe `docs/`).
